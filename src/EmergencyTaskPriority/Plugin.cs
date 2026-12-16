using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using EmergencyTaskPriority.Patches;
using HarmonyLib;

namespace EmergencyTaskPriority
{
    /// <summary>
    /// Emergency Task Priority: any task can be set to the emergency priority ("!!") without waking sleeping
    /// mages, and the sidebar lists the emergency tasks grouped by task type.
    /// </summary>
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        /// <summary>BepInEx plugin GUID and config file name.</summary>
        public const string Guid = "com.alcar.mom.emergencytaskpriority";

        /// <summary>Display name.</summary>
        public const string Name = "Emergency Task Priority";

        /// <summary>Mod version, from &lt;Version&gt; in the csproj.</summary>
        public const string Version = BuildInfo.Version;

        /// <summary>Game versions (Unity Application.version) the mod has been tested on.</summary>
        private static readonly string[] TestedGameVersions = { "v1.0.546-1462-fnf-steam" };

        private static readonly Type[] PatchClasses =
        {
            typeof(HoldEmergenciesFromRestingMages),
            typeof(NoEmergencyRankWhileResting),
            typeof(EmergencyButtonOnSelectedTask),
            typeof(EmergencyInTaskPriorityTool),
            typeof(EmergencyTaskPriorityHoverText),
            typeof(EmergencyIconInPriorityOverlay),
            typeof(SidebarList),
            typeof(WatchEmergencyPriorityChanges),
        };

        internal static ManualLogSource Log;

        private static readonly HashSet<string> ReportedErrors = new HashSet<string>();
        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            if (!GameVersionAllowed())
                return;

            Settings.Enabled.SettingChanged += OnEnabledChanged;
            Settings.ClearAllEmergencies.SettingChanged += OnClearAllChanged;
            if (Settings.ClearAllEmergencies.Value)
                EmergencyTracker.RequestClear();

            _harmony = new Harmony(Guid);
            int applied = 0;
            foreach (var patchClass in PatchClasses)
            {
                if (TryApply(patchClass))
                    applied++;
            }
            Log.LogInfo($"{Name} {Version}: {applied} of {PatchClasses.Length} patches applied.");
        }

        /// <summary>Removes the patches, the sidebar list and the setting handlers.</summary>
        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            if (Settings.Enabled != null)
                Settings.Enabled.SettingChanged -= OnEnabledChanged;
            if (Settings.ClearAllEmergencies != null)
                Settings.ClearAllEmergencies.SettingChanged -= OnClearAllChanged;
            EmergencySidebar.Remove();
            EmergencyInTaskPriorityTool.Restore();
            EmergencyTracker.Reset();
        }

        private static void OnEnabledChanged(object sender, EventArgs e)
        {
            EmergencyTracker.MarkDirty();
        }

        private static void OnClearAllChanged(object sender, EventArgs e)
        {
            if (Settings.ClearAllEmergencies.Value)
                EmergencyTracker.RequestClear();
        }

        /// <summary>Applies one patch class; returns false and logs if it can't be applied.</summary>
        private bool TryApply(Type patchClass)
        {
            try
            {
                _harmony.CreateClassProcessor(patchClass).Patch();
                Log.LogInfo($"Patch applied: {patchClass.Name}");
                return true;
            }
            catch (Exception e)
            {
                Log.LogError($"Patch {patchClass.Name} could not be applied and is disabled. " +
                             $"The game has probably changed. {e.GetBaseException().Message}");
                return false;
            }
        }

        /// <summary>True on a tested game version, or when the player has opted in to untested ones.</summary>
        private static bool GameVersionAllowed()
        {
            string version = UnityEngine.Application.version;
            if (Array.IndexOf(TestedGameVersions, version) >= 0)
            {
                Log.LogInfo($"Game version {version} (tested).");
                return true;
            }

            string tested = string.Join(", ", TestedGameVersions);
            if (Settings.RunOnUntestedGameVersion.Value)
            {
                Log.LogWarning($"Game version {version} has not been tested (tested: {tested}). " +
                               "Running anyway because RunOnUntestedGameVersion is true.");
                VersionNotice.ShowIfNeeded(version,
                    $"<b>{Name} {Version}</b> has not been tested on game version {version} (tested: {tested}). " +
                    "It is running anyway because RunOnUntestedGameVersion is on. " +
                    "If mages behave oddly, turn that setting off and check for a mod update.");
                return true;
            }

            Log.LogWarning($"{Name} is OFF: game version {version} has not been tested (tested: {tested}). " +
                           "Wait for an updated mod, or set RunOnUntestedGameVersion = true in the config to try it anyway.");
            VersionNotice.ShowIfNeeded(version,
                $"<b>{Name} is OFF.</b> It hasn't been updated for game version {version} yet (tested: {tested}). " +
                "The game is running normally without it. Tasks you marked \"!!\" keep the game's own emergency rules. " +
                "Check for a mod update.");
            return false;
        }

        /// <summary>Logs an error the first time it happens in a given place. Safe to call from any thread.</summary>
        internal static void ReportErrorOnce(string where, Exception e)
        {
            bool first;
            lock (ReportedErrors)
                first = ReportedErrors.Add(where);
            if (first)
                Log.LogError($"{where} failed; the game's own behaviour is used instead. {e}");
        }
    }
}
