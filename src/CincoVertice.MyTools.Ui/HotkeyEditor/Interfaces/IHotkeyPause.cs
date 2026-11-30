namespace CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;

/// <summary>
///     Turns the app's hotkeys off while a shortcut is pressed to be assigned, or Windows would run the action that has
///     it instead of telling the window; and on again after.
/// </summary>
public interface IHotkeyPause
{
    void Pause();

    void Resume();
}
