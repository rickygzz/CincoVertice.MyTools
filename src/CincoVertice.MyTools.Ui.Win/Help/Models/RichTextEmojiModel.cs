namespace CincoVertice.MyTools.Ui.Win.Help.Models;

/// <summary>An emoji in a RichTextBox: where it starts, in the box's own positions, its length, and itself.</summary>
public readonly record struct RichTextEmojiModel(int Start, int Length, string Emoji);
