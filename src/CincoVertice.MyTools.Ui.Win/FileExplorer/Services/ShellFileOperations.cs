using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Services;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Copying, moving and deleting through SHFileOperation: Windows' own progress window, its questions when a name
///     is taken, the Recycle Bin, and Ctrl+Z in Windows Explorer afterwards.
/// </summary>
public sealed class ShellFileOperations : IFileOperations
{
    private readonly Func<nint> _owner;

    /// <param name="owner">The window Windows' progress and questions belong to.</param>
    public ShellFileOperations(Func<nint> owner)
    {
        _owner = owner;
    }

    public bool Copy(IReadOnlyList<string> paths, string folder)
    {
        // Into its own folder: "a - Copy.txt", as Ctrl+C, Ctrl+V does in Windows Explorer
        bool isSameFolder = paths.Any(
            path => FileAddress.ParentOf(path) is string parent && FileAddress.AreSame(parent, folder));

        return Run(
            Shell32.FileOperation.FO_COPY,
            paths,
            folder,
            isSameFolder ? Shell32.FileOperationFlags.FOF_RENAMEONCOLLISION : 0);
    }

    public bool Move(IReadOnlyList<string> paths, string folder) =>
        Run(Shell32.FileOperation.FO_MOVE, paths, folder, 0);

    public bool Delete(IReadOnlyList<string> paths, bool permanently) =>
        Run(Shell32.FileOperation.FO_DELETE, paths, null, permanently ? 0 : Shell32.FileOperationFlags.FOF_ALLOWUNDO);

    private bool Run(
        Shell32.FileOperation operation,
        IReadOnlyList<string> paths,
        string? folder,
        Shell32.FileOperationFlags flags)
    {
        if (paths.Count == 0)
        {
            return false;
        }

        // Each path ends with a zero, and the list with another: the marshaller adds the last one
        var operationInfo = new Shell32.SHFILEOPSTRUCT
        {
            hwnd = _owner(),
            wFunc = operation,
            pFrom = string.Join('\0', paths) + '\0',
            pTo = folder is null ? null : folder + '\0',
            fFlags = flags | Shell32.FileOperationFlags.FOF_NOCONFIRMMKDIR,
        };

        return Shell32.SHFileOperation(ref operationInfo) == 0 && !operationInfo.fAnyOperationsAborted;
    }
}
