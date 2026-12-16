using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Model;

namespace EmergencyTaskPriority.Patches
{
    /// <summary>
    /// Transpiler on the errand ranking (ErrandUtils.EnumerateSortedErrands_Internal): the target
    /// priority read for the emergency check goes through <see cref="RankedPriority"/>, so a "!!"
    /// task doesn't rank as an emergency for a resting mage.
    /// </summary>
    [HarmonyPatch]
    internal static class NoEmergencyRankWhileResting
    {
        private const int NeverEmergency = int.MinValue;

        private static MethodBase TargetMethod()
        {
            var iterator = AccessTools.Method(typeof(ErrandUtils), "EnumerateSortedErrands_Internal")
                ?? throw new MissingMethodException("ErrandUtils.EnumerateSortedErrands_Internal");
            return AccessTools.EnumeratorMoveNext(iterator)
                ?? throw new MissingMethodException("ErrandUtils.EnumerateSortedErrands_Internal (MoveNext)");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
            var emergencyField = AccessTools.Field(typeof(PriorityComponent), nameof(PriorityComponent.EmergencyPriority));
            var getPriority = AccessTools.PropertyGetter(typeof(PriorityComponent), nameof(PriorityComponent.Priority));
            var ignoresPlayerPriority = AccessTools.Method(typeof(BaseErrandComponent), nameof(BaseErrandComponent.IgnoresPlayerPriority));
            var workerField = AccessTools.Field(original.DeclaringType, "worker")
                ?? throw new MissingFieldException("The errand ranking's worker field was not found.");

            // Expected: callvirt PriorityComponent.get_Priority; ldsfld EmergencyPriority; bne.un
            int site = code.FindIndex(i => i.LoadsField(emergencyField));
            if (site < 1 || !code[site - 1].Calls(getPriority) || code[site].labels.Count > 0
                || code.FindIndex(site + 1, i => i.LoadsField(emergencyField)) >= 0)
                throw new InvalidOperationException("The emergency priority check in the errand ranking was not found exactly once.");

            int ask = code.FindLastIndex(site, i => i.Calls(ignoresPlayerPriority));
            if (ask < 1 || !code[ask - 1].IsLdloc())
                throw new InvalidOperationException("The ranked errand was not found in the errand ranking.");

            code.InsertRange(site, new[]
            {
                new CodeInstruction(code[ask - 1].opcode, code[ask - 1].operand),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, workerField),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(NoEmergencyRankWhileResting), nameof(RankedPriority))),
            });
            return code;
        }

        /// <summary>The priority to rank by: unchanged, except a value that never matches "!!" while the mage is resting.</summary>
        public static int RankedPriority(int priority, BaseErrandComponent errand, Entity worker)
        {
            if (priority != PriorityComponent.EmergencyPriority)
                return priority;
            try
            {
                return EmergencyRules.ShouldHold(errand, worker) ? NeverEmergency : priority;
            }
            catch (Exception e)
            {
                Plugin.ReportErrorOnce(nameof(NoEmergencyRankWhileResting), e);
                return priority;
            }
        }
    }
}
