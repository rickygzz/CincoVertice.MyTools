using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.Diagramming.Services;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Files' icons and type names, as Windows Explorer shows them, asked once per extension without opening any
///     file (which is what keeps a folder of thousands quick). Programs, shortcuts and icon files have their own icon,
///     read from the file, while a folder doesn't hold too many of them. With an icon theme, files and folders have
///     its icons by name instead (but those of their own), drawn from its SVG files once per icon and size; drives
///     keep Windows'. Use it on the UI thread only, as the SVG drawing.
/// </summary>
public sealed class ShellIcons : IDisposable
{
    /// <summary>A folder holding more files of their own icon than this shows them with their type's icon.</summary>
    public const int MaxOwnIcons = 300;

    private const uint FolderAttribute = 0x10;
    private const uint FileAttribute = 0x80;
    private const string FolderKey = "<folder>";
    private const string ThemeKey = "<theme>";

    private static readonly HashSet<string> OwnIcons = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".lnk", ".ico", ".url", ".msc", ".cpl", ".scr", ".appref-ms",
    };

    private readonly Dictionary<string, int> _indexes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _types = new(StringComparer.OrdinalIgnoreCase);

    // Each theme icon's SVG, read once; null for one that can't be read
    private readonly Dictionary<string, string?> _markups = new(StringComparer.Ordinal);

    // The theme's pictures, which the image list keeps using: freed when it's emptied
    private readonly List<Bitmap> _pictures = [];

    // Windows' small icons, or its large ones for a larger size
    private Shell32.FileInfoFlags _iconSize = Shell32.FileInfoFlags.SHGFI_SMALLICON;
    private FileIconTheme? _theme;
    private bool _isLight;

    public ShellIcons()
    {
        Images = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(16, 16) };
    }

    /// <summary>The icons, for the lists' SmallImageList.</summary>
    public ImageList Images { get; }

    /// <summary>The icon theme shown; null for Windows' icons.</summary>
    public FileIconTheme? Theme => _theme;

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

        Clear();
        Images.ImageSize = new Size(size, size);
        _iconSize = size > SystemInformation.SmallIconSize.Width
            ? Shell32.FileInfoFlags.SHGFI_LARGEICON
            : Shell32.FileInfoFlags.SHGFI_SMALLICON;
    }

    /// <summary>Shows a theme's icons, or Windows' for null; those made before are made again when asked.</summary>
    /// <param name="isLight">Light colors around them, for which some of the theme's icons have versions.</param>
    /// <returns>Whether the icons changed.</returns>
    public bool ShowTheme(FileIconTheme? theme, bool isLight)
    {
        if (ReferenceEquals(theme, _theme) && (theme is null || isLight == _isLight))
        {
            return false;
        }

        if (!ReferenceEquals(theme, _theme))
        {
            _markups.Clear();
        }

        _theme = theme;
        _isLight = isLight;
        Clear();

        return true;
    }

    /// <returns>Whether the entry is of a kind with its own icon, read from the file.</returns>
    public static bool HasOwnIcon(FileEntryModel entry) => !entry.IsFolder && OwnIcons.Contains(entry.Extension);

    /// <param name="ownIcon">Its own icon, read from the file; else its type's.</param>
    /// <returns>Its icon's place in <see cref="Images" />; -1 when Windows has none.</returns>
    public int IndexOf(FileEntryModel entry, bool ownIcon)
    {
        bool isOwn = ownIcon && HasOwnIcon(entry);

        if (!isOwn && _theme?.IconOf(entry.Name, entry.IsFolder, isLight: _isLight) is string icon
            && IndexOfIcon(icon) is int themed and >= 0)
        {
            return themed;
        }

        string key = entry.IsFolder ? FolderKey : isOwn ? entry.Path : entry.Extension;

        if (_indexes.TryGetValue(key, out int index))
        {
            return index;
        }

        Shell32.SHFILEINFO info =
            Ask(entry, isOwn, Shell32.FileInfoFlags.SHGFI_ICON | _iconSize);

        return _indexes[key] = Add(info.hIcon);
    }

    /// <summary>The icon of any folder, as Windows shows it.</summary>
    public int FolderIndex =>
        IndexOf(new FileEntryModel(string.Empty, string.Empty, IsFolder: true, null, default), ownIcon: false);

    /// <returns>The icon of a folder of the tree: the theme's by its name, open or not; else any folder's.</returns>
    public int IndexOfFolder(string path, bool isOpen = false)
    {
        string name = Path.GetFileName(path.TrimEnd('\\', '/'));

        return _theme?.IconOf(name, isFolder: true, isOpen, _isLight) is string icon
               && IndexOfIcon(icon) is int themed and >= 0
            ? themed
            : FolderIndex;
    }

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

    /// <returns>A theme icon's SVG drawn at a size, as the lists show it; null when it can't be drawn.</returns>
    public static Bitmap? Draw(string markup, int size)
    {
        if (SvgImageRenderer.RenderPixels(markup, size, size) is not byte[] pixels)
        {
            return null;
        }

        // Straight alpha, as the image list takes it: premultiplied, the edges came out dark
        using Bitmap drawn = SvgImageRenderer.ToBitmap(pixels, size, size);
        var picture = new Bitmap(size, size, PixelFormat.Format32bppArgb);

        using (Graphics graphics = Graphics.FromImage(picture))
        {
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.DrawImage(drawn, 0, 0, size, size);
        }

        return picture;
    }

    public void Dispose()
    {
        Clear();
        Images.Dispose();
    }

    // Every icon made again when asked
    private void Clear()
    {
        Images.Images.Clear();
        _indexes.Clear();

        foreach (Bitmap picture in _pictures)
        {
            picture.Dispose();
        }

        _pictures.Clear();
    }

    // A theme icon's place, drawn the first time; -1 when it can't be
    private int IndexOfIcon(string icon)
    {
        string key = ThemeKey + icon;

        if (_indexes.TryGetValue(key, out int index))
        {
            return index;
        }

        if (!_markups.TryGetValue(icon, out string? markup))
        {
            markup = _markups[icon] = MarkupOf(_theme?.PathOf(icon));
        }

        if (markup is null || Draw(markup, Images.ImageSize.Width) is not Bitmap picture)
        {
            return _indexes[key] = -1;
        }

        _pictures.Add(picture);
        Images.Images.Add(picture);

        return _indexes[key] = Images.Images.Count - 1;
    }

    private static string? MarkupOf(string? path)
    {
        try
        {
            return path is not null && File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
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
