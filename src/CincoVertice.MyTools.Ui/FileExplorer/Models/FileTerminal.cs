namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>A command line program a folder is opened in.</summary>
public enum FileTerminal
{
    /// <summary>PowerShell 7 when installed, else Windows PowerShell.</summary>
    PowerShell,

    /// <summary>Git for Windows' Bash.</summary>
    GitBash,
}
