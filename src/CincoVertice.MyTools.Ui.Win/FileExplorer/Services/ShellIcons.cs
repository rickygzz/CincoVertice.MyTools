using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Files' icons and type names, as Windows Explorer shows them, asked once per extension without opening any
///     file (which is what keeps a folder of thousands quick). Programs, shortcuts and icon files have their own icon,
///     read from the file, while a folder doesn't hold too many of them.
/// </summary>
public sealed class ShellIcons : IDisposable
{
    /// <summary>A folder holding more files of their own icon than this shows them with their type's icon.</summary>
    public const int MaxOwnIcons = 300;

    private const uint FolderAttribute = 0x10;
    private const uint FileAttribute = 0x80;
    private const string FolderKey = "<folder>";

    private static readonly HashSet<string> OwnIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".lnk", ".ico", ".url", ".msc", ".cpl", ".scr", ".appref-ms",
    };

    private readonly Dictionary<string, int> _indexes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _types = new(StringComparer.OrdinalIgnoreCase);

    // Windows' small icons, or its large ones for a larger size
    private Shell32.FileInfoFlags _iconSize = Shell32.FileInfoFlags.SHGFI_SMALLICON;

    public ShellIcons()
    {
        Images = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(16, 16) };
    }

    /// <summary>The icons, for the lists' SmallImageList.</summary>
    public ImageList Images { get; }

    /// <summary>
    ///     Icons at another size, for a monitor's scaling or the zoom: those made before are made again when asked,
    ///     from Windows' large icons once its small ones would be stretched.
    /// </summary>
    public void Resize(int size)
    {
        if (Images.ImageSize.Width == size)
        {
            return;
        }

        Images.Images.Clear();
        Images.ImageSize = new Size(size, size);
        _indexes.Clear();
        _iconSize = size > SystemInformation.SmallIconSize.Width
            ? Shell32.FileInfoFlags.SHGFI_LARGEICON
            : Shell32.FileInfoFlags.SHGFI_SMALLICON;
    }

    /// <returns>Whether the entry is of a kind with its own icon, read from the file.</returns>
    public static bool HasOwnIcon(FileEntryModel entry) => !entry.IsFolder && OwnIcons.Contains(entry.Extension);

    /// <param name="ownIcon">Its own icon, read from the file; else its type's.</param>
    /// <returns>Its icon's place in <see cref="Images" />; -1 when Windows has none.</returns>
    public int IndexOf(FileEntryModel entry, bool ownIcon)
    {
        bool isOwn = ownIcon && HasOwnIcon(entry);
        string key = entry.IsFolder ? FolderKey : isOwn ? entry.Path : entry.Extension;

        if (_indexes.TryGetValue(key, out int index))
        {
            return index;
        }

        Shell32.SHFILEINFO info =
            Ask(entry, isOwn, Shell32.FileInfoFlags.SHGFI_ICON | _iconSize);

        return _indexes[key] = Add(info.hIcon);
    }

    // The icon added to the list and freed; -1 for none
    private int Add(nint handle)
    {
        if (handle == 0)
        {
            return -1;
        }

        try
        {
            using var icon = Icon.FromHandle(handle);
            Images.Images.Add(icon);

            return Images.Images.Count - 1;
        }
        catch (Exception exception) when (exception is ArgumentException or ExternalException)
        {
            // An icon Windows gave that GDI+ can't read: shown without one
            return -1;
        }
        finally
        {
            User32.DestroyIcon(handle);
        }
    }

    /// <summary>The icon of any folder, for the tree.</summary>
    public int FolderIndex =>
        IndexOf(new FileEntryModel(string.Empty, string.Empty, IsFolder: true, null, default), ownIcon: false);

    /// <returns>A drive's icon (a disk, a USB stick, a network drive); -1 when Windows has none.</returns>
    public int IndexOfDrive(string root)
    {
        if (_indexes.TryGetValue(root, out int index))
        {
            return index;
        }

        var info = new Shell32.SHFILEINFO();
        Shell32.SHGetFileInfo(
            root, 0, ref info, (uint)Marshal.SizeOf<Shell32.SHFILEINFO>(),
            Shell32.FileInfoFlags.SHGFI_ICON | _iconSize);

        return _indexes[root] = Add(info.hIcon);
    }

    /// <returns>Its type as Windows names it ("Text Document", "File folder").</returns>
    public string TypeOf(FileEntryModel entry)
    {
        string key = entry.IsFolder ? FolderKey : entry.Extension;

        if (!_types.TryGetValue(key, out string? type))
        {
            type = Ask(entry, isOwn: false, Shell32.FileInfoFlags.SHGFI_TYPENAME).szTypeName ?? string.Empty;
            _types[key] = type;
        }

        return type;
    }

    public void Dispose() => Images.Dispose();

    private static Shell32.SHFILEINFO Ask(FileEntryModel entry, bool isOwn, Shell32.FileInfoFlags flags)
    {
        var info = new Shell32.SHFILEINFO();
        uint size = (uint)Marshal.SizeOf<Shell32.SHFILEINFO>();

        if (isOwn)
        {
            Shell32.SHGetFileInfo(entry.Path, 0, ref info, size, flags);
        }
        else
        {
            // Only the name's extension counts here: no file is opened
            string name = entry.IsFolder ? "folder" : "file" + entry.Extension;
            uint attributes = entry.IsFolder ? FolderAttribute : FileAttribute;
            Shell32.SHGetFileInfo(
                name, attributes, ref info, size, flags | Shell32.FileInfoFlags.SHGFI_USEFILEATTRIBUTES);
        }

        return info;
    }
}
