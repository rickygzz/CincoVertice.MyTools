namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>An item of a program's context menu, read from its Windows menu: a command, a line, or a submenu.</summary>
/// <param name="Text">Its text, with its &amp; before the access key; empty for a line.</param>
/// <param name="Offset">The command's offset, which runs it; null for a line or a submenu.</param>
public sealed record ShellMenuEntry(
    string Text,
    uint? Offset,
    bool IsEnabled,
    bool IsChecked,
    IReadOnlyList<ShellMenuEntry> Children)
{
    public bool IsSeparator => Text.Length == 0 && Offset is null && Children.Count == 0;
}
