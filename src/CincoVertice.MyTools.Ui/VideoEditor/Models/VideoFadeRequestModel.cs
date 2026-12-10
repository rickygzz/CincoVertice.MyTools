namespace CincoVertice.MyTools.Ui.VideoEditor.Models;

/// <summary>A part's fade in or out asked for: which part, of which track, and how long (zero for none).</summary>
public sealed record VideoFadeRequestModel(bool OnSecondTrack, int Index, bool IsIn, TimeSpan Length);
