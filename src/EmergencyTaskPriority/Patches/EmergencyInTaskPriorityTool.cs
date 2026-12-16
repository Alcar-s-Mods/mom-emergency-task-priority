using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using KleiWidgets;
using Model;
using View;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>
    /// Adds "!!" to the Task Pri tool (HUDToolPanel_Orders_Priority.Update): the transpiler raises
    /// the tool's highest priority to "!!" and gives that slot its "!!" text and colour; the postfix
    /// shows the game's seven-slot bar, the legend line and the slot's tooltip.
    /// </summary>
    [HarmonyPatch(typeof(HUDToolPanel_Orders_Priority), nameof(HUDToolPanel_Orders_Priority.Update))]
    internal static class EmergencyInTaskPriorityTool
    {
        // Six-slot bar: the tool's own layout.
        private const float SixLabelWidth = 64f, SixGap = 1f, SixBarWidth = 441f, SixBarHeight = 41f;
        // Seven-slot bar: EntityPrioritySelectWidget's layout, drawn at 90%.
        private const float SevenScale = 0.9f;
        private const float SevenLabelWidth = 68f * SevenScale, SevenGap = 4f * SevenScale;
        private const float SevenBarWidth = 539f * SevenScale, SevenBarHeight = 42f, SevenArtOverhang = 23f * SevenScale;
        private const uint UrgentColor = 15614470u; // feed: urgent text
        private const uint IdleColor = 7240787u;    // the tool's unselected label colour
        private const string Legend = "X = Never, 1 = Low, 5 = High";
        private const string LegendWithEmergency = "X = Never, 1 = Low, 5 = High\n!! = Emergency";

        private const string EmergencyTooltip = "Set Tasks to Emergency. Sleeping Mages are not woken for them.";
        private const string TooltipSetKey = "EmergencyTaskPriority.tooltip";

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var highField = AccessTools.Field(typeof(PriorityComponent), nameof(PriorityComponent.HighPriority));
            var intToString = AccessTools.Method(typeof(int), nameof(int.ToString), Type.EmptyTypes);
            var code = instructions.ToList();

            // Loop limit: ldsfld PriorityComponent.HighPriority -> HighestPriority()
            int limit = SingleIndex(code, i => i.LoadsField(highField), "priority range");
            code[limit] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyInTaskPriorityTool), nameof(HighestPriority)))
            {
                labels = code[limit].labels,
                blocks = code[limit].blocks,
            };

            // Label text: ldloca i; call int.ToString() -> LabelText(text, i)
            int text = SingleIndex(code, i => i.Calls(intToString), "label text");
            if (text < 1 || (code[text - 1].opcode != OpCodes.Ldloca_S && code[text - 1].opcode != OpCodes.Ldloca))
                throw new InvalidOperationException("The Task Pri tool's loop variable was not found.");
            var loadIndex = new CodeInstruction(LdlocFor(code[text - 1]), code[text - 1].operand);
            code.InsertRange(text + 1, new[]
            {
                loadIndex,
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyInTaskPriorityTool), nameof(LabelText))),
            });

            // Unselected label colour: ldc.i4 7240787 -> LabelColor(colour, i)
            int colour = SingleIndex(code, i => i.opcode == OpCodes.Ldc_I4 && i.operand is int value && value == (int)IdleColor, "label colour");
            code.InsertRange(colour + 1, new[]
            {
                loadIndex.Clone(),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyInTaskPriorityTool), nameof(LabelColor))),
            });
            return code;
        }

        private static int SingleIndex(List<CodeInstruction> code, Predicate<CodeInstruction> match, string what)
        {
            int index = code.FindIndex(match);
            if (index < 0 || code.FindIndex(index + 1, match) >= 0)
                throw new InvalidOperationException($"The Task Pri tool's {what} was not found exactly once.");
            return index;
        }

        /// <summary>The ldloc opcode for the local an ldloca instruction addresses.</summary>
        private static OpCode LdlocFor(CodeInstruction addressLoad)
        {
            return addressLoad.opcode == OpCodes.Ldloca_S ? OpCodes.Ldloc_S : OpCodes.Ldloc;
        }

        public static int HighestPriority()
        {
            return Settings.Enabled.Value ? EmergencyRules.Emergency : PriorityComponent.HighPriority;
        }

        public static string LabelText(string text, int priority)
        {
            return priority == EmergencyRules.Emergency ? "!!" : text;
        }

        public static uint LabelColor(uint colour, int priority)
        {
            return priority == EmergencyRules.Emergency ? UrgentColor : colour;
        }

        /// <summary>Switches the bar between the tool's six-slot art and the game's seven-slot art.</summary>
        private static void UseSevenSlotBar(HorizontalLayoutContainer bar, bool seven)
        {
            float labelWidth = seven ? SevenLabelWidth : SixLabelWidth;
            ImageWidget art = null;
            var children = bar.Children;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is LabelWidget label)
                {
                    if (label.Width != labelWidth)
                    {
                        label.SetWidth(labelWidth);
                        bar.NeedsLayoutUpdate = true;
                    }
                }
                else if (art == null && children[i] is ImageWidget image)
                {
                    art = image;
                }
            }

            var wanted = seven ? UIResources.Instance.Priorityselectbuttons_Back_7 : UIResources.Instance.Hudpanel_orders_TaskPriorityBar;
            if (art == null || wanted == null || art.Sprite == wanted)
                return;

            art.SetImage(wanted);
            art.Stretch(seven ? -SevenArtOverhang : 0f);
            bar.SetWidth(seven ? SevenBarWidth : SixBarWidth);
            bar.SetHeight(seven ? SevenBarHeight : SixBarHeight);
            bar.SetSpacing(seven ? SevenGap : SixGap);
            bar.CenterX();
            bar.NeedsLayoutUpdate = true;
        }

        private static void Postfix(HUDToolPanel_Orders_Priority __instance)
        {
            try
            {
                Decorate(__instance);
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(EmergencyInTaskPriorityTool), e);
            }
        }

        // The tool's legend and bar, looked up once per tool.
        private static HUDToolPanel_Orders_Priority s_tool;
        private static LabelWidget s_legend;
        private static HorizontalLayoutContainer s_bar;
        private static string s_legendSeen;

        private static void Decorate(HUDToolPanel_Orders_Priority tool)
        {
            if (!ReferenceEquals(tool, s_tool) || s_bar == null || s_bar.GameObject == null)
            {
                s_tool = tool;
                s_legend = tool.FindDescendant<LabelWidget>("text");
                s_bar = tool.FindDescendant<HorizontalLayoutContainer>("layout");
                s_legendSeen = null;
            }

            bool enabled = Settings.Enabled.Value;
            SetLegend(enabled);
            var bar = s_bar;
            if (bar == null)
                return;
            UseSevenSlotBar(bar, enabled);
            if (!enabled)
                return;

            var children = bar.Children;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is LabelWidget label && label.GetContextData<int>("priority") == EmergencyRules.Emergency
                    && !label.GetContextData<bool>(TooltipSetKey))
                {
                    label.SetTooltip(EmergencyTooltip);
                    label.SetContextData(TooltipSetKey, true);
                }
            }
        }

        /// <summary>Shows or removes the "!! = Emergency" line in the tool's legend.</summary>
        private static void SetLegend(bool withEmergency)
        {
            var legend = s_legend;
            if (legend?.Text == null || ReferenceEquals(legend.Text, s_legendSeen))
                return;
            string wanted = withEmergency ? LegendWithEmergency : Legend;
            string other = withEmergency ? Legend : LegendWithEmergency;
            if (!legend.Text.Contains(wanted) && legend.Text.Contains(other))
                legend.SetText(legend.Text.Replace(other, wanted));
            s_legendSeen = legend.Text;
        }

        /// <summary>Puts the tool's six-slot bar and legend back (mod unloaded).</summary>
        public static void Restore()
        {
            if (s_bar == null || s_bar.GameObject == null)
                return;
            s_legendSeen = null;
            SetLegend(false);
            UseSevenSlotBar(s_bar, false);
            s_tool = null;
            s_bar = null;
            s_legend = null;
        }
    }

    /// <summary>Prefix on HUDToolHoverUtils.UpdateMouseoverForPriority: the Task Pri hover text for "!!".</summary>
    [HarmonyPatch(typeof(HUDToolHoverUtils), nameof(HUDToolHoverUtils.UpdateMouseoverForPriority))]
    internal static class EmergencyTaskPriorityHoverText
    {
        private static bool Prefix(int priority)
        {
            if (priority != PriorityComponent.EmergencyPriority || !Settings.Enabled.Value)
                return true;
            try
            {
                var hovered = MousePickerManager.Instance.GetTopHover();
                string footer = hovered != null ? Model.Format.Link(hovered) ?? "" : null;
                HUDScreen.Instance.HUDPlacementToolMouseWidget.SetContent(null, null, null, null, null, "Set Task Priority: !!", footer);
                return false;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(EmergencyTaskPriorityHoverText), e);
                return true;
            }
        }
    }
}
