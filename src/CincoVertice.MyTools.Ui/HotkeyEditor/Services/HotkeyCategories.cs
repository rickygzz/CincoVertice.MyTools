using CincoVertice.MyTools.Ui.HotkeyEditor.Models;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Services;

/// <summary>Which list of the hotkeys window each action goes in.</summary>
public static class HotkeyCategories
{
    /// <summary>The built-in actions about My Tools' own settings; every other built-in one is an action.</summary>
    public static IReadOnlySet<string> ConfigurationActions { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "BackUpSettings",
        "RestoreSettings",
        "EditActivitySettings",
        "EditHotkeys",
        "OpenHotkeyEditor",
        "EditScripts",
        "OpenScriptsFolder",
        "EditZones",
        "ShowHelp",
        "ShowKeyboard",
    };

    public static HotkeyCategory Of(string actionName, bool isScript) =>
        isScript ? HotkeyCategory.Scripts
        : ConfigurationActions.Contains(actionName) ? HotkeyCategory.Configuration
        : HotkeyCategory.Actions;

    /// <summary>The title of its list.</summary>
    public static string TitleOf(HotkeyCategory category) => category switch
    {
        HotkeyCategory.Configuration => "Configuration",
        HotkeyCategory.Scripts => "Scripts",
        _ => "Actions",
    };
}
