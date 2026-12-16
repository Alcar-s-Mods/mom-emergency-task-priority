namespace EmergencyTaskPriority
{
    /// <summary>
    /// Display hints for in-game settings menus, attached to a setting as a ConfigDescription tag.
    /// This follows the BepInEx ConfigurationManager convention: menus find the class by its name and
    /// read these fields by reflection, so no reference to any menu mod is needed. Only the fields
    /// this mod uses are declared; unset (null) fields leave the menu's default behaviour.
    /// </summary>
#pragma warning disable 0649 // assigned through object initialisers, read by menus via reflection
    internal sealed class ConfigurationManagerAttributes
    {
        /// <summary>false hides the setting from the menu (for values the mod manages itself).</summary>
        public bool? Browsable;

        /// <summary>true shows the setting only when the menu's "advanced settings" option is on.</summary>
        public bool? IsAdvanced;

        /// <summary>Name shown instead of the config key.</summary>
        public string DispName;

        /// <summary>Tooltip shown instead of the description written to the .cfg file.</summary>
        public string Description;

        /// <summary>Group heading shown instead of the config section.</summary>
        public string Category;

        /// <summary>Position within the group; higher numbers come first.</summary>
        public int? Order;
    }
#pragma warning restore 0649
}
