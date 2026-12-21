using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.Tests.FileExplorer;

/// <summary>Windows' copying, moving and deleting, written down: each as "Copy a, b -> folder".</summary>
internal sealed class FakeFileOperations : IFileOperations
{
    public List<string> Done { get; } = [];

    /// <summary>False: as if the user cancelled.</summary>
    public bool Result { get; set; } = true;

    public bool Copy(IReadOnlyList<string> paths, string folder) => Write("Copy", paths, folder);

    public bool Move(IReadOnlyList<string> paths, string folder) => Write("Move", paths, folder);

    public bool Delete(IReadOnlyList<string> paths, bool permanently) =>
        Write(permanently ? "Delete for good" : "Recycle", paths, null);

    private bool Write(string operation, IReadOnlyList<string> paths, string? folder)
    {
        string names = string.Join(", ", paths.Select(Path.GetFileName));
        Done.Add(folder is null ? $"{operation} {names}" : $"{operation} {names} -> {Path.GetFileName(folder)}");

        return Result;
    }
}
