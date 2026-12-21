namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     A folder to go to in a pane, as typed or chosen: a path, relative to the folder shown, or with %VARIABLES%.
/// </summary>
public sealed record FileAddressModel(int Pane, string Text, bool InNewTab = false);
