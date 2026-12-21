using System.ComponentModel;
using System.Diagnostics;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;

namespace CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

/// <summary>Opens files as a double-click in Windows Explorer does: with the program Windows has for them.</summary>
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
}
