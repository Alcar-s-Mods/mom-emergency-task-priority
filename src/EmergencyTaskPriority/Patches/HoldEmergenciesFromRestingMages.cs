using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Model;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>
    /// Postfix on BaseErrandComponent.BaseIsAvailable: a task the player set to "!!" is unavailable
    /// to a resting mage. Player orders, the right-click Emergency order, job types set to Emergency,
    /// monster hunts and tasks other than plain default-priority work are left alone.
    /// </summary>
    [HarmonyPatch(typeof(BaseErrandComponent), nameof(BaseErrandComponent.BaseIsAvailable))]
    internal static class HoldEmergenciesFromRestingMages
    {
        private static void Postfix(BaseErrandComponent __instance, Entity worker, JobTypePriority jobTypePriority, bool playerOrder, ref bool __result)
        {
            if (!__result || !EmergencyTracker.AnyEmergencies || playerOrder || worker == null
                || jobTypePriority == JobTypePriority.Emergency)
                return;
            try
            {
                if (ShouldHold(__instance, worker))
                    __result = false;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(HoldEmergenciesFromRestingMages), e);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool ShouldHold(BaseErrandComponent errand, Entity worker)
        {
            if (!Settings.Enabled.Value || !EmergencyRules.HasEmergencyPriority(EmergencyRules.PriorityTarget(errand)))
                return false;
            if (!IsPlainWork(errand) || errand.IgnoresPlayerPriority())
                return false;
            return EmergencyRules.ShouldHold(errand, worker);
        }

        /// <summary>True for default-priority work that satisfies no need and is not combat.</summary>
        private static bool IsPlainWork(BaseErrandComponent errand)
        {
            if (errand.Priority() != ErrandPriority.Default || errand.GetJobType() == JobType.Combat)
                return false;
            var properties = errand.GetBaseProperties();
            return properties == null || properties.SatisfiesNeed == NeedsType.None;
        }
    }
}
