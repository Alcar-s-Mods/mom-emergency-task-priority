using HarmonyLib;
using Model;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>Prefix on PriorityComponent.SetPriority: reports changes to or from "!!" to the tracker.</summary>
    [HarmonyPatch(typeof(PriorityComponent), nameof(PriorityComponent.SetPriority))]
    internal static class WatchEmergencyPriorityChanges
    {
        private static void Prefix(PriorityComponent __instance, int priority)
        {
            if (priority == PriorityComponent.EmergencyPriority || __instance.Priority == PriorityComponent.EmergencyPriority)
                EmergencyTracker.OnPriorityChanged(__instance.Entity, priority);
        }
    }
}
