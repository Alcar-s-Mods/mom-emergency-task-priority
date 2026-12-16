using BepInEx.Configuration;

namespace EmergencyTaskPriority
{
    /// <summary>The mod's options, stored in BepInEx\config\com.alcar.mom.emergencytaskpriority.cfg.</summary>
    internal static class Settings
    {
        private const string GroupGeneral = "General";
        private const string GroupRest = "Rest";
        private const string GroupSidebar = "Sidebar";
        private const string GroupAdvanced = "Advanced";

        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<bool> ClearAllEmergencies;
        public static ConfigEntry<bool> ClearWhenDone;
        public static ConfigEntry<bool> WaitOutSleepHours;
        public static ConfigEntry<bool> LetExhaustedMagesSleep;
        public static ConfigEntry<bool> ShowSidebarList;
        public static ConfigEntry<bool> RunOnUntestedGameVersion;

        // Managed by the mod itself.
        public static ConfigEntry<string> CollapsedGroups;
        public static ConfigEntry<bool> SidebarCollapsed;
        public static ConfigEntry<string> DismissedVersionWarning;

        public static void Bind(ConfigFile config)
        {
            // Higher Order values are listed first within a group. Menu text: in-game tooltip; file text: in the .cfg.
            Enabled = config.Bind("General", "Enabled", true, Shown(
                "Enable Emergency Task Priority", GroupGeneral, 100,
                menu: "Untick to turn the mod off. The \"!!\" button then only appears on monster hunts again, and tasks already marked \"!!\" follow the game's own emergency rules, which wake sleeping mages.",
                file: "Set to false to turn the mod off. Tasks already set to \"!!\" then follow the game's own emergency rules (they wake sleeping mages)."));
            ClearAllEmergencies = config.Bind("General", "ClearAllEmergencies", false, Shown(
                "Clear all emergencies now", GroupGeneral, 90,
                menu: "Tick to set every task you marked \"!!\" back to priority 5. Monster hunts are left alone. " +
                      "The box unticks itself once it's done (load a save first). Do this before removing the mod.",
                file: "Set to true while a save is loaded to set every task marked \"!!\" (except monster hunts) back to priority 5. Resets itself to false."));

            ClearWhenDone = config.Bind("General", "ClearWhenDone", true, Shown(
                "End the emergency when the task is done", GroupGeneral, 85,
                menu: "When ticked, a finished emergency task goes back to the normal priority (3). " +
                      "Without this, a finished wall keeps its \"!!\" and its later tasks, such as repairs, become emergencies too.",
                file: "true: once an emergency task is finished and nothing is left to do there, its priority goes back to 3. false: it keeps \"!!\"."));

            WaitOutSleepHours = config.Bind("Rest", "WaitOutSleepHours", true, Shown(
                "Emergencies wait out Sleep hours", GroupRest, 80,
                menu: "When ticked, emergency tasks don't keep mages up during their scheduled Sleep hours: mages go to bed as usual, " +
                      "and one already on an emergency task stops when Sleep starts. A sleeping mage is never woken for an emergency task either way.",
                file: "true: during a mage's scheduled Sleeping hours, emergency tasks don't keep them from bed. false: only mages already asleep are left alone."));
            LetExhaustedMagesSleep = config.Bind("Rest", "LetExhaustedMagesSleep", true, Shown(
                "Exhausted mages may sleep", GroupRest, 70,
                menu: "When ticked, a mage whose rest is critically low goes to sleep even if emergency tasks are waiting.",
                file: "true: a mage with critically low rest is not kept from sleeping by emergency tasks."));

            ShowSidebarList = config.Bind("Sidebar", "ShowSidebarList", true, Shown(
                "Show emergency tasks in the sidebar", GroupSidebar, 60,
                menu: "Lists the emergency tasks on the left of the screen, grouped by task type. Click a group to open or close it, " +
                      "click a task to go to it, right-click a task to take it off emergency.",
                file: "true: list the emergency tasks in the sidebar, grouped by task type."));

            RunOnUntestedGameVersion = config.Bind("General", "RunOnUntestedGameVersion", false, Shown(
                "Run on untested game versions", GroupAdvanced, 20,
                menu: "After a game update, Emergency Task Priority switches itself off until it has been updated. " +
                      "Tick to run it anyway, at your own risk. Takes effect after a restart.",
                file: "After a game update, Emergency Task Priority switches itself off until it has been updated. " +
                      "Set to true to run it anyway, at your own risk. Takes effect after a restart.",
                advanced: true));

            CollapsedGroups = Hidden(config, "CollapsedGroups", "",
                "Task types whose group is closed in the sidebar list, separated by commas.");
            SidebarCollapsed = Hidden(config, "SidebarCollapsed", false,
                "true when the whole sidebar list is closed.");
            DismissedVersionWarning = Hidden(config, "DismissedVersionWarning", "",
                "Used by the mod to remember which game version's update notice you've already seen. " +
                "Leave it alone; clear it to see the notice again.");
        }

        /// <summary>A setting shown in settings menus, with its menu text and its .cfg text.</summary>
        private static ConfigDescription Shown(string name, string group, int order, string menu, string file, bool advanced = false)
        {
            return new ConfigDescription(file, null, new ConfigurationManagerAttributes
            {
                DispName = name,
                Category = group,
                Order = order,
                Description = menu,
                IsAdvanced = advanced ? true : (bool?)null,
            });
        }

        /// <summary>A value the mod manages itself, kept out of settings menus.</summary>
        private static ConfigEntry<T> Hidden<T>(ConfigFile config, string key, T defaultValue, string file)
        {
            return config.Bind("Internal", key, defaultValue,
                new ConfigDescription(file, null, new ConfigurationManagerAttributes { Browsable = false }));
        }
    }
}
