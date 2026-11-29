namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>A text on a key, and where.</summary>
/// <param name="IsDead">A dead key's accent, drawn apart from the characters typed at once.</param>
public sealed record KeyCapTextModel(string Text, KeyCapPlace Place, bool IsDead = false);
