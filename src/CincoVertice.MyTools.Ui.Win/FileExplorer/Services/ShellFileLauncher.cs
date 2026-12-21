using System.ComponentModel;
using System.Diagnostics;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using Microsoft.Win32;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>
///     Opens files as a double-click in Windows Explorer does: with the program Windows has for them; or in Visual Studio
///     Code or WinMerge, started with the paths; or a folder in PowerShell or Git Bash.
/// </summary>
public sealed class ShellFileLauncher : IFileLauncher
{
    // ERROR_CANCELLED: the user closed Windows' "How do you want to open this file?"
    private const int Cancelled = 1223;

    public void Open(string path)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
            });
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == Cancelled)
        {
            // Chose nothing
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"{Path.GetFileName(path)} can't be opened: {exception.Message}");
        }
    }

    public bool HasCode => CodePath() is not null;

    public void OpenInCode(IReadOnlyList<string> paths) => Start(CodePath(), "Visual Studio Code", paths);

    public bool HasWinMerge => WinMergePath() is not null;

    public void CompareInWinMerge(IReadOnlyList<string> paths) => Start(WinMergePath(), "WinMerge", paths);

    public bool HasGitBash => GitBashPath() is not null;

    public void OpenTerminal(FileTerminal terminal, string folder)
    {
        (string? program, string name) = terminal == FileTerminal.GitBash
            ? (GitBashPath(), "Git Bash")
            : (PowerShellPath(), "PowerShell");

        if (program is null)
        {
            throw new InvalidOperationException($"{name} isn't installed.");
        }

        try
        {
            // Its own console window, which Windows gives to Windows Terminal when that's the default terminal
            using Process? process =
                Process.Start(new ProcessStartInfo(program) { UseShellExecute = true, WorkingDirectory = folder });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"{name} can't be opened: {exception.Message}");
        }
    }

    public void ShowInExplorer(string folder, string? selected = null)
    {
        string arguments = selected is null ? $"\"{folder}\"" : $"/select,\"{selected}\"";

        try
        {
            using Process? process =
                Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Windows Explorer can't be opened: {exception.Message}");
        }
    }

    // A program given the paths as its arguments, each its own
    private static void Start(string? program, string name, IReadOnlyList<string> paths)
    {
        if (program is null)
        {
            throw new InvalidOperationException($"{name} isn't installed.");
        }

        var start = new ProcessStartInfo(program) { UseShellExecute = false };

        foreach (string path in paths)
        {
            start.ArgumentList.Add(path);
        }

        try
        {
            using Process? process = Process.Start(start);
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"{name} can't be opened: {exception.Message}");
        }
    }

    // Code.exe, as its installer registers it for Open with (for one user or all), else where it installs by default
    internal static string? CodePath()
    {
        using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(@"Applications\Code.exe\shell\open\command");
        string? registered = key?.GetValue(null) is string command ? ProgramOf(command) : null;
        string[] candidates =
        [
            registered ?? string.Empty,
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "Microsoft VS Code",
                "Code.exe"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft VS Code", "Code.exe"),
        ];

        return candidates.FirstOrDefault(path => path.Length > 0 && File.Exists(path));
    }

    // WinMergeU.exe, as its installer registers it (for all users or one), else where it installs by default
    internal static string? WinMergePath()
    {
        const string key = @"SOFTWARE\Thingamahoochie\WinMerge";

        using RegistryKey? machine = Registry.LocalMachine.OpenSubKey(key);
        using RegistryKey? user = Registry.CurrentUser.OpenSubKey(key);
        string[] candidates =
        [
            machine?.GetValue("Executable") as string ?? string.Empty,
            user?.GetValue("Executable") as string ?? string.Empty,
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WinMerge", "WinMergeU.exe"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "WinMerge",
                "WinMergeU.exe"),
        ];

        return candidates.FirstOrDefault(path => path.Length > 0 && File.Exists(path));
    }

    // PowerShell 7 (pwsh.exe), as its installer registers it, else where it installs; else Windows PowerShell
    internal static string? PowerShellPath()
    {
        using RegistryKey? versions =
            Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\PowerShellCore\InstalledVersions");
        IEnumerable<string> registered = (versions?.GetSubKeyNames() ?? []).Select(name =>
        {
            using RegistryKey? version = versions?.OpenSubKey(name);

            return version?.GetValue("InstallLocation") is string folder
                ? Path.Combine(folder, "pwsh.exe")
                : string.Empty;
        });
        string[] candidates =
        [
            .. registered,
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerShell", "7", "pwsh.exe"),
            Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
        ];

        return candidates.FirstOrDefault(path => path.Length > 0 && File.Exists(path));
    }

    // git-bash.exe, in the folder Git for Windows registers (for all users or one), else where it installs by default
    internal static string? GitBashPath()
    {
        const string key = @"SOFTWARE\GitForWindows";

        using RegistryKey? machine = Registry.LocalMachine.OpenSubKey(key);
        using RegistryKey? user = Registry.CurrentUser.OpenSubKey(key);
        string[] folders =
        [
            machine?.GetValue("InstallPath") as string ?? string.Empty,
            user?.GetValue("InstallPath") as string ?? string.Empty,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git"),
        ];

        return folders.Where(folder => folder.Length > 0)
            .Select(folder => Path.Combine(folder, "git-bash.exe"))
            .FirstOrDefault(File.Exists);
    }

    // The program of a command line: its first part, quoted or not
    private static string ProgramOf(string command)
    {
        string trimmed = command.Trim();

        if (trimmed.StartsWith('"'))
        {
            int end = trimmed.IndexOf('"', 1);

            return end > 1 ? trimmed[1..end] : string.Empty;
        }

        int space = trimmed.IndexOf(' ', StringComparison.Ordinal);

        return space < 0 ? trimmed : trimmed[..space];
    }
}
