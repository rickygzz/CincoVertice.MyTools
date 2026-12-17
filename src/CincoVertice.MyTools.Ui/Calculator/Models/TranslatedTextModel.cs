namespace CincoVertice.MyTools.Ui.Calculator.Models;

/// <summary>A text translated, and the language it was found to be in; null when the service didn't say.</summary>
public sealed record TranslatedTextModel(string Text, string? Source);
