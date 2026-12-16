using System;
using System.Collections.Generic;
using HarmonyLib;
using KleiWidgets;
using Model;
using View;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>
    /// Postfix on PriorityAlert.EnumerateAlerts: while the Task Pri tool is open, a "!!" task shows a
    /// red "!!" label instead of a priority icon.
    /// </summary>
    [HarmonyPatch(typeof(PriorityAlert), nameof(PriorityAlert.EnumerateAlerts))]
    internal static class EmergencyIconInPriorityOverlay
    {
        /// <summary>Added to a "!!" alert's ProviderId.</summary>
        private const uint EmergencyWidgetKeyOffset = 0x40000000u;
        private const uint UrgentColor = 15614470u; // feed: urgent text
        private const float FontSize = 44f;

        private static readonly Func<SimAlert, string> Text = _ => "<b>!!</b>";
        private static readonly Func<SimAlert, string> Hover = alert =>
            alert.Entities.Count > 0 && alert.Entities[0] != null
                ? $"{EntityUtils.GetDisplayName(alert.Entities[0])}: Priority: !! (Emergency)"
                : "Priority: !! (Emergency)";
        private static readonly Action<SimAlert, LabelWidget> Style = (_, label) =>
        {
            label.SetFont(UIResources.Instance.Fonts_SourceSansPro_Regular_SDF_OnTop);
            label.SetFontSize(FontSize);
            label.SetTextColor(UrgentColor);
        };

        private static IEnumerable<SimAlert> Postfix(IEnumerable<SimAlert> __result)
        {
            var tool = HUDToolPanel_Orders_Priority.Instance;
            return tool != null && tool.ActiveSelf ? Marked(__result) : __result;
        }

        private static IEnumerable<SimAlert> Marked(IEnumerable<SimAlert> alerts)
        {
            foreach (var alert in alerts)
            {
                try
                {
                    Mark(alert);
                }
                catch (Exception e)
                {
                    Plugin.ReportErrorOnce(nameof(EmergencyIconInPriorityOverlay), e);
                }
                yield return alert;
            }
        }

        /// <summary>Gives a "!!" task's alert the label, and takes it off an alert whose task is no longer "!!".</summary>
        private static void Mark(SimAlert alert)
        {
            if (alert == null || alert.Entities.Count == 0)
                return;
            if (Settings.Enabled.Value && EmergencyRules.HasEmergencyPriority(alert.Entities[0]))
            {
                alert.ProviderId += EmergencyWidgetKeyOffset;
                alert.AtEntity.Icon = null;
                alert.AtEntity.StringFunc = Text;
                alert.AtEntity.LabelSetFunc = Style;
                alert.AtEntity.HoverFunc = Hover;
            }
            else if (alert.AtEntity.StringFunc != null)
            {
                alert.AtEntity.StringFunc = null;
                alert.AtEntity.LabelSetFunc = null;
            }
        }
    }
}
