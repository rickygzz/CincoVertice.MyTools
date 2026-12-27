namespace CincoVertice.MyTools.Ui.Help.Services;

/// <summary>
///     The user guide's page about each window, which F1 opens there, as links: "page.md", or "page.md#heading".
///     A test checks each against the guide, so renaming a page or heading there fails until this follows.
/// </summary>
public static class HelpTopics
{
    public const string Calculator = "03-calculator.md";
    public const string Snipping = "04-snipping.md";
    public const string DiagramEditor = "05-diagram-editor.md";
    public const string ConfigEditor = "07-config-editor.md";
    public const string Scripts = "08-scripts.md";
    public const string CodeReview = "09-code-review.md";
    public const string WindowZones = "13-window-zones.md";
    public const string CompareFiles = "15-compare-files.md";
    public const string JsonEditor = "18-json-editor.md";
    public const string Hotstrings = "19-hotstrings.md";
    public const string RegexTester = "20-regex-tester.md";
    public const string Keyboard = "21-keyboard.md";
    public const string VideoEditor = "22-video-editor.md";
    public const string Notes = "23-notes.md";
    public const string NotesMarkdown = Notes + "#markdown";
    public const string NotesCodeBlocks = Notes + "#code-blocks";
    public const string FileExplorer = "24-file-explorer.md";
    public const string FolderSizes = FileExplorer + "#what-takes-up-the-space";
    public const string HotkeyEditor = "02-hotkeys.md#the-hotkeys-window";
    public const string ColorPicker = Snipping + "#picking-a-color-from-the-screen";
    public const string SettingsBackup = "10-files-and-updates.md#back-up-or-restore-settings";

    /// <summary>Every topic, files' ones included, for the test.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Calculator, Snipping, DiagramEditor, ConfigEditor, Scripts, CodeReview, WindowZones, ColorPicker, CompareFiles,
        JsonEditor, SettingsBackup, RegexTester, Keyboard, VideoEditor, Notes, NotesMarkdown, NotesCodeBlocks,
        FileExplorer, FolderSizes, HotkeyEditor,
        ForFile("hotkeys.cfg"), ForFile("activity.cfg"), ForFile("recording.cfg"), ForFile("startup.cfg"),
        ForFile("hotstrings.cfg"),
    ];

    /// <returns>
    ///     The page about a file the config editor has open: hotkeys.cfg's is the hotkeys page, a script's the scripts
    ///     page; the config editor's page for any other, or none.
    /// </returns>
    public static string ForFile(string? path)
    {
        string name = Path.GetFileName(path ?? string.Empty).ToLowerInvariant();

        return name switch
        {
            "hotkeys.cfg" => "02-hotkeys.md",
            "activity.cfg" => "06-mouse-mover.md",
            "zones.cfg" => WindowZones,
            "recording.cfg" => Snipping + "#recordingcfg",
            "startup.cfg" => "01-getting-started.md#startup-actions",
            "hotstrings.cfg" => Hotstrings,
            _ when name.EndsWith(".mts", StringComparison.Ordinal) => Scripts,
            _ => ConfigEditor,
        };
    }
}
