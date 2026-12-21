namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>The folders a tab went to, for Back and Forward: going somewhere new forgets what was ahead.</summary>
public sealed class FolderHistory
{
    public const int MaxLength = 100;

    private readonly List<string> _folders = [];
    private int _current = -1;

    public FolderHistory(string folder)
    {
        Go(folder);
    }

    public string Current => _folders[_current];

    public bool CanGoBack => _current > 0;

    public bool CanGoForward => _current < _folders.Count - 1;

    /// <summary>Goes to a folder; the same folder again changes nothing.</summary>
    public void Go(string folder)
    {
        if (_current >= 0 && string.Equals(Current, folder, StringComparison.OrdinalIgnoreCase))
        {
            _folders[_current] = folder;

            return;
        }

        _folders.RemoveRange(_current + 1, _folders.Count - _current - 1);
        _folders.Add(folder);

        if (_folders.Count > MaxLength)
        {
            _folders.RemoveAt(0);
        }

        _current = _folders.Count - 1;
    }

    /// <returns>The folder before; null when there's none.</returns>
    public string? Back()
    {
        if (!CanGoBack)
        {
            return null;
        }

        _current--;

        return Current;
    }

    /// <returns>The folder after; null when there's none.</returns>
    public string? Forward()
    {
        if (!CanGoForward)
        {
            return null;
        }

        _current++;

        return Current;
    }

    /// <summary>The folder shown is gone: it's replaced by the one given, so Back doesn't lead to it again.</summary>
    public void Replace(string folder) => _folders[_current] = folder;
}
