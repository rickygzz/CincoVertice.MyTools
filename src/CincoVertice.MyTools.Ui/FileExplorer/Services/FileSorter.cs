using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     A folder's entries in the order the list shows: folders first, then files, each by the column chosen and by
///     name where that's equal. Type is the extension, which keeps files of a type together as Windows' names do.
/// </summary>
public static class FileSorter
{
    public static IReadOnlyList<FileEntryModel> Sorted(
        IEnumerable<FileEntryModel> entries, FileSortModel sort, IComparer<string>? names = null)
    {
        IComparer<string> byName = names ?? NaturalNameComparer.Instance;
        int direction = sort.IsDescending ? -1 : 1;

        int Compare(FileEntryModel a, FileEntryModel b)
        {
            if (a.IsFolder != b.IsFolder)
            {
                return a.IsFolder ? -1 : 1;
            }

            int result = sort.Column switch
            {
                FileSortColumn.Modified => a.Modified.CompareTo(b.Modified),
                FileSortColumn.Type => string.CompareOrdinal(a.Extension, b.Extension),
                FileSortColumn.Size => (a.Size ?? 0).CompareTo(b.Size ?? 0),
                _ => 0,
            };

            return direction * (result != 0 ? result : byName.Compare(a.Name, b.Name));
        }

        List<FileEntryModel> sorted = [.. entries];
        sorted.Sort(Compare);

        return sorted;
    }
}
