using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Model;
using View;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>
    /// Transpiler on EntityPrioritySelectWidget.UpdateSelectedPriority: the game shows its "!!" button
    /// and seven-button bar for any selection of things that provide a task, not only monster hunts,
    /// with the mod's tooltip on the "!!" button.
    /// </summary>
    [HarmonyPatch(typeof(EntityPrioritySelectWidget), "UpdateSelectedPriority")]
    internal static class EmergencyButtonOnSelectedTask
    {
        private const string GameEmergencyTooltipKey = "EntityPrioritySelectWidget.1-638814386907430770";
        private const string EmergencyTooltip =
            "Changes the <slink=TaskPriority> to Emergency.\n\n" +
            "Every Mage who is allowed will attempt this Task before anything else. " +
            "Sleeping Mages are not woken for it, and it waits for Mages in their Sleep hours.";

        private static readonly AccessTools.FieldRef<EntityPrioritySelectWidget, List<Entity>> Entities =
            AccessTools.FieldRefAccess<EntityPrioritySelectWidget, List<Entity>>("_entities");

        private static bool s_allHunts;

        private static bool Prepare()
        {
            return AccessTools.Field(typeof(EntityPrioritySelectWidget), "_entities") != null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();

            // Hunts test: call Enumerable.All<Entity>(...) -> ShowEmergency(result, this)
            int all = SingleIndex(code, i => i.opcode == OpCodes.Call && i.operand is MethodInfo m
                && m.DeclaringType == typeof(Enumerable) && m.Name == nameof(Enumerable.All), "hunts test");
            code.InsertRange(all + 1, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyButtonOnSelectedTask), nameof(ShowEmergency))),
            });

            // "!!" button tooltip: the Loc.Text call after its key -> ButtonTooltip(text)
            int key = SingleIndex(code, i => i.opcode == OpCodes.Ldstr && (i.operand as string) == GameEmergencyTooltipKey, "emergency tooltip");
            int text = code.FindIndex(key, i => i.opcode == OpCodes.Call && i.operand is MethodInfo m && m.Name == "Text");
            if (text < 0)
                throw new InvalidOperationException("The selected-task bar's emergency tooltip text was not found.");
            code.Insert(text + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EmergencyButtonOnSelectedTask), nameof(ButtonTooltip))));
            return code;
        }

        private static int SingleIndex(List<CodeInstruction> code, Predicate<CodeInstruction> match, string what)
        {
            int index = code.FindIndex(match);
            if (index < 0 || code.FindIndex(index + 1, match) >= 0)
                throw new InvalidOperationException($"The selected-task bar's {what} was not found exactly once.");
            return index;
        }

        /// <summary>True when the bar shows "!!": every selected entity is a hunt, or every one provides a task.</summary>
        public static bool ShowEmergency(bool allHunts, EntityPrioritySelectWidget widget)
        {
            s_allHunts = allHunts;
            if (allHunts || !Settings.Enabled.Value)
                return allHunts;
            try
            {
                var entities = Entities(widget);
                if (entities == null || entities.Count == 0)
                    return false;
                for (int i = 0; i < entities.Count; i++)
                {
                    if (!EmergencyRules.CanBeEmergency(entities[i]))
                        return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(EmergencyButtonOnSelectedTask), e);
                return false;
            }
        }

        /// <summary>The "!!" button's tooltip: the game's for monster hunts, the mod's otherwise.</summary>
        public static string ButtonTooltip(string gameTooltip)
        {
            return s_allHunts ? gameTooltip : EmergencyTooltip;
        }
    }
}
