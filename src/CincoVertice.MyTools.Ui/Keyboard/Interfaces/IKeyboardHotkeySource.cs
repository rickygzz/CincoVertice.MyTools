using CincoVertice.MyTools.Ui.Keyboard.Models;

namespace CincoVertice.MyTools.Ui.Keyboard.Interfaces;

/// <summary>The hotkeys of hotkeys.cfg that can be used, as read now.</summary>
public interface IKeyboardHotkeySource
{
    IReadOnlyList<KeyboardHotkeyModel> GetHotkeys();
}
