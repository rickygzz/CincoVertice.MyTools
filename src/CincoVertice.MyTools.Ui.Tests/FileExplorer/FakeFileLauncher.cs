using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

internal sealed class FakeFileLauncher : IFileLauncher
{
    public List<string> Opened { get; } = [];

    public List<string> ShownInExplorer { get; } = [];

    public List<IReadOnlyList<string>> OpenedInCode { get; } = [];

    /// <summary>Files that have no program to open them.</summary>
    public HashSet<string> Failing { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool HasCode { get; set; } = true;

    /// <summary>Visual Studio Code is there, but doesn't start.</summary>
    public bool CodeFails { get; set; }

    public void Open(string path)
    {
        if (Failing.Contains(path))
        {
            throw new InvalidOperationException($"{Path.GetFileName(path)} can't be opened.");
        }

        Opened.Add(path);
    }

    public void ShowInExplorer(string folder, string? selected = null) => ShownInExplorer.Add(selected ?? folder);

    public void OpenInCode(IReadOnlyList<string> paths)
    {
        if (CodeFails)
        {
            throw new InvalidOperationException("Visual Studio Code can't be opened.");
        }

        OpenedInCode.Add(paths);
    }
}
