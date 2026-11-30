using System.Text;
using CincoVertice.Common.Utils.Helpers;
using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.Win.Shell.Actions;
using CincoVertice.MyTools.Ui.Win.Shell.Services.Config;

namespace CincoVertice.MyTools.Ui.Win.HotkeyEditor.Services;

/// <summary>
///     hotkeys.cfg next to the exe: made with the defaults when there's none, as the tray does, and saved through
///     <see cref="AtomicFile"/> with the byte order mark it had. Saving it reloads the hotkeys (HotkeyFilesWatcher).
/// </summary>
public sealed class HotkeyFileStore : IHotkeyFileStore
{
    private static readonly byte[] _bom = [0xEF, 0xBB, 0xBF];

    private readonly HotkeyConfigService _config;
    private readonly Func<IReadOnlyCollection<IAppAction>> _actions;

    /// <param name="actions">The actions now, for a new file's defaults; asked only then.</param>
    public HotkeyFileStore(HotkeyConfigService config, Func<IReadOnlyCollection<IAppAction>> actions)
    {
        _config = config;
        _actions = actions;
    }

    public string? Read()
    {
        try
        {
            if (!File.Exists(_config.FilePath))
            {
                _config.Load(_actions());
            }

            return File.ReadAllText(_config.FilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public string? Write(string text)
    {
        try
        {
            AtomicFile.WriteAllText(_config.FilePath, text, new UTF8Encoding(HasBom()));

            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }

    private bool HasBom()
    {
        try
        {
            using FileStream file = File.OpenRead(_config.FilePath);
            byte[] start = new byte[3];

            return file.Read(start, 0, 3) == 3 && start.AsSpan().SequenceEqual(_bom);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
