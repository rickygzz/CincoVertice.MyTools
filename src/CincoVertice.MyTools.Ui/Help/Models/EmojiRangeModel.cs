namespace CincoVertice.MyTools.Ui.Help.Models;

/// <summary>An emoji in a text: where it starts, and how many characters it takes with its modifiers.</summary>
public readonly record struct EmojiRangeModel(int Start, int Length);
