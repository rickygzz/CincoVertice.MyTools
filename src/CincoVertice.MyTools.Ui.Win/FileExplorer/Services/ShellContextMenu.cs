using System.Runtime.InteropServices;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.Common.WinApi.Libs.Enums;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Windows Explorer's own context menu for files: every program's commands (7-Zip, Git, Open with...), Send to,
///     Properties. Their commands run as Explorer runs them; Rename is left to the caller, which edits the name in its
///     list. Making it takes a while (each program's extension is asked for its commands: 100 ms and more, measured,
///     twice that the first time), so the file explorer shows its own menu first and this one under "Show more
///     options", as Windows 11 does, and <see cref="WarmUp" /> loads the extensions before the first one.
/// </summary>
public sealed class ShellContextMenu : IDisposable
{
    /// <summary>The verb returned when Rename was chosen.</summary>
    public const string RenameVerb = "rename";

    private const uint FirstId = 1;
    private const uint LastId = 0x7FFF;

    private static int _isWarm;

    private readonly List<nint> _pidls;
    private readonly nint _folderPointer;
    private readonly object _folder;
    private readonly nint _menuPointer;
    private readonly object _contextMenu;
    private readonly nint _menu;

    private bool _isDisposed;

    private ShellContextMenu(
        IReadOnlyList<string> paths,
        bool isExtended,
        List<nint> pidls,
        nint folderPointer,
        object folder,
        nint menuPointer,
        object contextMenu,
        nint menu)
    {
        Paths = paths;
        IsExtended = isExtended;
        _pidls = pidls;
        _folderPointer = folderPointer;
        _folder = folder;
        _menuPointer = menuPointer;
        _contextMenu = contextMenu;
        _menu = menu;
    }

    /// <summary>The files and folders it's for.</summary>
    public IReadOnlyList<string> Paths { get; }

    /// <summary>Made with Shift held: with the commands shown only then, as Copy as path.</summary>
    public bool IsExtended { get; }

    private string? Folder => Path.GetDirectoryName(Paths[0]);

    /// <summary>Runs one of Windows' commands for files without showing the menu, as "properties".</summary>
    /// <returns>Whether Windows has that command for them.</returns>
    public static bool Run(Form owner, IReadOnlyList<string> paths, string verb)
    {
        using ShellContextMenu? menu = Create(owner.Handle, paths, isExtended: false);

        if (menu is null)
        {
            return false;
        }

        nint verbAnsi = Marshal.StringToHGlobalAnsi(verb);
        nint verbUnicode = Marshal.StringToHGlobalUni(verb);

        try
        {
            Invoke(
                (Shell32.IContextMenu)menu._contextMenu, owner, verbAnsi, verbUnicode, menu.Folder, Cursor.Position);

            return true;
        }
        catch (COMException)
        {
            return false;
        }
        finally
        {
            Marshal.FreeHGlobal(verbAnsi);
            Marshal.FreeHGlobal(verbUnicode);
        }
    }

    /// <summary>Shows the menu for files of one folder at a point of the screen, and runs what's chosen.</summary>
    /// <param name="owner">The window in front, which gets the menu's messages.</param>
    /// <param name="isExtended">Shift held: the commands shown only then, as Copy as path.</param>
    /// <returns>The verb chosen, as "delete" or <see cref="RenameVerb" /> (not run); null for none.</returns>
    public static string? Show(Form owner, IReadOnlyList<string> paths, Point screen, bool isExtended)
    {
        using ShellContextMenu? menu = Create(owner.Handle, paths, isExtended);

        return menu?.Show(owner, screen);
    }

    /// <summary>Makes the menu for files of one folder, to show it later, once; null when Windows has none.</summary>
    public static ShellContextMenu? Create(nint owner, IReadOnlyList<string> paths, bool isExtended)
    {
        List<nint> pidls = [];
        nint folderPointer = 0;
        nint menuPointer = 0;
        nint menu = 0;
        object? contextMenu = null;
        object? folder = null;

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
            Guid menuId = Shell32.IID_IContextMenu;

            if (((Shell32.IShellFolder)folder).GetUIObjectOf(
                    owner, (uint)items.Length, items, ref menuId, 0, out menuPointer) != 0
                || menuPointer == 0)
            {
                return null;
            }

            contextMenu = Marshal.GetObjectForIUnknown(menuPointer);
            menu = User32.CreatePopupMenu();
            Shell32.ContextMenuFlags flags = Shell32.ContextMenuFlags.CMF_EXPLORE
                | Shell32.ContextMenuFlags.CMF_CANRENAME
                | (isExtended ? Shell32.ContextMenuFlags.CMF_EXTENDEDVERBS : Shell32.ContextMenuFlags.CMF_NORMAL);

            if (((Shell32.IContextMenu)contextMenu).QueryContextMenu(menu, 0, FirstId, LastId, flags) < 0)
            {
                return null;
            }

            var made = new ShellContextMenu(
                [.. paths], isExtended, pidls, folderPointer, folder, menuPointer, contextMenu, menu);
            pidls = [];
            folderPointer = menuPointer = menu = 0;
            folder = contextMenu = null;

            return made;
        }
        catch (COMException)
        {
            // A program's extension that failed: Windows Explorer ignores it too
            return null;
        }
        finally
        {
            Free(pidls, folderPointer, folder, menuPointer, contextMenu, menu);
        }
    }

    /// <summary>
    ///     Makes and drops a folder's menu and a file's on a thread of their own, once a run, so the programs'
    ///     extensions are loaded before the first right-click, which took twice as long without (measured).
    /// </summary>
    public static void WarmUp(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0 || Interlocked.Exchange(ref _isWarm, 1) == 1)
        {
            return;
        }

        var thread = new Thread(() =>
        {
            foreach (string path in paths)
            {
                Create(0, [path], isExtended: false)?.Dispose();
            }
        })
        {
            IsBackground = true,
            Name = "Shell menu warm-up",
            Priority = ThreadPriority.BelowNormal,
        };

        // As the UI thread, since the extensions are made for an STA
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    /// <summary>Shows the menu made at a point of the screen, and runs what's chosen.</summary>
    /// <param name="owner">The window in front, which gets the menu's messages.</param>
    /// <returns>The verb chosen, as "delete" or <see cref="RenameVerb" /> (not run); null for none.</returns>
    public string? Show(Form owner, Point screen)
    {
        var commands = (Shell32.IContextMenu)_contextMenu;

        try
        {
            int chosen;

            using (new MenuMessages(owner, _contextMenu))
            {
                chosen = User32.TrackPopupMenuEx(
                    _menu, User32.TPM_RETURNCMD | User32.TPM_RIGHTBUTTON, screen.X, screen.Y, owner.Handle, 0);
            }

            if (chosen < FirstId)
            {
                return null;
            }

            uint offset = (uint)chosen - FirstId;
            string? verb = VerbOf(commands, offset);

            if (string.Equals(verb, RenameVerb, StringComparison.OrdinalIgnoreCase))
            {
                return RenameVerb;
            }

            Invoke(commands, owner, (nint)offset, (nint)offset, Folder, screen);

            return verb ?? string.Empty;
        }
        catch (COMException)
        {
            // A program's command that failed: Windows Explorer ignores it too
            return null;
        }
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            Free(_pidls, _folderPointer, _folder, _menuPointer, _contextMenu, _menu);
        }
    }

    private static void Free(
        List<nint> pidls, nint folderPointer, object? folder, nint menuPointer, object? contextMenu, nint menu)
    {
        if (menu != 0)
        {
            User32.DestroyMenu(menu);
        }

        Release(contextMenu, menuPointer);
        Release(folder, folderPointer);

        foreach (nint pidl in pidls)
        {
            Shell32.ILFree(pidl);
        }

        pidls.Clear();
    }

    // The language-independent name of a command, as "delete" or "properties"; null for one without
    private static string? VerbOf(Shell32.IContextMenu commands, uint offset)
    {
        const int Length = 256;
        nint buffer = Marshal.AllocHGlobal(Length * sizeof(char));

        try
        {
            Marshal.WriteInt16(buffer, 0);

            return commands.GetCommandString(offset, Shell32.GCS_VERBW, 0, buffer, Length) == 0
                ? Marshal.PtrToStringUni(buffer)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>
    ///     Runs a command by its place in the menu (an offset passed as a pointer) or by its verb, in ANSI and Unicode.
    /// </summary>
    internal static void Invoke(
        Shell32.IContextMenu commands, Form owner, nint verbAnsi, nint verbUnicode, string? folder, Point screen)
    {
        nint directory = folder is null ? 0 : Marshal.StringToHGlobalUni(folder);
        nint directoryAnsi = folder is null ? 0 : Marshal.StringToHGlobalAnsi(folder);
        Keys modifiers = Control.ModifierKeys;

        try
        {
            var info = new Shell32.CMINVOKECOMMANDINFOEX
            {
                cbSize = Marshal.SizeOf<Shell32.CMINVOKECOMMANDINFOEX>(),
                fMask = Shell32.InvokeCommandFlags.CMIC_MASK_UNICODE | Shell32.InvokeCommandFlags.CMIC_MASK_PTINVOKE
                    | (modifiers.HasFlag(Keys.Control) ? Shell32.InvokeCommandFlags.CMIC_MASK_CONTROL_DOWN : 0)
                    | (modifiers.HasFlag(Keys.Shift) ? Shell32.InvokeCommandFlags.CMIC_MASK_SHIFT_DOWN : 0),
                hwnd = owner.Handle,
                lpVerb = verbAnsi,
                lpVerbW = verbUnicode,
                lpDirectory = directoryAnsi,
                lpDirectoryW = directory,
                nShow = (int)SW.SW_SHOWNORMAL,
                ptInvokeX = screen.X,
                ptInvokeY = screen.Y,
            };

            commands.InvokeCommand(ref info);
        }
        finally
        {
            Marshal.FreeHGlobal(directory);
            Marshal.FreeHGlobal(directoryAnsi);
        }
    }

    private static void Release(object? wrapper, nint pointer)
    {
        if (wrapper is not null)
        {
            Marshal.FinalReleaseComObject(wrapper);
        }

        if (pointer != 0)
        {
            Marshal.Release(pointer);
        }
    }

    /// <summary>
    ///     While the menu shows, gives its messages to the context menu, which draws Send to's and Open with's items
    ///     and fills them when they open.
    /// </summary>
    private sealed class MenuMessages : NativeWindow, IDisposable
    {
        private readonly Shell32.IContextMenu2? _menu2;
        private readonly Shell32.IContextMenu3? _menu3;

        public MenuMessages(Form owner, object contextMenu)
        {
            _menu2 = contextMenu as Shell32.IContextMenu2;
            _menu3 = contextMenu as Shell32.IContextMenu3;
            AssignHandle(owner.Handle);
        }

        public void Dispose() => ReleaseHandle();

        protected override void WndProc(ref Message m)
        {
            var message = (WM)m.Msg;

            if (message is WM.WM_INITMENUPOPUP or WM.WM_DRAWITEM or WM.WM_MEASUREITEM or WM.WM_MENUCHAR)
            {
                if (_menu3 is not null && _menu3.HandleMenuMsg2((uint)m.Msg, m.WParam, m.LParam, out nint result) == 0)
                {
                    m.Result = result;

                    return;
                }

                if (_menu2 is not null && _menu2.HandleMenuMsg((uint)m.Msg, m.WParam, m.LParam) == 0)
                {
                    m.Result = message == WM.WM_INITMENUPOPUP ? 0 : 1;

                    return;
                }
            }

            base.WndProc(ref m);
        }
    }
}
