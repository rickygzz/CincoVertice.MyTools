namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A pane's tabs, as the folders they show, and the one shown.</summary>
public sealed record FilePaneSettingsModel(IReadOnlyList<string> Tabs, int Shown = 0);
