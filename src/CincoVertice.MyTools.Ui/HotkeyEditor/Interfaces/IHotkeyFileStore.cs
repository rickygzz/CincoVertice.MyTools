namespace CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;

/// <summary>hotkeys.cfg, as text: the app reloads its hotkeys whenever it's saved.</summary>
public interface IHotkeyFileStore
{
    /// <returns>The file's text, made with the defaults first when there's none; null when it can't be read.</returns>
    string? Read();

    /// <returns>Why it couldn't be saved; null when it was.</returns>
    string? Write(string text);
}
