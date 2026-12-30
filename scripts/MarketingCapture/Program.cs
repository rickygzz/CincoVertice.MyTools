using System.Drawing.Imaging;
using CincoVertice.Common.Application.Calculator;
using CincoVertice.Common.Application.CodeStandard.Models;
using CincoVertice.Common.Application.CodeStandard.Services;
using CincoVertice.Common.Application.Scripting;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Calculator.Interfaces;
using CincoVertice.MyTools.Ui.Calculator.Models;
using CincoVertice.MyTools.Ui.ColorPicker.Models;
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
using CincoVertice.MyTools.Ui.SettingsBackup.Models;
using CincoVertice.MyTools.Ui.Win.CodeReview;
using CincoVertice.MyTools.Ui.Win.SettingsBackup;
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
using CincoVertice.MyTools.Ui.Snipping.Presenters;
using CincoVertice.MyTools.Ui.Snipping.Services;
using CincoVertice.MyTools.Ui.Zones.Models;
using CincoVertice.MyTools.Ui.Win.Calculator;
using CincoVertice.MyTools.Ui.Win.ColorPicker;
using CincoVertice.MyTools.Ui.Win.ConfigEditor;
using CincoVertice.MyTools.Ui.Win.Diagramming;
using CincoVertice.MyTools.Ui.Win.Diff;
using CincoVertice.MyTools.Ui.Win.Snipping;
using CincoVertice.MyTools.Ui.Win.Shell.Services;
using CincoVertice.MyTools.Ui.Win.Zones;
using CincoVertice.MyTools.Ui.VideoEditor.Models;
using CincoVertice.MyTools.Ui.VideoEditor.Presenters;
using CincoVertice.MyTools.Ui.VideoEditor.Services;
using CincoVertice.MyTools.Ui.Win.VideoEditor;
using CincoVertice.MyTools.Ui.Notes.Interfaces;
using CincoVertice.MyTools.Ui.Notes.Models;
using CincoVertice.MyTools.Ui.Notes.Presenters;
using CincoVertice.MyTools.Ui.Notes.Services;
using CincoVertice.MyTools.Ui.Win.Notes;
using CincoVertice.MyTools.Ui.FileExplorer.Interfaces;
using CincoVertice.MyTools.Ui.FileExplorer.Models;
using CincoVertice.MyTools.Ui.FileExplorer.Presenters;
using CincoVertice.MyTools.Ui.FileExplorer.Services;
using CincoVertice.MyTools.Ui.Win.FileExplorer;
using CincoVertice.MyTools.Ui.Win.FileExplorer.Services;

// This is a screenshot fixture, not another tray application. It shows real product forms with sample data.
// It does not register hotkeys, run scripts, read the clipboard, capture the desktop, or change user settings.
internal static class Program
{
    private static string _root = string.Empty;
    private static string _images = string.Empty;

    /// <summary>The pictures to take, by name; all of them when empty.</summary>
    private static HashSet<string> _only = [];

    [STAThread]
    private static void Main(string[] args)
    {
        _root = Path.GetFullPath(args[0]);
        _images = Path.Combine(_root, "docs", "user-guide", "images");
        _only = [.. args.Skip(1)];
        Directory.CreateDirectory(_images);
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Snipping();
        SnipArea(isAdjustable: false);
        SnipArea(isAdjustable: true);
        SnipTools();
        SnipEmoji();
        SnipColors();
        SnipSelect();
        SnipCrop();
        Recording();
        ColorMagnifier();
        Diagram();
        Diff();
        Calculator();
        Colors();
        Zones();
        Scripts();
        Mermaid();
        MermaidTemplates();
        DiagramTables();
        DiagramTableGrid();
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
        Video();
        VideoEditorFades();
        VideoEditorWaits();
        VideoSave();
        DiagramQuickBar();
        Notes("notes", shown: 0, isDark: false);
        Notes("notes-dark", shown: 2, isDark: true);
        Notes("notes-search", shown: 0, isDark: false, search: "lake");
        Notes("notes-lists", shown: 1, isDark: false);
        Notes("notes-emoji", shown: 1, isDark: false, open: tools =>
        {
            var menu = (ToolStripDropDownButton)tools.Items["EmojiMenu"]!;
            menu.ShowDropDown();
            Pump();
            menu.DropDownItems.OfType<ToolStripMenuItem>().First().ShowDropDown();
        });
        Notes("notes-code-block", shown: 2, isDark: false,
            open: tools => ((ToolStripDropDownButton)tools.Items["CodeBlockMenu"]!).ShowDropDown());
        CalculatorTranslations();
        FileExplorers();
        CodeReview();
        SettingsRestore();
    }

    /// <param name="shown">What to do once the form is on the screen, such as opening one of its menus.</param>
    private static void Capture(Form form, string name, Size? size = null, Action? shown = null)
    {
        if (_only.Count > 0 && !_only.Contains(name))
        {
            form.Dispose();
            return;
        }
        using (form)
        {
            using var icons = new AppIconService();
            form.Icon = icons.Current;
            if (size is { } chosen) form.Size = chosen;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(80, 80);
            form.Show();
            Pump();
            if (shown is not null)
            {
                shown();
                Pump();
            }
            form.Refresh();
            // What was just drawn takes a moment to reach the screen: printed at once, lines of text were missing
            Pump();
            using Bitmap bitmap = Print(form);
            // A menu or a drop-down list open on the form is a window of its own: drawn over the form where it is
            using (var graphics = Graphics.FromImage(bitmap))
            {
                foreach (ToolStripDropDown popup in OpenPopups())
                {
                    using Bitmap drawn = Print(popup);
                    graphics.DrawImage(drawn, popup.Left - form.Left, popup.Top - form.Top);
                    popup.Close();
                }
            }
            // The border a window is resized by is invisible on the screen, but Windows draws it here in black
            int border = (form.Width - form.ClientSize.Width) / 2;
            var visible = new Rectangle(border, 0, form.ClientSize.Width, form.Height - border);
            using Bitmap window = bitmap.Clone(visible, bitmap.PixelFormat);
            Save(window, name);
            form.Hide();
        }
    }

    private static void Pump()
    {
        for (int i = 0; i < 12; i++)
        {
            Application.DoEvents();
            Thread.Sleep(25);
        }
    }

    /// <summary>A window as Windows draws it, or as the control draws itself when Windows can't.</summary>
    private static Bitmap Print(Control window, uint flags = 2)
    {
        var bitmap = new Bitmap(window.Width, window.Height, PixelFormat.Format32bppArgb);
        bool printed;
        using (var graphics = Graphics.FromImage(bitmap))
        {
            nint hdc = graphics.GetHdc();
            try { printed = User32.PrintWindow(window.Handle, hdc, flags); }
            finally { graphics.ReleaseHdc(hdc); }
        }
        if (!printed) window.DrawToBitmap(bitmap, new Rectangle(Point.Empty, window.Size));
        return bitmap;
    }

    /// <summary>This program's menus and drop-down lists on the screen.</summary>
    private static List<ToolStripDropDown> OpenPopups()
    {
        var popups = new List<ToolStripDropDown>();
        User32.EnumWindows((window, _) =>
        {
            if (Control.FromHandle(window) is ToolStripDropDown { Visible: true } popup) popups.Add(popup);
            return true;
        }, 0);
        return popups;
    }

    private static void Save(Bitmap bitmap, string name)
    {
        string path = Path.Combine(_images, name + ".png");
        bitmap.Save(path, ImageFormat.Png);
        Console.WriteLine($"{name}.png: {bitmap.Width} x {bitmap.Height}");
    }

    /// <summary>The sample note every snip editor picture marks up.</summary>
    private static Bitmap Checklist()
    {
        var sample = new Bitmap(900, 490);
        using var graphics = Graphics.FromImage(sample);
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
        return sample;
    }

    /// <summary>A sample screen to snip, record or pick a color from: a notes window on a plain desktop.</summary>
    private static Bitmap SampleScreen()
    {
        var screen = new Bitmap(1000, 600);
        using var graphics = Graphics.FromImage(screen);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        graphics.Clear(Color.FromArgb(206, 222, 236));
        using var caption = new Font("Segoe UI", 10);
        using var title = new Font("Segoe UI", 20, FontStyle.Bold);
        using var body = new Font("Segoe UI", 13);
        using var button = new Font("Segoe UI", 12, FontStyle.Bold);
        graphics.FillRectangle(Brushes.White, 70, 50, 820, 480);
        graphics.FillRectangle(new SolidBrush(Color.FromArgb(243, 243, 243)), 70, 50, 820, 34);
        graphics.DrawRectangle(Pens.Silver, 70, 50, 819, 479);
        graphics.DrawString("Weekend trip - Notes", caption, Brushes.Black, 84, 57);
        graphics.DrawString("Weekend trip checklist", title, Brushes.MidnightBlue, 100, 106);
        graphics.DrawString("1. Book the train tickets", body, Brushes.Black, 104, 170);
        graphics.DrawString("2. Share the meeting point", body, Brushes.Black, 104, 215);
        graphics.DrawString("3. Pack a rain jacket", body, Brushes.Black, 104, 260);
        graphics.DrawString("Train: Saturday 8:15, platform 4", body, Brushes.SlateGray, 104, 318);
        using (var blue = new SolidBrush(Color.FromArgb(39, 102, 171))) graphics.FillRectangle(blue, 104, 384, 170, 44);
        graphics.DrawString("Book tickets", button, Brushes.White, 132, 394);
        using (var green = new SolidBrush(Color.FromArgb(46, 160, 90))) graphics.FillRectangle(green, 296, 392, 104, 28);
        graphics.DrawString("Confirmed", caption, Brushes.White, 314, 397);
        using (var orange = new SolidBrush(Color.FromArgb(236, 136, 38))) graphics.FillRectangle(orange, 412, 392, 88, 28);
        graphics.DrawString("Pending", caption, Brushes.White, 431, 397);
        return screen;
    }

    /// <summary>
    ///     The snip editor with the sample note and a tool chosen, its toolbar as the presenter shows it. Not through the
    ///     presenter, which copies the snip to the clipboard.
    /// </summary>
    private static SnipEditorForm SnipEditor(SnipTool tool, Color color, IReadOnlyList<int> sizes, int size,
        int transparency = 0)
    {
        var form = new SnipEditorForm(Checklist());
        form.ShowPalette(SnipEditorPresenter.Palette, []);
        form.ShowHideWhileSnipping(true);
        form.ShowAdjustBeforeSnipping(false);
        form.ShowZoom(100);
        form.ShowTool(tool);
        form.ShowDrawingChoices(tool is not (SnipTool.Blur or SnipTool.Select or SnipTool.Crop));
        form.ShowColor(color);
        form.ShowSizes(sizes, size);
        form.ShowTransparencies(SnipEditorPresenter.Transparencies, transparency);
        form.ShowArrowHeads(tool == SnipTool.Arrow ? SnipArrowHeads.End : null);
        form.ShowCornerRadius(SnipEditorPresenter.CornerRadii, tool == SnipTool.Rectangle ? 12 : null);
        form.ShowTextOutline(SnipEditorPresenter.TextOutlineWidths,
            tool == SnipTool.Text ? new SnipTextOutlineModel(0, Color.White) : null);
        form.ShowEmojis([], null);
        form.ShowColorChoice(tool != SnipTool.Emoji);
        form.ShowUndoRedo(true, false);
        return form;
    }

    private static ToolStripItem ToolbarItem(Form form, string name) =>
        ((ToolStrip)form.Controls.Find("Tools", true).Single()).Items[name]
        ?? throw new InvalidOperationException($"No {name} on the toolbar.");

    private static readonly Color SnipBlue = Color.FromArgb(0, 110, 200);

    /// <summary>The overlay of a snip, over the sample screen, with an area selected.</summary>
    private static void SnipArea(bool isAdjustable)
    {
        var area = new Rectangle(88, 156, 400, 140);
        var form = new SnipOverlayForm(SampleScreen(), new Rectangle(80, 80, 1000, 600));
        string size = $"{area.Width} × {area.Height}";
        if (isAdjustable)
        {
            form.ShowSelection(area, $"{size}   {SnipPresenter.ConfirmHint}", AnnotationGeometry.FrameOf(area).Handles);
        }
        else
        {
            form.ShowSelection(area, size, []);
        }
        Capture(form, isAdjustable ? "snip-adjust" : "snip-select-area");
    }

    /// <summary>Numbered steps, the smooth pen, the highlighter, an emoji and a text with an edge, on a second snip.</summary>
    private static void SnipTools()
    {
        Color red = SnipEditorPresenter.Palette[0];
        SnipEditorForm form = SnipEditor(SnipTool.Step, red, SnipEditorPresenter.StepSizes, 28);
        form.AddSnip(Checklist());
        form.ShowSnip(1, 2);
        var circle = Enumerable.Range(0, 40).Select(i =>
        {
            double angle = -2.6 + i * 2 * Math.PI * 1.04 / 39;
            return new Point(325 + (int)Math.Round(78 * Math.Cos(angle)), 378 + (int)Math.Round(27 * Math.Sin(angle)));
        }).ToList();
        form.ShowAnnotations([
            new StrokeAnnotationModel([new Point(68, 288), new Point(292, 288)],
                Color.FromArgb(128, SnipEditorPresenter.Palette[2]), 24, IsHighlight: true),
            new StepAnnotationModel(new Point(400, 188), 1, red, 28),
            new StepAnnotationModel(new Point(400, 238), 2, red, 28),
            new StepAnnotationModel(new Point(400, 288), 3, red, 28),
            new EmojiAnnotationModel(new Point(330, 288), "☔", Color.Black, 36),
            new StrokeAnnotationModel(circle, red, 4, IsSmooth: true),
            new TextAnnotationModel(new Point(470, 356), "Show this at the station", Color.White, 24,
                new SnipTextOutlineModel(4, red)),
        ]);
        Capture(form, "snip-tools");
    }

    /// <summary>The emoji list open, with the ones used last at its top.</summary>
    private static void SnipEmoji()
    {
        SnipEditorForm form = SnipEditor(SnipTool.Emoji, Color.Empty, SnipEditorPresenter.EmojiSizes, 48);
        form.ShowEmojis(["☔", "👍", "✅", "🚆", "🎒"], "☔");
        form.ShowAnnotations([
            new EmojiAnnotationModel(new Point(330, 188), "🚆", Color.Black, 40),
            new EmojiAnnotationModel(new Point(350, 238), "👍", Color.Black, 40),
            new EmojiAnnotationModel(new Point(305, 288), "☔", Color.Black, 40),
        ]);
        Capture(form, "snip-emoji", null,
            () => ((ToolStripDropDownButton)ToolbarItem(form, "EmojiDropDownButton")).ShowDropDown());
    }

    /// <summary>The rounded rectangle's toolbar: its color list open, and how round its corners are.</summary>
    private static void SnipColors()
    {
        SnipEditorForm form = SnipEditor(SnipTool.Rectangle, SnipBlue, SnipEditorPresenter.LineSizes, 4);
        form.ShowAnnotations([
            new RectangleAnnotationModel(new Rectangle(58, 164, 300, 46), SnipBlue, 4),
            new RectangleAnnotationModel(new Rectangle(58, 356, 400, 46), SnipEditorPresenter.Palette[3], 4, 24),
        ]);
        Capture(form, "snip-colors", null,
            () => ((ToolStripDropDownButton)ToolbarItem(form, "ColorDropDownButton")).ShowDropDown());
    }

    /// <summary>A text selected, with its handles, its choices on the toolbar and its right-click menu.</summary>
    private static void SnipSelect()
    {
        SnipEditorForm form = SnipEditor(SnipTool.Select, SnipBlue, SnipEditorPresenter.FontSizes, 24);
        var text = new TextAnnotationModel(new Point(470, 216), "Meet here first", SnipBlue, 24);
        form.ShowDrawingChoices(true);
        form.ShowTextOutline(SnipEditorPresenter.TextOutlineWidths, new SnipTextOutlineModel(0, Color.White));
        form.ShowAnnotations([
            new ArrowAnnotationModel(new Point(462, 236), new Point(340, 236), SnipBlue, 4),
            text,
            new BlurAnnotationModel(new Rectangle(255, 359, 190, 43)),
        ]);
        form.ShowSelection(AnnotationGeometry.SelectionOf(text, form.MeasureText));
        Capture(form, "snip-select", null,
            () => form.ShowContextMenu(new Point(560, 236), new SnipContextMenuModel(true, true, true)));
    }

    /// <summary>A crop being adjusted, with its handles and the Apply crop and Cancel buttons.</summary>
    private static void SnipCrop()
    {
        SnipEditorForm form = SnipEditor(SnipTool.Crop, SnipEditorPresenter.Palette[0], SnipEditorPresenter.LineSizes, 4);
        form.ShowAnnotations([new StepAnnotationModel(new Point(400, 238), 1, SnipEditorPresenter.Palette[0], 28)]);
        form.ShowCropPreview(new Rectangle(44, 40, 420, 280));
        Capture(form, "snip-crop");
    }

    /// <summary>
    ///     A recording of the sample screen: the red frame (its color and width from the app's) and the recording bar,
    ///     printed and placed below the area's right edge as the app places it.
    /// </summary>
    private static void Recording()
    {
        var area = new Rectangle(88, 92, 640, 350);
        using Bitmap screen = SampleScreen();
        using var bar = new RecordingBarForm(new TrayNotificationService());
        Color frameColor;
        using (var frame = new RecordingFrameForm(area)) frameColor = frame.BackColor;
        bar.ShowElapsed(TimeSpan.FromSeconds(7));
        bar.StartPosition = FormStartPosition.Manual;
        bar.Location = new Point(80, 80);
        bar.Show();
        Pump();
        bar.Refresh();
        using (Bitmap drawn = Print(bar, 0))
        using (var graphics = Graphics.FromImage(screen))
        {
            int thickness = RecordingFrameForm.Thickness;
            using var pen = new Pen(frameColor, thickness) { Alignment = System.Drawing.Drawing2D.PenAlignment.Inset };
            graphics.DrawRectangle(pen, Rectangle.Inflate(area, thickness, thickness));
            graphics.DrawImage(drawn, area.Right - bar.Width, area.Bottom + thickness + 6);
        }
        bar.Hide();
        Save(screen, "screen-recording");
    }

    /// <summary>The color picker's magnifier over a letter of the sample screen's title.</summary>
    private static void ColorMagnifier()
    {
        Bitmap screen = SampleScreen();
        // On a letter of the title, so the lens shows its edges zoomed
        Point pixel = Enumerable.Range(118, 12).SelectMany(y => Enumerable.Range(104, 40).Select(x => new Point(x, y)))
            .First(point => screen.GetPixel(point.X, point.Y).R < 60);
        Color color = screen.GetPixel(pixel.X, pixel.Y);
        var form = new ColorPickerOverlayForm(screen, new Rectangle(80, 80, 1000, 600));
        form.ShowLens(new ColorLensModel(pixel, ColorPickerPresenter.DefaultZoom,
            ColorPickerPresenter.CellsAt(ColorPickerPresenter.DefaultZoom), color, ColorText.Hex(color), ColorText.Rgb(color)));
        Capture(form, "color-magnifier");
    }

    private static void Snipping()
    {
        var form = SnipEditor(SnipTool.Arrow, Color.FromArgb(0, 110, 200), SnipEditorPresenter.LineSizes, 4);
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

    private static readonly DiagramStyleModel WeekendBlue = new(Color.FromArgb(224, 239, 255), Color.FromArgb(39, 102, 171), 2,
        false, Color.FromArgb(25, 53, 85), 20);

    /// <summary>The weekend plan: four steps, a title and three connectors.</summary>
    private static DiagramModel WeekendPlan()
    {
        DiagramStyleModel blue = WeekendBlue;
        DiagramStyleModel green = blue with { Fill = Color.FromArgb(226, 245, 232), Line = Color.SeaGreen };
        return new([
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
    }

    private static void Diagram()
    {
        DiagramStyleModel blue = WeekendBlue;
        DiagramModel diagram = WeekendPlan();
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

    // The Mermaid window with its Templates menu open, over the weekend flowchart
    private static void MermaidTemplates()
    {
        const string text = """
            flowchart TD
                A([Friday evening]) --> B{Rain forecast?}
                B -->|Yes| C[Museum and cafe]
                B -->|No| D[Hike to the lake]
                C --> E[(Trip photos)]
                D --> E
            """;
        var form = new MermaidTextForm(text, _ => null, _ => { });
        Capture(form, "diagram-mermaid-templates", new Size(760, 560), () =>
        {
            var button = (Button)form.Controls.Find("TemplatesButton", true).Single();
            button.PerformClick();
            Pump();

            // Above the button, inside the window, so the picture holds it whole
            Point top = button.PointToScreen(Point.Empty);
            foreach (ToolStripDropDown popup in OpenPopups())
            {
                popup.Location = new Point(top.X, top.Y - popup.Height);
            }
        });
    }

    private static readonly DiagramTableModel PackingTable = new(
    [
        ["Item", "Who", "Packed"],
        ["Train tickets", "Sam", "Yes"],
        ["Rain jackets", "Everyone", "Yes"],
        ["Snacks for the hike", "Alex", "Not yet"],
        ["Picnic blanket", "Jo", "Not yet"],
    ]);

    // A table on the canvas, selected, beside the step it belongs to
    private static void DiagramTables()
    {
        DiagramStyleModel blue = new(Color.FromArgb(224, 239, 255), Color.FromArgb(39, 102, 171), 2,
            false, Color.FromArgb(25, 53, 85), 18);
        DiagramStyleModel cells = blue with { Fill = Color.White, FontSize = 16 };
        Size natural = DiagramTable.NaturalSize(PackingTable, cells);
        DiagramModel diagram = new([
            new(1, DiagramShapeKind.Text, new Rectangle(60, 30, 650, 50), "Packing list",
                blue with { Fill = Color.Empty, FontSize = 27, TextAlignment = DiagramTextAlignment.Left }),
            new(2, DiagramShapeKind.RoundedRectangle, new Rectangle(60, 140, 190, 90), "Book the tickets", blue),
            new(3, DiagramShapeKind.Table, new Rectangle(new Point(340, 100), natural), "", cells,
                Table: PackingTable),
        ], [
            new(4, 2, 3, DiagramRouting.Straight, DiagramArrowHeads.End, "", blue),
        ]);
        var form = new DiagramEditorForm();
        form.ShowSizes([1, 2, 3, 4, 6], [12, 14, 16, 18, 20, 24, 28], [0, 1, 2, 3]);
        form.ShowStyle(cells, DiagramRouting.Straight, DiagramArrowHeads.End);
        form.ShowTool(DiagramTool.Select);
        form.ShowDocument("packing-list.svg", false);
        form.ShowPropertiesPanel(false);
        form.ShowImagesPanel(false);
        form.ShowLayersPanel(false);
        form.ShowZoom(100);
        form.ShowScene(new(diagram, new HashSet<int> { 3 }, new HashSet<int>(), new(1, Point.Empty), null, [], null, null, null));
        Capture(form, "diagram-table", new Size(1060, 480), () => form.ShowProperties(new DiagramPropertiesModel(
            "Table", new Rectangle(new Point(340, 100), natural), Fill: cells.Fill, Line: cells.Line,
            LineWidth: cells.LineWidth, Dashed: false, TextColor: cells.TextColor, FontSize: cells.FontSize,
            FontFamily: cells.FontFamily, TextAlignment: cells.TextAlignment, HasHeader: true,
            TextFormat: DiagramTextFormat.None)));
    }

    // The grid a table is edited in, with the second row's first cell chosen
    private static void DiagramTableGrid()
    {
        var form = new DiagramTableForm(PackingTable, (3, 0), _ => { });
        Capture(form, "diagram-table-grid", new Size(640, 320));
    }

    // Actions with the shortcuts a first run gives them, and the two example scripts: one given the shortcut its
    // comment suggests, one with none yet
    private static void Hotkeys()
    {
        (string Name, string? Shortcut, HotkeyCategory Category)[] actions =
        [
            ("CompareFiles", null, HotkeyCategory.Actions),
            ("DiagramEditor", "Ctrl+Alt+D", HotkeyCategory.Actions),
            ("OpenFileExplorer", "Ctrl+Alt+F", HotkeyCategory.Actions),
            ("OpenJsonEditor", "Ctrl+Alt+J", HotkeyCategory.Actions),
            ("OpenNotes", "Ctrl+Alt+N", HotkeyCategory.Actions),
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
        form.ShowRows(rows, rows.First(row => row.ActionName == "PasteAsText"));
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

    // Lines translated by a translator of the fixture's own: the capture never goes online
    private static void CalculatorTranslations()
    {
        var form = new CalculatorForm();
        var presenter = new CalculatorPresenter(form, new ExpressionCalculator(), translator: new SampleTranslator());
        string[] lines =
        [
            "10 km to mi",
            "br: ¿A qué hora sale el tren al lago?",
            "en: A cabana fica perto do lago.",
            "sp: Don't forget the rain jackets!",
        ];

        foreach (string line in lines)
        {
            form.SetExpression(line, line.Length);
            presenter.Evaluate();
        }

        presenter.ToggleHistory();
        form.HideSuggestions();
        Capture(form, "calculator-translate");
    }

    private sealed class SampleTranslator : ITextTranslator
    {
        private static readonly Dictionary<string, string> Translations = new()
        {
            ["¿A qué hora sale el tren al lago?"] = "A que horas sai o trem para o lago?",
            ["A cabana fica perto do lago."] = "The cabin is near the lake.",
            ["Don't forget the rain jackets!"] = "¡No olvides los impermeables!",
        };

        public Task<TranslatedTextModel> TranslateAsync(
            string text, string target, CancellationToken cancellation = default) =>
            Task.FromResult(new TranslatedTextModel(Translations[text], null));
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
            ("OpenNotes", "Ctrl+Alt+N", 'N'), ("OpenFileExplorer", "Ctrl+Alt+F", 'F'),
        ];
        // Its colors follow Windows' mode, but for this constructor, which the tests use
        var form = (KeyboardForm)Activator.CreateInstance(typeof(KeyboardForm),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, [false], null)!;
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

        // A replacement, with what it gives beside the text
        var replacing = new RegexTesterForm();
        new RegexTesterPresenter(replacing, new SampleRegexSettings(new RegexInputModel(
            @"(\d{1,2}):(\d{2})",
            "Meet at the station: 09:00\nTrain departure: 09:45\nLunch by the park: 13:30\nBack home: 19:15",
            "$1h$2"))).Start();
        replacing.ShowResultTab(true);
        Capture(replacing, "regex-tester-result", new Size(1000, 620));

        // A date with named groups, told in words
        var words = new RegexTesterForm();
        new RegexTesterPresenter(words, new SampleRegexSettings(new RegexInputModel(
            @"\b(?<day>\d{1,2}) (?<month>May|June)( at (\d{1,2}):\d{2})?",
            "Leave on 14 May at 09:00\nBack on 17 May at 19:15\nNext trip: 6 June",
            "${month} ${day}"))).Start();
        Capture(words, "regex-tester-words", new Size(1000, 620), () => ((TabControl)words.Controls.Find("ResultTabs", true)[0]).SelectedIndex = 2);

        // The quick reference beside the same sample
        var reference = new RegexTesterForm();
        new RegexTesterPresenter(reference, new SampleRegexSettings(new RegexInputModel(
            @"(\d{1,2}):(\d{2})",
            "Meet at the station: 09:00\nTrain departure: 09:45\nLunch by the park: 13:30\nBack home: 19:15",
            "$1h$2"))).Start();
        Capture(reference, "regex-tester-reference", new Size(1000, 620), () => ((TabControl)reference.Controls.Find("ResultTabs", true)[0]).SelectedIndex = 3);

        // What VS Code would refuse of a pattern, and what to write there
        var checking = new RegexTesterForm();
        new RegexTesterPresenter(checking, new SampleRegexSettings(new RegexInputModel(
            @"(?<=time:\s*)(?<hour>\d{1,2})\:(\d{2})",
            "Meet at the station, time: 09:00\nTrain departure, time: 09:45\nBack home, time: 19:15",
            "${hour}h$1",
            ChecksVsCode: true))).Start();
        Capture(checking, "regex-tester-vscode", new Size(1000, 620), () => ((TabControl)checking.Controls.Find("ResultTabs", true)[0]).SelectedIndex = 2);

        // Why a pattern finds nothing: how far it gets, and what the text has there
        var unmatched = new RegexTesterForm();
        new RegexTesterPresenter(unmatched, new SampleRegexSettings(new RegexInputModel(
            @"departure: (\d{2})h(\d{2})",
            "Meet at the station: 09:00\nTrain departure: 09:45\nLunch by the park: 13:30\nBack home: 19:15"))).Start();
        Capture(unmatched, "regex-tester-why", new Size(1000, 620), () => ((TabControl)unmatched.Controls.Find("ResultTabs", true)[0]).SelectedIndex = 2);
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

    // The video editor's Draw, enabled as in the app; never opened here, so nothing is kept or read
    private sealed class SampleSnipSettings : CincoVertice.MyTools.Ui.Snipping.Interfaces.ISnipEditorSettingsStore
    {
        public SnipEditorSettingsModel? Load() => null;

        public void Save(SnipEditorSettingsModel settings)
        {
        }
    }

    private sealed class NoTextRecognizer : CincoVertice.MyTools.Ui.Snipping.Interfaces.ITextRecognizer
    {
        public Task<IReadOnlyList<RecognizedLineModel>> ReadLinesAsync(byte[] image) => Task.FromResult<IReadOnlyList<RecognizedLineModel>>([]);
    }

    private sealed class SampleRegexSettings(RegexInputModel input) : IRegexTesterSettingsStore
    {
        public RegexInputModel? Load() => input;

        public RegexWindowModel? LoadWindow() => null;

        public void SaveWindow(RegexWindowModel window)
        {
        }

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

    private static readonly TimeSpan[] _tripScenes = [TimeSpan.Zero, TimeSpan.FromSeconds(9), TimeSpan.FromSeconds(18), TimeSpan.FromSeconds(27)];

    /// <summary>
    ///     A frame of the sample trip video, 36 s long: the station, the lake, the trail, then dinner; or of the map
    ///     close-up added to it. Drawn here, so no real video is needed.
    /// </summary>
    private static byte[] TripFrame(string? file, TimeSpan time, int width, int height)
    {
        using var frame = new Bitmap(1280, 720);
        using (var graphics = Graphics.FromImage(frame))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var title = new Font("Segoe UI", 40, FontStyle.Bold);
            double seconds = time.TotalSeconds;
            if (file is not null)
            {
                // The map close-up: streets, the station and the meeting point
                graphics.Clear(Color.FromArgb(242, 236, 220));
                using var street = new Pen(Color.White, 34);
                using var edge = new Pen(Color.FromArgb(210, 200, 180), 40);
                foreach (Pen pen in (Pen[])[edge, street])
                {
                    graphics.DrawLine(pen, 0, 300, 1280, 380);
                    graphics.DrawLine(pen, 520, 0, 600, 720);
                    graphics.DrawLine(pen, 900, 0, 760, 720);
                }
                using (var park = new SolidBrush(Color.FromArgb(170, 214, 160))) graphics.FillEllipse(park, 80, 420, 360, 240);
                using (var water = new SolidBrush(Color.FromArgb(150, 196, 236))) graphics.FillEllipse(water, 960, 60, 300, 200);
                int pin = (int)(seconds * 6);
                using (var red = new SolidBrush(Color.FromArgb(220, 50, 47))) graphics.FillEllipse(red, 545 + pin, 255, 70, 70);
                graphics.FillEllipse(Brushes.White, 565 + pin, 275, 30, 30);
                graphics.DrawString("Meeting point", title, Brushes.Black, 640 + pin, 220);
                return Png(frame, width, height);
            }
            int scene = Math.Clamp((int)(seconds / 9), 0, 3);
            double along = seconds - _tripScenes[scene].TotalSeconds;
            Color[] skies = [Color.FromArgb(150, 200, 240), Color.FromArgb(170, 214, 245), Color.FromArgb(185, 225, 250), Color.FromArgb(250, 186, 120)];
            graphics.Clear(skies[scene]);
            switch (scene)
            {
                case 0:
                    using (var platform = new SolidBrush(Color.FromArgb(120, 124, 130))) graphics.FillRectangle(platform, 0, 520, 1280, 200);
                    using (var train = new SolidBrush(Color.FromArgb(39, 102, 171))) graphics.FillRectangle(train, (int)(1300 - along * 140), 330, 900, 190);
                    for (int window = 0; window < 6; window++)
                        graphics.FillRectangle(Brushes.White, (int)(1340 - along * 140) + window * 140, 370, 90, 60);
                    graphics.DrawString("Saturday 8:15, platform 4", title, Brushes.White, 60, 580);
                    break;
                case 1:
                    using (var hills = new SolidBrush(Color.FromArgb(110, 140, 170)))
                        graphics.FillPolygon(hills, [new Point(0, 400), new Point(300, 150), new Point(600, 400), new Point(900, 120), new Point(1280, 400)]);
                    using (var water = new SolidBrush(Color.FromArgb(52, 120, 190))) graphics.FillRectangle(water, 0, 400, 1280, 320);
                    int boat = (int)(200 + along * 60);
                    graphics.FillPolygon(Brushes.White, [new Point(boat, 520), new Point(boat + 160, 520), new Point(boat + 130, 560), new Point(boat + 30, 560)]);
                    using (var sail = new SolidBrush(Color.FromArgb(236, 136, 38))) graphics.FillPolygon(sail, [new Point(boat + 80, 400), new Point(boat + 80, 515), new Point(boat + 150, 515)]);
                    break;
                case 2:
                    using (var far = new SolidBrush(Color.FromArgb(120, 180, 110))) graphics.FillEllipse(far, -200, 330, 1000, 600);
                    using (var near = new SolidBrush(Color.FromArgb(80, 150, 80))) graphics.FillEllipse(near, 500, 380, 1100, 600);
                    using (var path = new SolidBrush(Color.FromArgb(214, 190, 150))) graphics.FillPolygon(path, [new Point(560, 720), new Point(760, 720), new Point(700, 420), new Point(670, 420)]);
                    using (var sun = new SolidBrush(Color.FromArgb(255, 214, 90))) graphics.FillEllipse(sun, (int)(1000 - along * 20), 80, 120, 120);
                    graphics.DrawString("Hiking trail, 6 km", title, Brushes.White, 60, 600);
                    break;
                default:
                    using (var park = new SolidBrush(Color.FromArgb(90, 120, 70))) graphics.FillRectangle(park, 0, 480, 1280, 240);
                    for (int table = 0; table < 3; table++)
                    {
                        graphics.FillRectangle(Brushes.White, 150 + table * 360, 470, 260, 24);
                        using var leg = new SolidBrush(Color.FromArgb(90, 60, 40));
                        graphics.FillRectangle(leg, 170 + table * 360, 494, 14, 90);
                        graphics.FillRectangle(leg, 376 + table * 360, 494, 14, 90);
                    }
                    graphics.DrawString("Dinner by the park", title, Brushes.White, 60, 600);
                    break;
            }
        }
        return Png(frame, width, height);
    }

    private static byte[] Png(Bitmap bitmap, int width, int height)
    {
        double scale = Math.Min(1, Math.Min((double)width / bitmap.Width, (double)height / bitmap.Height));
        using var sized = new Bitmap(bitmap, Math.Max(1, (int)(bitmap.Width * scale)), Math.Max(1, (int)(bitmap.Height * scale)));
        using var png = new MemoryStream();
        sized.Save(png, ImageFormat.Png);
        return png.ToArray();
    }

    private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    /// <summary>
    ///     The video editor with the sample trip cut into four parts with fades, a faster part, a map close-up small on
    ///     the second track, a title drawn over the lake and music under it all. Shown through the view's methods, as the
    ///     presenter shows an edit: the presenter only edits in answer to the window's own events.
    /// </summary>
    private static VideoEditorForm VideoEditor(TimeSpan playhead)
    {
        const string map = "map-closeup.mp4";
        TimeSpan duration = Seconds(36);
        IReadOnlyList<VideoSegmentModel> segments =
        [
            new(Seconds(0), Seconds(8)) { FadeIn = Seconds(1) },
            new(Seconds(10), Seconds(18)),
            new(Seconds(19), Seconds(27), 2),
            new(Seconds(28), Seconds(36)) { FadeOut = Seconds(2) },
        ];
        var inset = new VideoInsetModel(VideoCorner.BottomRight, VideoInsetModel.Medium);
        IReadOnlyList<VideoOverlayModel> overlays =
            [new VideoOverlayModel(new VideoSegmentModel(Seconds(0), Seconds(5)) { File = map }, Seconds(9.5)) { Inset = inset, Sound = VideoOverlaySound.Both }];
        TimeSpan length = VideoTracks.LengthOf(segments, overlays);
        var form = new VideoEditorForm(new CincoVertice.MyTools.Ui.Win.VideoEditor.Services.VideoDrawingEditor(new SampleSnipSettings(), new NoTextRecognizer()));
        form.ShowVideo(new VideoInfoModel("weekend-trip.mp4", duration, 1280, 720, 30));
        form.ShowThumbnails(
        [
            .. VideoEditorPresenter.ThumbnailTimes(duration).Select(time => new VideoThumbnailModel(time, TripFrame(null, time, 128, VideoEditorPresenter.ThumbnailHeight))),
            .. VideoEditorPresenter.ThumbnailTimes(Seconds(8)).Select(time => new VideoThumbnailModel(time, TripFrame(map, time, 128, VideoEditorPresenter.ThumbnailHeight), map)),
        ]);
        form.ShowSegments(segments, null);
        form.ShowOverlays(overlays, null);
        form.ShowSounds([new VideoSoundModel("guitar-music.mp3", Seconds(0), length, Seconds(0), Seconds(180), 0.6)], null);
        form.ShowWaveform(null, SampleWaveform(duration, true, 1));
        form.ShowWaveform(map, SampleWaveform(Seconds(8), false, 2));
        form.ShowWaveform("guitar-music.mp3", SampleWaveform(Seconds(180), false, 3));
        form.ShowDrawings(
        [
            new VideoDrawingModel(
            [
                new TextAnnotationModel(new Point(60, 50), "Day 1: the lake", Color.White, 64, new SnipTextOutlineModel(6, Color.FromArgb(30, 30, 30))),
                new ArrowAnnotationModel(new Point(330, 170), new Point(430, 380), Color.FromArgb(255, 196, 0), 10),
            ], Seconds(8.5), Seconds(13)),
        ], null);
        form.ShowGaps(VideoCuts.Gaps(segments, duration));
        form.ShowMarkers(new VideoMarkersModel(TimeSpan.Zero, length));
        form.ShowPlayhead(playhead);

        // The still at the playhead: the first track's frame, and the map small in its corner while it plays
        (_, TimeSpan file) = VideoCuts.At(segments, playhead);
        (double x, double y, double width, double height) = VideoInsets.BoxOf(inset, 1280, 720, 1280, 720);
        bool isMapShown = playhead >= overlays[0].At && playhead < overlays[0].End;
        form.ShowFrame(
            TripFrame(null, file, 1280, 720),
            isMapShown ? new VideoInsetFrameModel(TripFrame(map, playhead - overlays[0].At, 1280, 720), x / 1280, y / 720, width / 1280, height / 720) : null,
            VideoFades.DarknessAt(VideoFades.Of(segments, overlays), playhead));
        form.ShowCommands(new VideoCommandsModel(true, true, true, true, false, true, null, true, 1, false, true, true, true, CanRecord: true));
        form.ShowStatus($"{VideoCuts.Format(playhead)} / {VideoCuts.Format(length)}   {segments.Count} parts kept of {VideoCuts.Format(duration)}");
        form.ShowTitle("weekend-trip.mp4 * - Video editor");
        return form;
    }

    private static void Video()
    {
        Capture(VideoEditor(Seconds(11)), "video-editor", new Size(1200, 760));
    }

    // A part's menu, open at its Fade out lengths; the timeline's own menu, opened where a right-click opens it
    private static void VideoEditorFades()
    {
        VideoEditorForm form = VideoEditor(Seconds(24));
        Capture(form, "video-editor-fades", new Size(1200, 760), () =>
        {
            Control timeline = form.Controls.Find("Timeline", true).Single();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            float x = (float)timeline.GetType().GetMethod("XOf", flags)!.Invoke(timeline, [Seconds(25)])!;
            var strip = (Rectangle)timeline.GetType().GetProperty("Strip", flags)!.GetValue(timeline)!;
            var at = new Point((int)x, strip.Top + strip.Height / 2);
            var menu = (ContextMenuStrip)timeline.GetType().GetMethod("MenuAt", flags)!.Invoke(timeline, [at])!;
            menu.Show(timeline, new Point(at.X - 300, at.Y - 150));
            Pump();
            menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "Fade &out").ShowDropDown();
        });
    }

    private static void VideoEditorWaits()
    {
        IReadOnlyList<VideoSegmentModel> segments = [new(Seconds(0), Seconds(95))];
        IReadOnlyList<VideoWaitModel> waits =
            [new(0, Seconds(12), Seconds(31)), new(0, Seconds(40), Seconds(43)), new(0, Seconds(58), Seconds(80))];
        var form = new VideoWaitsForm(VideoWaitOptionsModel.Default,
            options => VideoWaits.Describe(segments, waits, options));
        Capture(form, "video-waits");
    }

    // A made-up loudness: speech in bursts with pauses (the video), a steady beat (music), so the picture needs no file
    private static VideoWaveformModel SampleWaveform(TimeSpan length, bool isSpeech, int seed)
    {
        var random = new Random(seed);
        var peaks = new byte[(int)(length.TotalSeconds * VideoWaveformModel.DefaultPeaksPerSecond)];
        for (int slot = 0; slot < peaks.Length; slot++)
        {
            double seconds = slot / (double)VideoWaveformModel.DefaultPeaksPerSecond;
            double level = isSpeech
                ? (seconds % 6 < 4 ? 0.35 + 0.45 * Math.Abs(Math.Sin(seconds * 7.3)) : 0.04)
                : 0.45 + 0.25 * Math.Abs(Math.Sin(seconds * Math.PI * 2)) + 0.1 * Math.Sin(seconds * 0.4);
            peaks[slot] = (byte)Math.Clamp((level + random.NextDouble() * 0.12) * 255, 0, 255);
        }

        return new VideoWaveformModel(VideoWaveformModel.DefaultPeaksPerSecond, peaks);
    }

    // The save dialog for an MP4 at high quality, with an estimate from a fixed rate rather than a sample saved
    private static void VideoSave()
    {
        var video = new VideoInfoModel("weekend-trip.mp4", Seconds(36), 1920, 1080, 30);
        TimeSpan length = Seconds(29);
        VideoSaveChoicesModel choices = VideoSaveChoicesModel.Default with { Quality = VideoSaveQuality.High };
        string Describe(VideoSaveChoicesModel chosen)
        {
            VideoSaveOptionsModel options = VideoSaveSizes.OptionsOf(video, chosen, length);
            long most = VideoSaveSizes.MostBytes(options, length, true);
            long size = VideoSaveSizes.Estimate(options, length, true, most / length.TotalSeconds * 0.4);
            return $"About {VideoSaveSizes.FormatSize(size)} (at most {VideoSaveSizes.FormatSize(most)}).";
        }

        var form = new VideoSaveForm(VideoSaveSizes.DialogOf(video, choices, length), Describe,
            (chosen, _) => Task.FromResult(Describe(chosen)));
        Capture(form, "video-save");
    }

    // The weekend plan with one step selected: the quick style bar above it, its Styles menu open
    private static void DiagramQuickBar()
    {
        DiagramModel diagram = WeekendPlan();
        DiagramShapeModel step = diagram.Shapes.Single(shape => shape.Id == 2);
        DiagramThemeModel theme = DiagramThemes.Of("Office");
        var form = new DiagramEditorForm();
        form.ShowSizes([1, 2, 3, 4, 6], [12, 14, 16, 18, 20, 24, 28], [0, 1, 2, 3]);
        form.ShowStyle(WeekendBlue, DiagramRouting.Straight, DiagramArrowHeads.End);
        form.ShowPalette(new DiagramPaletteModel(theme.Name, [.. DiagramThemes.All.Select(other => other.Name)],
            DiagramThemes.Grid(theme), DiagramThemes.StandardColors, [])
        {
            Presets = DiagramThemes.Presets(theme),
        });
        form.ShowTool(DiagramTool.Select);
        form.ShowDocument("weekend-plan.svg", false);
        form.ShowPropertiesPanel(false);
        form.ShowImagesPanel(false);
        form.ShowLayersPanel(false);
        form.ShowZoom(100);
        void Select()
        {
            form.ShowProperties(new DiagramPropertiesModel("Rounded rectangle", step.Bounds, Fill: step.Style.Fill,
                Line: step.Style.Line, LineWidth: step.Style.LineWidth, Dashed: false, TextColor: step.Style.TextColor,
                FontSize: step.Style.FontSize, Text: step.Text, FontFamily: step.Style.FontFamily,
                TextAlignment: step.Style.TextAlignment, TextFormat: DiagramTextFormat.None));
            form.ShowScene(new(diagram, new HashSet<int> { 2 }, new HashSet<int>(), new(1, Point.Empty), step.Bounds, [], null, null, null));
        }

        Select();
        Capture(form, "diagram-quick-bar", new Size(1060, 650), () =>
        {
            Select();
            Pump();
            var bar = (ToolStrip)form.Controls.Find("QuickBar", true).Single();
            ((ToolStripDropDownButton)bar.Items["QuickStylesButton"]!).ShowDropDown();
        });
    }

    // Sample notes in a folder of their own under the system's temporary folder, deleted after; never the app's notes
    private static string SampleNotes()
    {
        string folder = Path.Combine(Path.GetTempPath(), "mytools-marketing-notes");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Weekend by the lake.md"), """
            # Weekend by the lake

            Train leaves at **08:15**, platform 4. Back on ==Sunday evening==.

            ## To do

            - [x] Book the cabin
            - [x] Buy train tickets
            - [ ] Check the forecast
            - [ ] Pack the camera

            ## Stops

            | Day | Stop | Time |
            |---|---|---|
            | Sat | Lake trail | 11:00 |
            | Sat | Cafe by the pier | 15:30 |
            | Sun | Boat rental | 10:00 |

            ~~Picnic at the old mill~~: closed this weekend. See the [packing list](Packing%20list.md).

            """.ReplaceLineEndings("\n"));
        File.WriteAllText(Path.Combine(folder, "Packing list.md"), """
            # Packing list 🎒

            1. Clothes
               1. Rain jacket ☔
               2. Hiking boots 🥾
            2. Camera and charger 📷
               1. Spare battery
                  1. Charged the night before
            3. Snacks for the trail 🍫

            """.ReplaceLineEndings("\n"));
        File.WriteAllText(Path.Combine(folder, "Booking.md"), """
            # Cabin booking

            What the booking site sent back:

            ```json
            {
              "cabin": "Pine 3",
              "nights": 2,
              "guests": 3,
              "paid": true
            }
            ```

            Copy the photos when we're back:

            ```powershell
            # Photos from the camera to the trip folder
            Copy-Item "E:\DCIM\*.jpg" "D:\Trips\Lake" -Force
            ```

            """.ReplaceLineEndings("\n"));
        return folder;
    }

    private static void Notes(
        string name, int shown, bool isDark, string? search = null, Action<ToolStrip>? open = null)
    {
        string folder = SampleNotes();
        string[] files = ["Weekend by the lake.md", "Packing list.md", "Booking.md"];
        var settings = new SampleNotesSettings(new NotesSettingsModel(
            [.. files.Select(file => new NoteTabSettingsModel(Path.Combine(folder, file), 0))], shown,
            IsDark: isDark, IsPreviewShown: search is null,
            RecentEmojis: ["🎒", "☔", "🥾", "📷", "🍫", "✅"]));
        var form = new NotesForm();
        var presenter = new NotesPresenter(form, new DiskNoteFiles(), settings, folder);
        presenter.Start();
        Capture(form, name, new Size(1060, 640), () =>
        {
            if (search is not null)
            {
                ((ToolStrip)form.Controls.Find("Tools", true).Single()).Items["SearchButton"]!.PerformClick();
                ((ToolStrip)form.Controls.Find("SearchTools", true).Single()).Items["SearchBox"]!.Text = search;
            }
            // The preview and the search follow a moment after typing stops
            for (int i = 0; i < 4; i++) Pump();
            open?.Invoke((ToolStrip)form.Controls.Find("Tools", true).Single());
            // The status bar shows the note's whole path: only its name here, so no folder of this computer shows
            var status = (StatusStrip)form.Controls.Find("StatusBar", true).Single();
            ToolStripItem label = status.Items["StatusLabel"]!;
            label.Text = label.Text?.Replace(folder + Path.DirectorySeparatorChar, string.Empty, StringComparison.Ordinal);
        });
        Directory.Delete(folder, true);
    }

    private sealed class SampleNotesSettings(NotesSettingsModel settings) : INotesSettingsStore
    {
        public NotesSettingsModel? Load() => settings;

        public void Save(NotesSettingsModel saved)
        {
        }
    }

    /// <summary>
    ///     The file explorer on a disk that exists only here, so no folder, drive or date of this computer shows.
    /// </summary>
    private static void FileExplorer(
        string name, FileExplorerSettingsModel settings, string? selected = null, string? menuOf = null, int? tabMenuOf = null)
    {
        var form = new FileExplorerForm();
        var presenter = new FileExplorerPresenter(form, new SampleDisk(), new NoFileOperations(), new NoFileClipboard(),
            new NoFileLauncher(), new NoFolderWatcher(), new SampleExplorerSettings(settings), [], @"D:\Trips",
            new JsonFileIconThemeStore(
                Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "material-icons.json"),
                Path.Combine(FileExplorerWindowService.MaterialIconsFolder, "icons"),
                Path.Combine(Path.GetTempPath(), "mytools-marketing-no-icons.json")));
        presenter.Start();
        Capture(form, name, new Size(1280, 620), () =>
        {
            // Folders are read in the background, and the tree opens down to the one shown a step at a time
            for (int i = 0; i < 3; i++) Pump();
            ListView list = form.Controls.Find("LeftPane", true).Single().Controls.Find("List", true).OfType<ListView>().Single();
            if ((selected ?? menuOf) is string file)
            {
                int index = Enumerable.Range(0, list.VirtualListSize).First(i => list.Items[i].Text == file);
                list.Focus();
                list.SelectedIndices.Clear();
                list.SelectedIndices.Add(index);
                list.FocusedItem = list.Items[index];
                for (int i = 0; i < 3; i++) Pump();
                if (menuOf is not null) OpenItemMenu(form, list, index);
            }
            if (tabMenuOf is int tab) OpenTabMenu(form.Controls.Find("LeftPane", true).Single(), tab);
        });
        presenter.Dispose();
    }

    /// <summary>The right-click menu of a folder, without the commands of programs this computer may have.</summary>
    private static void OpenItemMenu(FileExplorerForm form, ListView list, int index)
    {
        const System.Reflection.BindingFlags Hidden =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        T Field<T>(string field) => (T)typeof(FileExplorerForm).GetField(field, Hidden)!.GetValue(form)!;
        typeof(FileExplorerForm).GetMethod("PrepareItemMenu", Hidden)!
            .Invoke(form, [new[] { Path.Combine(@"D:\Trips", list.Items[index].Text) }, true, false]);
        Field<ToolStripMenuItem>("SevenZipItem").Visible = false;
        Rectangle row = list.GetItemRect(index);
        Field<ContextMenuStrip>("ItemMenu").Show(list.PointToScreen(new Point(150, row.Top + (row.Height / 2))));
    }

    /// <summary>The menu of a right-click on a tab, under it.</summary>
    private static void OpenTabMenu(Control pane, int tab)
    {
        var menu = (ContextMenuStrip)pane.GetType()
            .GetMethod("PrepareTabMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(pane, [tab])!;
        var tabs = (ToolStrip)pane.Controls.Find("TabStrip", true).Single();
        Rectangle button = tabs.Items[tab].Bounds;
        menu.Show(tabs.PointToScreen(new Point(button.Left + (button.Width / 2), button.Bottom - 2)));
    }

    private static readonly string[] ExplorerFavorites = [@"D:\Trips", @"D:\Trips\Photos", @"D:\Recipes"];

    private static void FileExplorers()
    {
        FilePaneSettingsModel photos = new([@"D:\Trips", @"D:\Trips\Photos", @"D:\Recipes"], 1);
        FilePaneSettingsModel trips = photos with { Shown = 0 };
        FileExplorer("file-explorer", new([photos], IsPreviewShown: true, Favorites: ExplorerFavorites, IsDark: false),
            selected: "Lake at noon.png");
        FileExplorer("file-explorer-two-panes",
            new([trips, new([@"D:\Backup\Trips"])], IsTwoPanes: true, Favorites: ExplorerFavorites, IsDark: false),
            selected: "Weekend plan.md");
        FileExplorer("file-explorer-menu", new([trips], Favorites: ExplorerFavorites, IsDark: false), menuOf: "Photos");
        FileExplorer("file-explorer-tab-menu", new([trips], Favorites: ExplorerFavorites[..2], IsDark: false), tabMenuOf: 2);
        FolderSizes();
        FileExplorer("file-explorer-dark", new([trips], IsPreviewShown: true, Favorites: ExplorerFavorites,
            IsDark: true, Icons: FileIconStyle.Material), selected: "Weekend plan.md");
    }

    // The checker's own results on three small files, written to a temporary folder and shown as if they were in another
    private static void CodeReview()
    {
        const string Folder = @"D:\Projects\TripPlanner";
        var files = new Dictionary<string, string>
        {
            ["PackingList.cs"] = "namespace TripPlanner;\n\npublic class PackingList\n{\n    //Things to take\n"
                + "    public int Count { get; set; }\n\n\n    public bool IsReady()\n    {\n        if(Count > 0)\n        {\n"
                + "            return true;   \n        }\n\n        return false;\n    }\n}\n",
            ["Route.cs"] = "namespace TripPlanner;\n\npublic class Route\n{\n    public int Stops { get; set; }\n\n"
                + "    public int Days(int perDay)\n    {\n        return Math.Max( 1, Stops / perDay );\n    }\n\n}\n",
            ["Weather.cs"] = "namespace TripPlanner;\n\npublic class Weather\n{\n    public bool IsSunny { get; set; }\n}\n",
            ["map.js"] = "function show(stop) {\n  const name = stop.name;\n\n    return name;\n}\n",
        };
        string temporary = Directory.CreateTempSubdirectory("marketing").FullName;
        List<FileCheckResultModel> results;
        try
        {
            foreach (var (name, text) in files) File.WriteAllText(Path.Combine(temporary, name), text);
            results = new CodeCheckerService(CodeLanguageModel.All).CheckFolder(temporary);
        }
        finally
        {
            Directory.Delete(temporary, recursive: true);
        }
        foreach (FileCheckResultModel result in results)
        {
            result.FilePath = Path.Combine(Folder, Path.GetFileName(result.FilePath));
        }

        var form = new CodeReviewForm();
        Capture(form, "code-review", new Size(860, 480), () =>
        {
            form.InitializeConsoleOutput();
            form.ShowCheckingFolder(Folder);
            form.ShowCheckResults(Folder, results);
            for (int i = 0; i < 3; i++) Pump();
        });
    }

    // The review of a restore, before anything is changed
    private static void SettingsRestore()
    {
        static SettingsFileModel FileOf(string path, SettingsChangeKind change) => new(
            path, change, change == SettingsChangeKind.NotInBackup ? null : [], string.Empty, string.Empty);
        var plan = new SettingsRestorePlanModel(@"D:\Backup\my-tools-settings.zip",
        [
            FileOf("hotkeys.cfg", SettingsChangeKind.Changed), FileOf("hotstrings.cfg", SettingsChangeKind.Changed),
            FileOf("zones.cfg", SettingsChangeKind.Changed), FileOf(@"scripts\TripMessage.mts", SettingsChangeKind.Added),
            FileOf(@"images\Tent.svg", SettingsChangeKind.NotInBackup),
            FileOf("recording.cfg", SettingsChangeKind.Same), FileOf("activity.cfg", SettingsChangeKind.Same),
            FileOf(@"scripts\PasteAsText.mts", SettingsChangeKind.Same),
        ]);
        var form = new SettingsRestoreForm(plan, (_, _) => { });
        Capture(form, "settings-restore", shown: () =>
        {
            var list = (ListView)form.Controls.Find("FilesList", searchAllChildren: true).Single();
            list.SelectedIndices.Add(0);
            list.Focus();
        });
    }

    // What takes the space in the trip's folder
    private static void FolderSizes()
    {
        var form = new FolderSizeForm(isDark: false);
        var presenter = new FolderSizePresenter(form, new SampleSizes(), @"D:\Trips");
        presenter.Start();
        Capture(form, "folder-sizes", new Size(900, 420), () =>
        {
            for (int i = 0; i < 3; i++) Pump();
        });
        presenter.Dispose();
    }

    private sealed class SampleSizes : IFolderSizeReader
    {
        public FolderSizeNodeModel Read(
            string folder, IProgress<FolderSizeProgressModel>? progress, CancellationToken cancellation)
        {
            var root = new FolderSizeNodeModel(folder, null)
            {
                Files =
                [
                    new("Lake photos.zip", 482_344_960), new("Tickets.zip", 184_320), new("Booking.json", 1_310),
                    new("Packing list.md", 268), new("Weekend plan.md", 225),
                ],
            };
            FolderSizeNodeModel Inside(string name, int files, long size) => new(name, root)
            {
                Files = [.. Enumerable.Range(1, files).Select(i => new FolderSizeFileModel($"{name} {i}", size))],
            };
            root.Folders = [Inside("Maps", 12, 6_300_000), Inside("Music", 38, 7_900_000), Inside("Photos", 214, 4_100_000), Inside("Videos", 9, 236_000_000)];
            root.AddUp();

            return root;
        }
    }

    /// <summary>A small disk of trip files, held in memory.</summary>
    private sealed class SampleDisk : IFileSystem
    {
        private const string Plan = """
            # Weekend by the lake

            Train leaves at **08:15**, platform 4.

            - [x] Book the cabin
            - [x] Buy train tickets
            - [ ] Pack the camera

            | Day | Stop | Time |
            |---|---|---|
            | Sat | Lake trail | 11:00 |
            | Sun | Boat rental | 10:00 |
            """;

        private static readonly DateTime Day = new(2026, 6, 13, 9, 30, 0);

        private readonly Dictionary<string, FileEntryModel> _entries = new(StringComparer.OrdinalIgnoreCase);

        public SampleDisk()
        {
            foreach (string folder in new[]
                     {
                         @"D:\Backup", @"D:\Backup\Trips", @"D:\Backup\Trips\Photos", @"D:\Music", @"D:\Recipes",
                         @"D:\Trips", @"D:\Trips\Maps", @"D:\Trips\Music", @"D:\Trips\Photos", @"D:\Trips\Videos",
                     })
            {
                Add(folder, null, _entries.Count);
            }

            (string Path, long Size)[] files =
            [
                (@"D:\Trips\Weekend plan.md", Plan.Length), (@"D:\Trips\Packing list.md", 268),
                (@"D:\Trips\Booking.json", 1_310), (@"D:\Trips\Tickets.zip", 184_320),
                (@"D:\Trips\Lake photos.zip", 48_234_496),
                (@"D:\Trips\Photos\Lake at dawn.png", 2_411_000), (@"D:\Trips\Photos\Lake at noon.png", 2_875_000),
                (@"D:\Trips\Photos\Pier 2.png", 1_960_000), (@"D:\Trips\Photos\Pier 10.png", 2_120_000),
                (@"D:\Trips\Photos\Trail map.png", 840_000), (@"D:\Trips\Photos\Captions.md", 620),
                (@"D:\Backup\Trips\Weekend plan.md", 377), (@"D:\Backup\Trips\Packing list.md", 268),
                (@"D:\Recipes\Trail mix.md", 540),
            ];
            foreach ((string path, long size) in files) Add(path, size, _entries.Count);
        }

        private void Add(string path, long? size, int index) => _entries[path] = new FileEntryModel(
            Path.GetFileName(path), path, size is null, size, Day.AddDays(-index).AddMinutes(index * 47));

        public IReadOnlyList<FileEntryModel> List(string folder, bool includeHidden) =>
            [.. _entries.Values.Where(entry => string.Equals(
                Path.GetDirectoryName(entry.Path), folder, StringComparison.OrdinalIgnoreCase))];

        public bool FolderExists(string path) =>
            path.TrimEnd('\\') == "D:" || (_entries.TryGetValue(path, out FileEntryModel? entry) && entry.IsFolder);

        public bool FileExists(string path) => _entries.TryGetValue(path, out FileEntryModel? entry) && !entry.IsFolder;

        public IReadOnlyList<string> Roots() => [@"D:\"];

        public string Rename(string path, string newName) => path;

        public string CreateFolder(string parent, string name) => Path.Combine(parent, name);

        public byte[] ReadStart(string path, int maxBytes) => Path.GetExtension(path) == ".png"
            ? TripFrame(null, TimeSpan.FromSeconds(13), 960, 540)
            : System.Text.Encoding.UTF8.GetBytes(Plan);

        public long LengthOf(string path) => _entries[path].Size ?? 0;
    }

    private sealed class SampleExplorerSettings(FileExplorerSettingsModel settings) : IFileExplorerSettingsStore
    {
        public FileExplorerSettingsModel? Load() => settings;

        public void Save(FileExplorerSettingsModel saved)
        {
        }
    }

    private sealed class NoFileOperations : IFileOperations
    {
        public bool Copy(IReadOnlyList<string> paths, string folder) => false;

        public bool Move(IReadOnlyList<string> paths, string folder) => false;

        public bool Delete(IReadOnlyList<string> paths, bool permanently) => false;
    }

    private sealed class NoFileClipboard : IFileClipboard
    {
        public void PutFiles(IReadOnlyList<string> paths, bool isCut)
        {
        }

        public FileClipboardModel? ReadFiles() => null;

        public void PutText(string text)
        {
        }

        public void Clear()
        {
        }
    }

    private sealed class NoFileLauncher : IFileLauncher
    {
        public bool HasCode => false;

        public bool HasWinMerge => false;

        public bool HasGitBash => false;

        public void Open(string path)
        {
        }

        public void ShowInExplorer(string folder, string? selected = null)
        {
        }

        public void OpenInCode(IReadOnlyList<string> paths)
        {
        }

        public void CompareInWinMerge(IReadOnlyList<string> paths)
        {
        }

        public void OpenTerminal(FileTerminal terminal, string folder)
        {
        }
    }

    private sealed class NoFolderWatcher : IFolderWatcher
    {
        public IDisposable Watch(string folder, Action changed) => new MemoryStream();
    }
}
