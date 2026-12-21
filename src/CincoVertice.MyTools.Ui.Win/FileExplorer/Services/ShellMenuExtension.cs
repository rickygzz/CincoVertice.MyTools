using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using Microsoft.Win32;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     One program's context menu extension on its own, as 7-Zip's: made from the CLSID it registered, told the files
///     as Windows Explorer tells it, and its menu read as <see cref="ShellMenuEntry" />s, to show inside our own menu.
///     Only that program is asked, not every one as for <see cref="ShellContextMenu" />, so it's quick.
/// </summary>
public sealed class ShellMenuExtension : IDisposable
{
    private const uint FirstId = 1;
    private const uint LastId = 0x7FFF;

    private readonly object _extension;
    private readonly nint _menu;
    private readonly string? _folder;
    private bool _isDisposed;

    private ShellMenuExtension(object extension, nint menu, string? folder, IReadOnlyList<ShellMenuEntry> entries)
    {
        _extension = extension;
        _menu = menu;
        _folder = folder;
        Entries = entries;
    }

    /// <summary>Its menu's items, in order.</summary>
    public IReadOnlyList<ShellMenuEntry> Entries { get; }

    /// <summary>The CLSID a program registered its context menu with, for files or folders; null for none.</summary>
    /// <param name="name">The name of its key under ContextMenuHandlers, as "7-Zip".</param>
    public static Guid? Find(string name)
    {
        foreach (string type in (string[])["*", "Directory"])
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey($@"{type}\shellex\ContextMenuHandlers\{name}");

            if (key?.GetValue(null) is string text && Guid.TryParse(text, out Guid clsid))
            {
                return clsid;
            }
        }

        return null;
    }

    /// <summary>A program beside the extension's DLL (as 7-Zip's 7zFM.exe), for its icon; null when it isn't there.</summary>
    public static string? ProgramBeside(Guid clsid, string fileName)
    {
        using RegistryKey? key = Registry.ClassesRoot.OpenSubKey($@"CLSID\{clsid:B}\InprocServer32");

        if (key?.GetValue(null) is not string server || Path.GetDirectoryName(server.Trim('"')) is not { } folder)
        {
            return null;
        }

        string program = Path.Combine(folder, fileName);

        return File.Exists(program) ? program : null;
    }

    /// <summary>Makes the extension for files of one folder and reads its menu; null when it fails.</summary>
    public static ShellMenuExtension? Create(nint owner, Guid clsid, IReadOnlyList<string> paths)
    {
        List<nint> pidls = [];
        nint parentPidl = 0;
        nint folderPointer = 0;
        nint dataPointer = 0;
        object? folder = null;
        object? extension = null;
        nint menu = 0;

        try
        {
            foreach (string path in paths)
            {
                if (Shell32.SHParseDisplayName(path, 0, out nint pidl, 0, out _) != 0 || pidl == 0)
                {
                    return null;
                }

                pidls.Add(pidl);
            }

            if (pidls.Count == 0)
            {
                return null;
            }

            Guid folderId = Shell32.IID_IShellFolder;

            if (Shell32.SHBindToParent(pidls[0], ref folderId, out folderPointer, out _) != 0 || folderPointer == 0)
            {
                return null;
            }

            folder = Marshal.GetObjectForIUnknown(folderPointer);
            nint[] items = [.. pidls.Select(Shell32.ILFindLastID)];
            Guid dataId = Shell32.IID_IDataObject;

            if (((Shell32.IShellFolder)folder).GetUIObjectOf(
                    owner, (uint)items.Length, items, ref dataId, 0, out dataPointer) != 0
                || dataPointer == 0)
            {
                return null;
            }

            string? parent = Path.GetDirectoryName(paths[0]);

            if (parent is not null && Shell32.SHParseDisplayName(parent, 0, out parentPidl, 0, out _) != 0)
            {
                parentPidl = 0;
            }

            Type? type = Type.GetTypeFromCLSID(clsid);

            if (type is null)
            {
                return null;
            }

            extension = Activator.CreateInstance(type);

            if (extension is not Shell32.IShellExtInit init || extension is not Shell32.IContextMenu commands
                || init.Initialize(parentPidl, dataPointer, 0) < 0)
            {
                return null;
            }

            menu = User32.CreatePopupMenu();
            Shell32.ContextMenuFlags flags = Shell32.ContextMenuFlags.CMF_EXPLORE | Shell32.ContextMenuFlags.CMF_NORMAL;

            if (commands.QueryContextMenu(menu, 0, FirstId, LastId, flags) < 0)
            {
                return null;
            }

            var made = new ShellMenuExtension(extension, menu, parent, EntriesOf(menu));
            extension = null;
            menu = 0;

            return made;
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException or TypeLoadException)
        {
            // A program's extension that failed or isn't there any more: Windows Explorer leaves it out too
            return null;
        }
        finally
        {
            if (menu != 0)
            {
                User32.DestroyMenu(menu);
            }

            if (extension is not null)
            {
                Marshal.FinalReleaseComObject(extension);
            }

            if (folder is not null)
            {
                Marshal.FinalReleaseComObject(folder);
            }

            Release(folderPointer);
            Release(dataPointer);
            Shell32.ILFree(parentPidl);

            foreach (nint pidl in pidls)
            {
                Shell32.ILFree(pidl);
            }
        }
    }

    /// <summary>Runs one of its commands, as Windows Explorer does when it's chosen.</summary>
    /// <returns>Whether it ran.</returns>
    public bool Run(Form owner, uint offset)
    {
        try
        {
            ShellContextMenu.Invoke(
                (Shell32.IContextMenu)_extension, owner, (nint)offset, (nint)offset, _folder, Cursor.Position);

            return true;
        }
        catch (COMException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            User32.DestroyMenu(_menu);
            Marshal.FinalReleaseComObject(_extension);
        }
    }

    // Each item of a Windows menu, its submenus' too
    private static List<ShellMenuEntry> EntriesOf(nint menu)
    {
        List<ShellMenuEntry> entries = [];
        int count = User32.GetMenuItemCount(menu);

        for (uint position = 0; position < Math.Max(count, 0); position++)
        {
            var info = new User32.MENUITEMINFO
            {
                cbSize = (uint)Marshal.SizeOf<User32.MENUITEMINFO>(),
                fMask = User32.MIIM_FTYPE | User32.MIIM_ID | User32.MIIM_STATE | User32.MIIM_SUBMENU
                    | User32.MIIM_STRING,
            };

            if (!User32.GetMenuItemInfo(menu, position, true, ref info))
            {
                continue;
            }

            if ((info.fType & User32.MFT_SEPARATOR) != 0)
            {
                entries.Add(new ShellMenuEntry(string.Empty, null, true, false, []));

                continue;
            }

            string text = TextOf(menu, position, info.cch);
            bool isEnabled = (info.fState & User32.MFS_DISABLED) == 0;
            bool isChecked = (info.fState & User32.MFS_CHECKED) != 0;

            if (info.hSubMenu != 0)
            {
                entries.Add(new ShellMenuEntry(text, null, isEnabled, isChecked, EntriesOf(info.hSubMenu)));
            }
            else if (text.Length > 0 && info.wID >= FirstId)
            {
                entries.Add(new ShellMenuEntry(text, info.wID - FirstId, isEnabled, isChecked, []));
            }
        }

        return entries;
    }

    // An item's text: asked again with a buffer as long as the first call said
    private static string TextOf(nint menu, uint position, uint length)
    {
        nint buffer = Marshal.AllocHGlobal((int)(length + 1) * sizeof(char));

        try
        {
            var info = new User32.MENUITEMINFO
            {
                cbSize = (uint)Marshal.SizeOf<User32.MENUITEMINFO>(),
                fMask = User32.MIIM_STRING,
                dwTypeData = buffer,
                cch = length + 1,
            };

            return User32.GetMenuItemInfo(menu, position, true, ref info)
                ? Marshal.PtrToStringUni(buffer, (int)info.cch)
                : string.Empty;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void Release(nint pointer)
    {
        if (pointer != 0)
        {
            Marshal.Release(pointer);
        }
    }
}
