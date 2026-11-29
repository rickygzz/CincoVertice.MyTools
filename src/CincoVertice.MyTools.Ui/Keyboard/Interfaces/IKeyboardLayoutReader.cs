using CincoVertice.MyTools.Ui.Keyboard.Models;

namespace CincoVertice.MyTools.Ui.Keyboard.Interfaces;

/// <summary>The keyboard layout typing in the window now, as Windows has it.</summary>
public interface IKeyboardLayoutReader
{
    /// <param name="keys">The keys to read, with the virtual key of those the layout can't say.</param>
    KeyboardLayoutModel Read(IReadOnlyList<KeyboardKeyModel> keys);
}
