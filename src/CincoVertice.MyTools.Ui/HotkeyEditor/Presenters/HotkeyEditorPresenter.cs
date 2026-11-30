using CincoVertice.MyTools.Ui.HotkeyEditor.Interfaces;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.HotkeyEditor.Services;
using CincoVertice.MyTools.Ui.HotkeyEditor.Views;

namespace CincoVertice.MyTools.Ui.HotkeyEditor.Presenters;

/// <summary>
///     The hotkeys window: every action and script with its shortcut from hotkeys.cfg, or none. Assigning waits for
///     the shortcut to be pressed, with the app's hotkeys off meanwhile, and writes it on the action's line (turned on
///     again when it was off); removing turns the line off with a #. Each change is saved at once, which reloads the
///     hotkeys, and the file is read again before each, and when the window comes back, so it's never out of date.
/// </summary>
public sealed class HotkeyEditorPresenter
{
    private readonly IHotkeyEditorView _view;
    private readonly IHotkeyFileStore _store;
    private readonly IShortcutChecker _checker;
    private readonly IHotkeyPause _pause;
    private readonly Func<IReadOnlyList<HotkeyActionModel>> _actions;
    private readonly Action _editAsText;
    private readonly IHotkeyEditorSettingsStore? _settings;

    private string _text = string.Empty;
    private IReadOnlyList<HotkeyRowModel> _rows = [];
    private HotkeyRowModel? _capturing;

    /// <param name="actions">The actions and scripts there are now; asked again at each refresh.</param>
    /// <param name="editAsText">Opens hotkeys.cfg in the config editor.</param>
    public HotkeyEditorPresenter(
        IHotkeyEditorView view,
        IHotkeyFileStore store,
        IShortcutChecker checker,
        IHotkeyPause pause,
        Func<IReadOnlyList<HotkeyActionModel>> actions,
        Action editAsText,
        IHotkeyEditorSettingsStore? settings = null)
    {
        _view = view;
        _store = store;
        _checker = checker;
        _pause = pause;
        _actions = actions;
        _editAsText = editAsText;
        _settings = settings;
    }

    public void Start()
    {
        // Windows' mode until the user chose with the button
        if (_settings?.Load()?.IsDark is bool isDark)
        {
            _view.ShowTheme(isDark);
        }

        _view.ThemeToggled += View_ThemeToggled;
        _view.AssignRequested += View_AssignRequested;
        _view.RemoveRequested += View_RemoveRequested;
        _view.ShortcutPressed += View_ShortcutPressed;
        _view.CaptureCancelled += View_CaptureCancelled;
        _view.EditAsTextRequested += View_EditAsTextRequested;
        _view.RefreshNeeded += View_RefreshNeeded;

        Refresh(force: true);
        _view.ShowStatus("Choose an action, then Assign and press its shortcut; or Remove to turn its hotkey off.");
    }

    /// <summary>The rows of hotkeys.cfg's text: each line that's on, and a row with none for other actions.</summary>
    public static IReadOnlyList<HotkeyRowModel> RowsOf(
        string text,
        IReadOnlyList<HotkeyActionModel> actions,
        IShortcutChecker checker)
    {
        IReadOnlyList<HotkeyLineModel> lines = HotkeysText.LinesOf(text, actions.Select(action => action.Name));
        List<HotkeyRowModel> rows = [];

        IEnumerable<HotkeyActionModel> ordered = actions
            .OrderBy(action => action.Category)
            .ThenBy(action => action.Name, StringComparer.OrdinalIgnoreCase);

        foreach (HotkeyActionModel action in ordered)
        {
            List<HotkeyLineModel> on =
            [
                .. lines.Where(line =>
                    !line.IsCommented && line.Name.Equals(action.Name, StringComparison.OrdinalIgnoreCase)),
            ];

            if (on.Count == 0)
            {
                rows.Add(new HotkeyRowModel(
                    action.Name,
                    null,
                    null,
                    action.Description,
                    action.DefaultShortcut,
                    Category: action.Category));
            }

            rows.AddRange(on.Select(line => new HotkeyRowModel(
                action.Name,
                line.Argument,
                line.Shortcut,
                action.Description,
                action.DefaultShortcut,
                checker.ProblemOf(line.Shortcut),
                action.Category)));
        }

        return rows;
    }

    // Reads the file again and shows it, when it changed or when asked to
    private bool Refresh(bool force = false, HotkeyRowModel? selected = null)
    {
        string? text = _store.Read();

        if (text is null)
        {
            _view.ShowStatus("hotkeys.cfg can't be read.", isProblem: true);

            return false;
        }

        if (force || text != _text || selected is not null)
        {
            _text = text;
            _rows = RowsOf(text, _actions(), _checker);
            _view.ShowRows(_rows, selected);
        }

        return true;
    }

    private void Save(string text, HotkeyRowModel selectedAction, string done)
    {
        if (_store.Write(text) is string problem)
        {
            _view.ShowStatus($"hotkeys.cfg can't be saved: {problem}", isProblem: true);

            return;
        }

        Refresh(selected: SameRow(selectedAction));
        _view.ShowStatus(done);
    }

    // The row of the same action and value, in the rows read again
    private HotkeyRowModel SameRow(HotkeyRowModel row)
    {
        IReadOnlyList<HotkeyRowModel> rows = RowsOf(_store.Read() ?? _text, _actions(), _checker);

        return rows.FirstOrDefault(candidate => candidate.ActionName == row.ActionName
                && candidate.Argument == row.Argument)
            ?? rows.FirstOrDefault(candidate => candidate.ActionName == row.ActionName)
            ?? row;
    }

    private void StopCapturing()
    {
        if (_capturing is null)
        {
            return;
        }

        _capturing = null;
        _view.ShowCapturing(null);
        _pause.Resume();
    }

    private static string TitleOf(HotkeyRowModel row) =>
        row.Argument is null ? row.ActionName : $"{row.ActionName} ({row.Argument})";

    private void View_AssignRequested(object? sender, HotkeyRowModel row)
    {
        if (_capturing is not null || !Refresh())
        {
            return;
        }

        _capturing = row;
        _pause.Pause();
        _view.ShowCapturing(row);
        _view.ShowStatus($"Press the shortcut for {TitleOf(row)}, or Esc to cancel.");
    }

    private void View_ShortcutPressed(object? sender, string shortcut)
    {
        if (_capturing is not { } row)
        {
            return;
        }

        if (_checker.ProblemOf(shortcut) is string problem)
        {
            // Still waiting: another try
            _view.ShowStatus($"{problem} Press another, or Esc to cancel.", isProblem: true);

            return;
        }

        StopCapturing();

        if (!Refresh())
        {
            return;
        }

        string keys = _checker.KeysOf(shortcut)!;
        HotkeyRowModel? other = _rows.FirstOrDefault(candidate =>
            candidate.Shortcut is not null
            && _checker.KeysOf(candidate.Shortcut) == keys
            && (candidate.ActionName != row.ActionName || candidate.Argument != row.Argument));
        string text = _text;

        if (other is not null)
        {
            if (!_view.AskReplace(shortcut, TitleOf(other)))
            {
                _view.ShowStatus($"{shortcut} stays with {TitleOf(other)}.");

                return;
            }

            text = HotkeysText.Unassign(text, other.ActionName, other.Argument);
        }

        text = HotkeysText.Assign(text, row.ActionName, row.Argument, shortcut);
        string taken = other is null ? string.Empty : $" {TitleOf(other)} has none now.";
        Save(text, row, $"{TitleOf(row)} is now {shortcut}.{taken}");
    }

    private void View_CaptureCancelled(object? sender, EventArgs e)
    {
        if (_capturing is null)
        {
            return;
        }

        StopCapturing();
        _view.ShowStatus("Nothing changed.");
    }

    private void View_RemoveRequested(object? sender, HotkeyRowModel row)
    {
        if (_capturing is not null || !Refresh() || row.Shortcut is null)
        {
            return;
        }

        string text = HotkeysText.Unassign(_text, row.ActionName, row.Argument);
        Save(text, row, $"{TitleOf(row)} has no shortcut now: its line in hotkeys.cfg starts with #.");
    }

    private void View_EditAsTextRequested(object? sender, EventArgs e) => _editAsText();

    // Kept for the next time the window opens
    private void View_ThemeToggled(object? sender, EventArgs e)
    {
        bool isDark = !_view.IsDark;

        _view.ShowTheme(isDark);
        _settings?.Save(new HotkeyEditorSettingsModel(isDark));
    }

    private void View_RefreshNeeded(object? sender, EventArgs e)
    {
        if (_capturing is null)
        {
            Refresh();
        }
    }
}
