namespace CincoVertice.MyTools.Ui.Keyboard.Models;

/// <summary>What a key types with some keys held.</summary>
/// <param name="Text">The characters, usually one.</param>
/// <param name="IsDead">A dead key: it types nothing itself, but puts its accent on the next letter: ´ then e.</param>
public sealed record KeyboardTypedModel(string Text, bool IsDead = false);
