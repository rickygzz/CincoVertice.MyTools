namespace CincoVertice.MyTools.Ui.Calculator.Models;

/// <summary>A line that asks for a translation: the language to translate to (pt, en, es), and the text.</summary>
public sealed record CalculatorTranslationModel(string Target, string Text);
