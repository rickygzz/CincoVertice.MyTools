namespace CincoVertice.MyTools.Ui.Notes.Models;

/// <summary>What to find, in a note or in all of them.</summary>
public sealed record NoteFindModel(string Query, bool MatchCase);
