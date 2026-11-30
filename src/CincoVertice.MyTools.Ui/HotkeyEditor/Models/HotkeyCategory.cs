namespace CincoVertice.MyTools.Ui.HotkeyEditor.Models;

/// <summary>Which list of the hotkeys window an action is in, in the order they're shown.</summary>
public enum HotkeyCategory
{
    /// <summary>The tools: snips, the calculator, zones...</summary>
    Actions,

    /// <summary>What changes or shows My Tools' own settings: its config files, backups, help.</summary>
    Configuration,

    /// <summary>The user's scripts, from config\scripts.</summary>
    Scripts,
}
