namespace CincoVertice.MyTools.Ui.FileExplorer.Models;

/// <summary>
///     A folder measured: its files, the folders in it, and what all of it takes. Paths are made from the parents', not
///     kept: a drive has hundreds of thousands of them.
/// </summary>
/// <param name="name">Its name; for the folder measured, its whole path.</param>
public sealed class FolderSizeNodeModel(string name, FolderSizeNodeModel? parent)
{
    public string Name { get; } = name;

    public FolderSizeNodeModel? Parent { get; } = parent;

    public string Path => Parent is null ? Name : System.IO.Path.Combine(Parent.Path, Name);

    /// <summary>The files right in it.</summary>
    public IReadOnlyList<FolderSizeFileModel> Files { get; set; } = [];

    public IReadOnlyList<FolderSizeNodeModel> Folders { get; set; } = [];

    /// <summary>Whether Windows didn't let it be read, or not all of it.</summary>
    public bool IsUnread { get; set; }

    /// <summary>The files right in it that are only online, as OneDrive's: they take no space here.</summary>
    public int OnlineOnly { get; set; }

    /// <summary>What all the files in it take, those in its folders too, in bytes.</summary>
    public long TotalSize { get; private set; }

    public int TotalFiles { get; private set; }

    public int TotalFolders { get; private set; }

    public int TotalUnread { get; private set; }

    public int TotalOnlineOnly { get; private set; }

    /// <summary>It and every folder in it, each before those inside it.</summary>
    public IEnumerable<FolderSizeNodeModel> All()
    {
        var waiting = new Stack<FolderSizeNodeModel>([this]);

        while (waiting.TryPop(out FolderSizeNodeModel? node))
        {
            yield return node;

            foreach (FolderSizeNodeModel folder in node.Folders)
            {
                waiting.Push(folder);
            }
        }
    }

    /// <summary>Adds it all up, once everything is read.</summary>
    public void AddUp()
    {
        // The innermost first
        foreach (FolderSizeNodeModel node in All().Reverse())
        {
            node.TotalSize = node.Files.Sum(file => file.Size) + node.Folders.Sum(folder => folder.TotalSize);
            node.TotalFiles = node.Files.Count + node.Folders.Sum(folder => folder.TotalFiles);
            node.TotalFolders = node.Folders.Count + node.Folders.Sum(folder => folder.TotalFolders);
            node.TotalUnread = (node.IsUnread ? 1 : 0) + node.Folders.Sum(folder => folder.TotalUnread);
            node.TotalOnlineOnly = node.OnlineOnly + node.Folders.Sum(folder => folder.TotalOnlineOnly);
        }
    }
}
