using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>What the folder sizes window lists of a folder measured, the largest first.</summary>
public static class FolderSizeRows
{
    /// <summary>The rows listed at most; one more adds up the rest.</summary>
    public const int MaxRows = 1000;

    public const int MaxLargestFiles = 200;

    /// <summary>The folders and files right in a folder.</summary>
    public static IReadOnlyList<FolderSizeRowModel> Of(FolderSizeNodeModel folder)
    {
        string path = folder.Path;
        List<FolderSizeRowModel> rows =
        [
            .. folder.Folders.Select(inside => new FolderSizeRowModel(
                    inside.Name,
                    Path.Combine(path, inside.Name),
                    IsFolder: true,
                    inside.TotalSize,
                    PartOf(inside.TotalSize, folder),
                    inside.TotalFiles))
                .Concat(folder.Files.Select(file => new FolderSizeRowModel(
                    file.Name,
                    Path.Combine(path, file.Name),
                    IsFolder: false,
                    file.Size,
                    PartOf(file.Size, folder),
                    null)))
                .OrderByDescending(row => row.Size)
                .ThenBy(row => row.Name, NaturalNameComparer.Instance),
        ];

        if (rows.Count <= MaxRows)
        {
            return rows;
        }

        long rest = rows.Skip(MaxRows).Sum(row => row.Size);

        return
        [
            .. rows.Take(MaxRows),
            new FolderSizeRowModel(
                $"{rows.Count - MaxRows:N0} smaller ones", string.Empty, IsFolder: false, rest, PartOf(rest, folder), null),
        ];
    }

    /// <summary>The largest files in a folder and all those inside it, each named by its path from it.</summary>
    public static IReadOnlyList<FolderSizeRowModel> LargestFilesOf(FolderSizeNodeModel folder)
    {
        // The smallest of those kept comes out first
        var largest = new PriorityQueue<(FolderSizeNodeModel Folder, FolderSizeFileModel File), long>();

        foreach (FolderSizeNodeModel node in folder.All())
        {
            foreach (FolderSizeFileModel file in node.Files)
            {
                if (largest.Count < MaxLargestFiles)
                {
                    largest.Enqueue((node, file), file.Size);
                }
                else
                {
                    largest.EnqueueDequeue((node, file), file.Size);
                }
            }
        }

        string root = folder.Path;

        return
        [
            .. largest.UnorderedItems
                .Select(item => (Path: Path.Combine(item.Element.Folder.Path, item.Element.File.Name), item.Element.File.Size))
                .Select(file => new FolderSizeRowModel(
                    Path.GetRelativePath(root, file.Path),
                    file.Path,
                    IsFolder: false,
                    file.Size,
                    PartOf(file.Size, folder),
                    null))
                .OrderByDescending(row => row.Size)
                .ThenBy(row => row.Name, NaturalNameComparer.Instance),
        ];
    }

    private static double PartOf(long size, FolderSizeNodeModel folder) =>
        folder.TotalSize == 0 ? 0 : (double)size / folder.TotalSize;
}
