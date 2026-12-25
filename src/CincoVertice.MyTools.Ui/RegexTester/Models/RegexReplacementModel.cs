namespace CincoVertice.MyTools.Ui.RegexTester.Models;

/// <summary>What a match became, and where that is in the text replaced.</summary>
/// <param name="Number">The match's number, from 1.</param>
public sealed record RegexReplacementModel(int Number, int Start, int Length);
