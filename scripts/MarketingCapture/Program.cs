using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CincoVertice.Common.Application.Calculator;
using CincoVertice.Common.Application.Scripting;
using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.ColorPicker.Presenters;
using CincoVertice.MyTools.Ui.ColorPicker.Services;
using CincoVertice.MyTools.Ui.ConfigEditor.Models;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Diff.Models;
using CincoVertice.MyTools.Ui.Diff.Presenters;
using CincoVertice.MyTools.Ui.Diff.Services;
using CincoVertice.Common.Utils.Config;
using CincoVertice.MyTools.Ui.Calculator.Presenters;
using CincoVertice.MyTools.Ui.Calculator.Services;
using CincoVertice.MyTools.Ui.Help.Interfaces;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Presenters;
using CincoVertice.MyTools.Ui.Keyboard.Interfaces;
using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Presenters;
using CincoVertice.MyTools.Ui.RegexTester.Interfaces;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Presenters;
using CincoVertice.MyTools.Ui.Win.Help;
using CincoVertice.MyTools.Ui.Win.Help.Services;
using CincoVertice.MyTools.Ui.Win.Keyboard;
using CincoVertice.MyTools.Ui.Win.RegexTester;
using CincoVertice.MyTools.Ui.HotkeyEditor.Models;
using CincoVertice.MyTools.Ui.JsonEditor.Interfaces;
using CincoVertice.MyTools.Ui.JsonEditor.Models;
using CincoVertice.MyTools.Ui.JsonEditor.Presenters;
using CincoVertice.MyTools.Ui.Win.HotkeyEditor;
using CincoVertice.MyTools.Ui.Win.JsonEditor;
using CincoVertice.MyTools.Ui.Snipping.Models;
using CincoVertice.MyTools.Ui.Zones.Models;
using CincoVertice.MyTools.Ui.Win.Calculator;
using CincoVertice.MyTools.Ui.Win.ColorPicker;
using CincoVertice.MyTools.Ui.Win.ConfigEditor;
using CincoVertice.MyTools.Ui.Win.Diagramming;
using CincoVertice.MyTools.Ui.Win.Diff;
using CincoVertice.MyTools.Ui.Win.Snipping;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Zones;

// This is a screenshot fixture, not another tray application. It shows real product forms with sample data.
// It does not register hotkeys, run scripts, read the clipboard, capture the desktop, or change user settings.
internal static class Program
{
    private static string _root = string.Empty;
    private static string _images = string.Empty;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(nint window, nint destination, uint flags);

    [STAThread]
    private static void Main(string[] args)
    {
        _root = Path.GetFullPath(args.Single());
        _images = Path.Combine(_root, "docs", "user-guide", "images");
        Directory.CreateDirectory(_images);
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Snipping();
        Diagram();
        Diff();
        Calculator();
        Colors();
        Zones();
        Scripts();
        Mermaid();
        Hotkeys();
        Json();
        Json(isDark: true);
        CalculatorSuggestions();
        CalculatorSections();
        Keyboard();
        Regex();
        Help();
        HotkeysFile();
        Hotstrings();
    }

    private static void Capture(Form form, string name, Size? size = null)
    {
        using (form)
        {
            using var icons = new AppIconService();
            form.Icon = icons.Current;
            if (size is { } chosen) form.Size = chosen;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(80, 80);
            form.Show();
            for (int i = 0; i < 12; i++)
            {
                Application.DoEvents();
                Thread.Sleep(25);
            }
            form.Refresh();
            using var bitmap = new Bitmap(form.Width, form.Height, PixelFormat.Format32bppArgb);
            bool printed;
            using (var graphics = Graphics.FromImage(bitmap))
            {
                nint hdc = graphics.GetHdc();
                try { printed = PrintWindow(form.Handle, hdc, 2); }
                finally { graphics.ReleaseHdc(hdc); }
            }
            if (!printed) form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
            string path = Path.Combine(_images, name + ".png");
            bitmap.Save(path, ImageFormat.Png);
            Console.WriteLine($"{name}.png: {bitmap.Width} x {bitmap.Height}");
            form.Hide();
        }
    }

    private static void Snipping()
    {
        var sample = new Bitmap(900, 490);
        using (var graphics = Graphics.FromImage(sample))
        {
            graphics.Clear(Color.FromArgb(245, 247, 250));
            using var title = new Font("Segoe UI", 23, FontStyle.Bold);
            using var body = new Font("Segoe UI", 14);
            graphics.FillRectangle(Brushes.White, 34, 28, 832, 420);
            graphics.DrawString("Weekend trip checklist", title, Brushes.MidnightBlue, 65, 54);
            graphics.DrawString("A sample note for the screenshot tutorial", body, Brushes.SlateGray, 67, 103);
            graphics.DrawString("1. Book the train tickets", body, Brushes.Black, 70, 174);
            graphics.DrawString("2. Share the meeting point", body, Brushes.Black, 70, 224);
            graphics.DrawString("3. Pack a rain jacket", body, Brushes.Black, 70, 274);
            graphics.DrawString("Booking code:", body, Brushes.Black, 70, 365);
            graphics.DrawString("DEMO-1234", body, Brushes.Black, 265, 365);
        }
        var form = new SnipEditorForm(sample);
        form.ShowTool(SnipTool.Arrow);
        form.ShowColor(Color.FromArgb(0, 110, 200));
        form.ShowSizes([2, 4, 6, 8], 4);
        form.ShowTransparencies([0, 25, 50, 75], 0);
        form.ShowArrowHeads(SnipArrowHeads.End);
        form.ShowAnnotations([
            new RectangleAnnotationModel(new Rectangle(58, 210, 374, 48), Color.FromArgb(0, 110, 200), 3),
            new ArrowAnnotationModel(new Point(653, 211), new Point(443, 233), Color.FromArgb(0, 110, 200), 4),
            new TextAnnotationModel(new Point(527, 158), "Meet here first", Color.FromArgb(0, 110, 200), 23),
            new BlurAnnotationModel(new Rectangle(255, 359, 190, 43)),
            new StepAnnotationModel(new Point(501, 384), 1, Color.FromArgb(0, 110, 200), 35),
        ]);
        form.ShowUndoRedo(true, false);
        Capture(form, "snip-editor");
    }

    private static void Diagram()
    {
        DiagramStyleModel blue = new(Color.FromArgb(224, 239, 255), Color.FromArgb(39, 102, 171), 2,
            false, Color.FromArgb(25, 53, 85), 20);
        DiagramStyleModel green = blue with { Fill = Color.FromArgb(226, 245, 232), Line = Color.SeaGreen };
        DiagramModel diagram = new([
            new(1, DiagramShapeKind.RoundedRectangle, new Rectangle(60, 125, 190, 90), "Pick a destination", blue),
            new(2, DiagramShapeKind.RoundedRectangle, new Rectangle(330, 125, 190, 90), "Plan the journey", blue),
            new(3, DiagramShapeKind.RoundedRectangle, new Rectangle(600, 125, 190, 90), "Book the tickets", green),
            new(4, DiagramShapeKind.RoundedRectangle, new Rectangle(330, 325, 190, 90), "Share the plan", green),
            new(5, DiagramShapeKind.Text, new Rectangle(60, 30, 650, 60), "A weekend away, planned together",
                blue with { Fill = Color.Empty, FontSize = 27, TextAlignment = DiagramTextAlignment.Left }),
        ], [
            new(6, 1, 2, DiagramRouting.Straight, DiagramArrowHeads.End, "", blue),
            new(7, 2, 3, DiagramRouting.Straight, DiagramArrowHeads.End, "", blue),
            new(8, 3, 4, DiagramRouting.Elbow, DiagramArrowHeads.End, "Ready to go", blue with { FontSize = 16 }),
        ]);
        File.WriteAllText(Path.Combine(_root, "docs", "tutorials", "samples", "weekend-plan.svg"), DiagramSvg.Write(diagram));
        var form = new DiagramEditorForm();
        form.ShowSizes([1, 2, 3, 4, 6], [12, 14, 16, 18, 20, 24, 28], [0, 1, 2, 3]);
        form.ShowStyle(blue, DiagramRouting.Straight, DiagramArrowHeads.End);
        form.ShowTool(DiagramTool.Select);
        form.ShowDocument("weekend-plan.svg", false);
        form.ShowPropertiesPanel(false);
        form.ShowImagesPanel(false);
        form.ShowLayersPanel(false);
        form.ShowZoom(100);
        form.ShowScene(new(diagram, new HashSet<int>(), new HashSet<int>(), new(1, Point.Empty), null, [], null, null, null));
        Capture(form, "diagram-editor", new Size(1060, 650));
    }

    private static void Diff()
    {
        string folder = Path.Combine(_root, "docs", "tutorials", "samples");
        string[] left = TextDiffer.SplitLines(File.ReadAllText(Path.Combine(folder, "weekend-before.txt")), true);
        string[] right = TextDiffer.SplitLines(File.ReadAllText(Path.Combine(folder, "weekend-after.txt")), true);
        var form = new DiffForm();
        form.ShowText(DiffSide.Left, left);
        form.ShowText(DiffSide.Right, right);
        form.ShowSides("weekend-before.txt", "weekend-after.txt");
        form.ShowTitle("weekend-before.txt vs weekend-after.txt - Compare files");
        DiffResultModel result = TextDiffer.Compare(left, right, new());
        form.ShowDiff(result, false);
        form.ShowCanNavigate(result.HasChanges);
        form.ShowChange(result.Hunks.FirstOrDefault());
        form.ShowStatus(DiffPresenter.Summary(result,
            new(left, "weekend-before.txt", null, DiffTextFormatModel.Default),
            new(right, "weekend-after.txt", null, DiffTextFormatModel.Default), new()),
            $"Change 1 of {result.Hunks.Count}");
        Capture(form, "compare-files", new Size(1100, 560));
    }

    private static void Calculator()
    {
        var calculator = new ExpressionCalculator();
        string[] expressions = ["(45 + 18.50) * 1.15", "10 km to mi", "100 F to C", "2 GB to MiB"];
        var history = expressions.Select(expression => new CalculatorHistoryEntryModel(expression,
            calculator.EvaluateToText(expression, groupThousands: true))).ToArray();
        var form = new CalculatorForm();
        form.SetExpression(expressions[^1], expressions[^1].Length);
        form.ShowHistory(history, "");
        Capture(form, "calculator");
    }

    private static void Colors()
    {
        var form = new ColorForm();
        Color color = Color.FromArgb(39, 102, 171);
        form.ShowPalette(CincoVertice.MyTools.Ui.ColorPicker.Services.ColorPalette.Of(color));
        form.ShowChosen(ColorPresenter.ValuesOf(color));
        Capture(form, "color-picker");
    }

    private static void Zones()
    {
        var form = new ZoneEditorForm();
        form.ShowTargets(["Default layout"], 0, new Size(1920, 1080));
        form.ShowOwnLayout(false, false);
        form.ShowGaps([0, 4, 8, 12, 16], 8);
        form.ShowZones([new(0, 0, 60, 100), new(60, 0, 40, 50), new(60, 50, 40, 50)], null, 8);
        Capture(form, "window-zones", new Size(980, 640));
    }

    private static void Scripts()
    {
        string script = File.ReadAllText(Path.Combine(_root, "docs", "tutorials", "samples", "SearchTheWeb.mts"));
        if (ScriptEngine.FindSyntaxError(script) is { } error)
        {
            throw new InvalidOperationException($"The sample script has an error: {error.Description}");
        }
        var form = new ConfigEditorForm();

        // Light, whatever Windows' mode is, as the other screenshots
        form.ShowTheme(false);
        var file = new EditableFileModel("SearchTheWeb.mts", "SearchTheWeb.mts", EditableFileKind.Script);
        form.ShowFiles([new("hotkeys.cfg", "hotkeys.cfg", EditableFileKind.Hotkeys), file], file);
        form.ShowCode(script.ReplaceLineEndings("\n"));
        form.ShowHighlights(new ScriptHighlighter().Find(script.ReplaceLineEndings("\n")));
        form.ShowTitle("SearchTheWeb.mts - Config editor");
        form.ShowCanSave(true);
        form.ShowProblems([]);
        Capture(form, "scripts", new Size(1020, 570));
    }

    // A Mermaid flowchart in the diagram editor, laid out by itself, in the editor's usual style
    private static void Mermaid()
    {
        DiagramStyleModel style = new(Color.FromArgb(224, 239, 255), Color.FromArgb(39, 102, 171), 2,
            false, Color.FromArgb(25, 53, 85), 16);
        const string text = """
            flowchart TD
                A([Friday evening]) --> B{Rain forecast?}
                B -->|Yes| C[Museum and cafe]
                B -->|No| D[Hike to the lake]
                C --> E[(Trip photos)]
                D --> E
            """;
        Size size = DiagramMermaid.SizeFor(text, style);
        var shape = new DiagramShapeModel(1, DiagramShapeKind.Mermaid,
            new Rectangle(new Point(60, 40), new Size(size.Width + 120, size.Height + 40)), text, style);
        var diagram = new DiagramModel([shape], []);
        var form = new DiagramEditorForm();
        form.ShowSizes([1, 2, 3, 4, 6], [12, 14, 16, 18, 20, 24, 28], [0, 1, 2, 3]);
        form.ShowStyle(style, DiagramRouting.Straight, DiagramArrowHeads.End);
        form.ShowTool(DiagramTool.Mermaid);
        form.ShowDocument("weekend-choices.svg", false);
        form.ShowPropertiesPanel(false);
        form.ShowImagesPanel(false);
        form.ShowLayersPanel(false);
        form.ShowZoom(100);
        form.ShowScene(new(diagram, new HashSet<int>(), new HashSet<int>(), new(1, Point.Empty), null, [], null, null, null));
        Capture(form, "diagram-mermaid", new Size(900, 640));
    }

    // Actions with the shortcuts a first run gives them, and the two example scripts: one given the shortcut its
    // comment suggests, one with none yet
    private static void Hotkeys()
    {
        (string Name, string? Shortcut, HotkeyCategory Category)[] actions =
        [
            ("CompareFiles", null, HotkeyCategory.Actions),
            ("DiagramEditor", "Ctrl+Alt+D", HotkeyCategory.Actions),
            ("OpenJsonEditor", "Ctrl+Alt+J", HotkeyCategory.Actions),
            ("PickColor", "Ctrl+Alt+P", HotkeyCategory.Actions),
            ("RecordScreen", "Ctrl+Alt+R", HotkeyCategory.Actions),
            ("ShowCalculator", "Ctrl+Alt+C", HotkeyCategory.Actions),
            ("SnipAndEdit", "Ctrl+Alt+S", HotkeyCategory.Actions),
            ("SnipText", "Ctrl+Alt+T", HotkeyCategory.Actions),
            ("TransformText", "Ctrl+Alt+X", HotkeyCategory.Actions),
            ("BackUpSettings", null, HotkeyCategory.Configuration),
            ("EditHotkeys", null, HotkeyCategory.Configuration),
            ("ShowHelp", null, HotkeyCategory.Configuration),
            ("ShowKeyboard", null, HotkeyCategory.Configuration),
            ("GoogleSearch", null, HotkeyCategory.Scripts),
            ("PasteAsText", "Ctrl+Alt+V", HotkeyCategory.Scripts),
        ];
        List<HotkeyRowModel> rows =
        [
            .. actions.Select(action => new HotkeyRowModel(
                action.Name,
                null,
                action.Shortcut,
                ActionHelp.DescriptionOf(action.Name) ?? $"Runs the script config\\scripts\\{action.Name}.mts",
                action.Category == HotkeyCategory.Scripts ? null : action.Shortcut,
                Category: action.Category)),
        ];
        var form = new HotkeyEditorForm();
        form.ShowTheme(false);
        form.ShowRows(rows, rows.First(row => row.ActionName == "SnipAndEdit"));
        form.ShowStatus("Choose an action, then Assign and press its shortcut; or Remove to turn its hotkey off.");
        Capture(form, "hotkeys-window", new Size(1000, 600));
    }

    // A weekend plan in the JSON editor, with its tree; settings in memory, never config\jsoneditor.json
    private static void Json(bool isDark = false)
    {
        const string json = """
            {
              "trip": "Weekend by the lake",
              "dates": { "from": "2026-06-12", "to": "2026-06-14" },
              "travelers": 3,
              "budget": 450.0,
              "packing": ["rain jacket", "hiking boots", "camera"],
              "stops": [
                { "name": "Train station", "time": "08:15" },
                { "name": "Lake trail", "time": "11:00", "km": 9.5 },
                { "name": "Cafe by the pier", "time": "15:30" }
              ],
              "booked": true
            }
            """;
        var form = new JsonEditorForm();
        form.ShowTheme(false);
        var presenter = new JsonEditorPresenter(
            form, new DiskDiffFileReader(), new DiskDiffFileWriter(), new SampleJsonSettings(isDark));
        presenter.Start(null);
        form.ReplaceText(json.ReplaceLineEndings("\n"));
        for (int i = 0; i < 10; i++)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
        Capture(form, isDark ? "json-editor-dark" : "json-editor", new Size(1060, 600));
    }

    // The places the calculator offers while a time is converted, over the history, as a list drops down
    private static void CalculatorSuggestions()
    {
        var calculator = new ExpressionCalculator();
        string[] expressions = ["120 / 3", "15% of 200", "2 h + 30 min to min", "10 km to mi", "100 F to C", "3 * 45"];
        var history = expressions.Select(expression => new CalculatorHistoryEntryModel(expression,
            calculator.EvaluateToText(expression, groupThousands: true))).ToArray();
        const string typed = "10:30 Mexico City to ";
        var form = new CalculatorForm();
        form.ShowHistory(history, "");
        DateTime winter = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        CalculatorSuggestionsModel? suggestions = CalculatorSuggester.Suggest(typed + "l", typed.Length + 1, winter);
        form.SetExpression(typed + "l", typed.Length + 1);
        form.ShowSuggestions([.. (suggestions?.Items ?? []).Take(8).Select(item => item.Text)]);
        Capture(form, "calculator-suggestions");
    }

    // A picture for each section of the calculator's page: what it describes, typed and calculated by the calculator
    // itself, so names and ans work as in the app. Nothing that depends on today's date or the computer's time zone
    private static void CalculatorSections()
    {
        CalculatorLines("calculator-values",
            ["1,000 + $45.10", "0xFF + 0b101", "x = 5", "x * 2", "ans + 1", "trip = 3 * 45", "trip / 3"]);
        CalculatorLines("calculator-dates",
            ["2026-06-12 + 30 d", "2026-12-25 - 2026-06-12", "2026-01-31 + 1 month", "2 wk + 3 d",
                "workdays(2026-06-01, 2026-06-30)"]);
        CalculatorLines("calculator-times",
            ["17:30 - 9:15", "1:30 + 2:45", "22:00 + 3 h", "2 h + 30 min to min", "(17:30 - 9:15) to min"]);
        CalculatorLines("calculator-percentages",
            ["200 + 16%", "200 - 15%", "15% of 200", "200 * 16%", "30 is what % of 120"]);
        CalculatorLines("calculator-numbers",
            ["0.1 + 0.2", "1/3", "1234567.891 * 1000", "2^64", "1e3 + 2.5E-2"]);
        CalculatorLines("calculator-examples",
            ["sqrt(2)", "round(3.14159, 2)", "max(1, 5, 3)", "5 km/h to mph", "1 MB to KiB", "len(\"hello\")"]);
        CalculatorLines("calculator-error", ["2 + 2", "10 km to mb"], showHistory: false);
        CalculatorTyping("calculator-functions", "s");
        CalculatorTyping("calculator-units", "10 k");
    }

    // Each line typed and calculated in turn, then the history shown; or the last result, or error, alone
    private static void CalculatorLines(string name, string[] lines, bool showHistory = true)
    {
        var form = new CalculatorForm();
        DateTime winter = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var presenter = new CalculatorPresenter(form, new ExpressionCalculator(), () => winter);

        foreach (string line in lines)
        {
            form.SetExpression(line, line.Length);
            presenter.Evaluate();
        }

        if (showHistory)
        {
            presenter.ToggleHistory();
        }

        form.HideSuggestions();
        Capture(form, name);
    }

    // What the list offers while a line is typed, over a short history
    private static void CalculatorTyping(string name, string typed)
    {
        var calculator = new ExpressionCalculator();
        string[] expressions = ["3 * 45", "10 km to mi", "100 F to C", "2 GB to MiB", "120 / 3", "15% of 200"];
        var form = new CalculatorForm();
        form.ShowHistory(
            [.. expressions.Select(expression => new CalculatorHistoryEntryModel(expression,
                calculator.EvaluateToText(expression, groupThousands: true)))],
            "");
        DateTime winter = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        form.SetExpression(typed, typed.Length);
        form.ShowSuggestions([.. (CalculatorSuggester.Suggest(typed, typed.Length, winter)?.Items ?? [])
            .Take(8).Select(item => item.Text)]);
        Capture(form, name);
    }

    // The default hotkeys on a US keyboard, the same on any computer: its keys are written here, not read
    private static void Keyboard()
    {
        (string Action, string Shortcut, int Key)[] defaults =
        [
            ("ShowCalculator", "Ctrl+Alt+C", 'C'), ("SnipAndEdit", "Ctrl+Alt+S", 'S'), ("SnipText", "Ctrl+Alt+T", 'T'),
            ("RecordScreen", "Ctrl+Alt+R", 'R'), ("PickColor", "Ctrl+Alt+P", 'P'), ("DiagramEditor", "Ctrl+Alt+D", 'D'),
            ("ToggleActivity", "Ctrl+Alt+M", 'M'), ("ToggleKeepAwake", "Ctrl+Alt+K", 'K'),
            ("TransformText", "Ctrl+Alt+X", 'X'), ("OpenJsonEditor", "Ctrl+Alt+J", 'J'),
        ];
        var form = new KeyboardForm();
        var presenter = new KeyboardPresenter(
            form,
            new UsLayout(),
            new SampleHotkeys([.. defaults.Select(d =>
                new KeyboardHotkeyModel(d.Action, d.Shortcut, KeyboardModifiers.Ctrl | KeyboardModifiers.Alt, d.Key))]));
        presenter.Start();
        Capture(form, "keyboard", new Size(1100, 470));
    }

    // Times in a sample plan, each with its hour and minutes as groups
    private static void Regex()
    {
        var form = new RegexTesterForm();
        new RegexTesterPresenter(form, new SampleRegexSettings(new RegexInputModel(
            @"(\d{1,2}):(\d{2})",
            "Meet at the station: 09:00\nTrain departure: 09:45\nLunch by the park: 13:30\nBack home: 19:15",
            "$1h$2"))).Start();
        Capture(form, "regex-tester", new Size(1000, 620));
    }

    // The guide in the help window, at the page of the diagram editor, with its picture; never config\help.json
    private static void Help()
    {
        var form = new HelpForm();
        var presenter = new HelpPresenter(
            form,
            new HelpPageStore(Path.Combine(_root, "docs", "user-guide")),
            new SampleHelpSettings());

        // Light, as its settings say, the way the app opens it
        presenter.RestoreWindow();
        presenter.Start("15-compare-files.md");
        for (int i = 0; i < 10; i++)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
        Capture(form, "help-window", new Size(1080, 700));
    }

    // hotkeys.cfg in the config editor: its colors, a problem marked, and the names offered while one is typed
    private static void HotkeysFile()
    {
        string text = """
            # My Tools hotkeys: Action = Shortcut. Save to apply.
            ShowCalculator = Ctrl+Alt+C
            SnipAndEdit = Ctrl+Alt+S
            DiagramEditor = Ctrl+Alt+D
            PasteAsText = Ctrl+Alt+V
            OpenJsonEditor = Ctrl+Alt+
            Show
            """.ReplaceLineEndings("\n");
        var form = new ConfigEditorForm();
        form.ShowTheme(false);
        var file = new EditableFileModel("hotkeys.cfg", "hotkeys.cfg", EditableFileKind.Hotkeys);
        form.ShowFiles([file, new("activity.cfg", "activity.cfg", EditableFileKind.ActivitySettings),
            new("hotstrings.cfg", "hotstrings.cfg", EditableFileKind.Hotstrings),
            new("PasteAsText.mts", "PasteAsText.mts", EditableFileKind.Script)], file);
        form.ShowCode(text);
        form.ShowHighlights(new ConfigHighlighter().Find(text));
        form.ShowTitle("hotkeys.cfg - Config editor");
        form.ShowCanSave(true);
        form.ShowCanOpenHotkeysWindow(true);
        form.ShowProblems([new EditableFileProblemModel(6, "The shortcut has no key after Ctrl+Alt+.", 26)]);
        form.Show();
        form.ReplaceText(text.Length, 0, string.Empty);
        form.ShowSuggestions(
        [
            .. new[] { "ShowCalculator", "ShowHelp", "ShowKeyboard", "ShowMouseSpotlight", "ShowAppSpotlight" }
                .Select(name => new CodeSuggestionModel(name, ActionHelp.DescriptionOf(name) ?? string.Empty)),
        ], selectFirst: true);
        Capture(form, "config-editor", new Size(1020, 520));
    }

    // A few hotstrings, as a user would write them in hotstrings.cfg
    private static void Hotstrings()
    {
        string text = """
            # Type a name and Space, Enter or Tab: it becomes its text.
            btw = by the way
            omw = On my way, see you at the station!
            addr = 12 Sample Street, Lakeside
            trip = ["Weekend trip checklist:", "- train tickets", "- rain jacket", "- camera"]
            """.ReplaceLineEndings("\n");
        var form = new ConfigEditorForm();
        form.ShowTheme(false);
        var file = new EditableFileModel("hotstrings.cfg", "hotstrings.cfg", EditableFileKind.Hotstrings);
        form.ShowFiles([new("hotkeys.cfg", "hotkeys.cfg", EditableFileKind.Hotkeys), file], file);
        form.ShowCode(text);
        form.ShowHighlights(new ConfigHighlighter().Find(text));
        form.ShowTitle("hotstrings.cfg - Config editor");
        form.ShowCanSave(true);
        form.ShowProblems([]);
        Capture(form, "hotstrings", new Size(1020, 400));
    }

    private sealed class UsLayout : IKeyboardLayoutReader
    {
        // Scan code: virtual key, then what the key types alone and with Shift
        private static readonly Dictionary<int, (int Key, string Alone, string Shift)> _keys = Build();

        public KeyboardLayoutModel Read(IReadOnlyList<KeyboardKeyModel> keys) => new(
            "US",
            keys.Where(key => _keys.ContainsKey(key.ScanCode)).ToDictionary(
                key => key.ScanCode,
                key => new KeyboardLayoutKeyModel(
                    _keys[key.ScanCode].Key,
                    new KeyboardTypedModel(_keys[key.ScanCode].Alone),
                    new KeyboardTypedModel(_keys[key.ScanCode].Shift))));

        private static Dictionary<int, (int, string, string)> Build()
        {
            Dictionary<int, (int, string, string)> keys = [];

            void Row(int firstScanCode, string alone, string shift, int[] virtualKeys)
            {
                for (int i = 0; i < alone.Length; i++)
                {
                    keys[firstScanCode + i] = (virtualKeys[i], alone[i].ToString(), shift[i].ToString());
                }
            }

            int[] Letters(string row) => [.. row.Select(c => char.IsLetter(c) ? char.ToUpperInvariant(c) : 0)];

            Row(0x02, "1234567890-=", "!@#$%^&*()_+", [.. "1234567890".Select(c => (int)c), 0xBD, 0xBB]);
            Row(0x10, "qwertyuiop[]", "QWERTYUIOP{}", [.. Letters("qwertyuiop"), 0xDB, 0xDD]);
            Row(0x1E, "asdfghjkl;'", "ASDFGHJKL:\"", [.. Letters("asdfghjkl"), 0xBA, 0xDE]);
            Row(0x2C, "zxcvbnm,./", "ZXCVBNM<>?", [.. Letters("zxcvbnm"), 0xBC, 0xBE, 0xBF]);
            keys[0x29] = (0xC0, "`", "~");
            keys[0x2B] = (0xDC, "\\", "|");

            return keys;
        }
    }

    private sealed class SampleHotkeys(IReadOnlyList<KeyboardHotkeyModel> hotkeys) : IKeyboardHotkeySource
    {
        public IReadOnlyList<KeyboardHotkeyModel> GetHotkeys() => hotkeys;
    }

    private sealed class SampleRegexSettings(RegexInputModel input) : IRegexTesterSettingsStore
    {
        public RegexInputModel? Load() => input;

        public void Save(RegexInputModel input)
        {
        }
    }

    private sealed class SampleHelpSettings : IHelpSettingsStore
    {
        public HelpSettingsModel? Load() => new(null, null, false, IsDark: false);

        public void Save(HelpSettingsModel settings)
        {
        }
    }

    private sealed class SampleJsonSettings(bool isDark) : IJsonEditorSettingsStore
    {
        public JsonEditorSettingsModel? Load() => new(IsDark: isDark, IsTreeShown: true);

        public void Save(JsonEditorSettingsModel settings)
        {
        }
    }
}
