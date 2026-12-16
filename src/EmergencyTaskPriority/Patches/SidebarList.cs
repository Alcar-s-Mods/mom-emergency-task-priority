using System;
using HarmonyLib;
using View;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>Postfix on HUDPanel_Feed.End: updates the tracker and the sidebar list once per frame.</summary>
    [HarmonyPatch(typeof(HUDPanel_Feed), nameof(HUDPanel_Feed.End))]
    internal static class SidebarList
    {
        private static void Postfix(HUDPanel_Feed __instance)
        {
            try
            {
                EmergencyTracker.Update();
                EmergencySidebar.Sync(__instance);
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(SidebarList), e);
            }
        }
    }
}
