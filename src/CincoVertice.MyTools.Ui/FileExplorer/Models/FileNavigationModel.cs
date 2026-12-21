namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>What the toolbar's Back, Forward and Up can do for the folder in use.</summary>
public sealed record FileNavigationModel(bool CanGoBack, bool CanGoForward, bool CanGoUp);
