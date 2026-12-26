using CincoVertice.Common.Ui.Win.Controls.Rtf;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.RegexTester.Models;
using CincoVertice.MyTools.Ui.RegexTester.Services;
using CincoVertice.MyTools.Ui.RegexTester.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Notes;

namespace CincoVertice.MyTools.Ui.Win.RegexTester;

/// <summary>
///     Regex tester view: the pattern and its options, the text with its matches colored (<see cref="CodeTextControl"/>,
///     whose undo leaves the colors out), and beside it, as tall, the list of matches and
///     groups, the text replaced, the pattern told in words, or the quick reference, in tabs.
///     <see cref="Ui.RegexTester.Presenters.RegexTesterPresenter"/> decides what it shows; the form tells it of a change
///     once the user pauses (<see cref="InputTimer"/>), so a long text isn't run at every key.
/// </summary>
public partial class RegexTesterForm : Form, IRegexTesterView
{
    private static readonly Color _matchColor = Color.FromArgb(255, 236, 140);
    private static readonly Color _otherMatchColor = Color.FromArgb(255, 205, 130);
    private static readonly Color _partColor = Color.FromArgb(0, 80, 160);

    // A color per group number, again from the first past the last
    private static readonly Color[] _groupColors =
    [
        Color.FromArgb(170, 215, 255),
        Color.FromArgb(175, 235, 175),
        Color.FromArgb(255, 190, 220),
        Color.FromArgb(215, 200, 255),
        Color.FromArgb(160, 235, 230),
    ];

    private IReadOnlyList<RegexRowModel> _rows = [];

    // The explanation shown, and where each line starts in its box, which wraps them
    private IReadOnlyList<RegexExplanationModel> _explanation = [];
    private readonly List<int> _explanationStarts = [];

    // While the user drags the divider, which also moves as the window is laid out
    private bool _isDividerDragged;

    // While the boxes are filled here, not by the user
    private bool _isShowing;

    public RegexTesterForm()
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        FillPieceMenu();
        FillExampleMenu();
        FillReference();

        // Rescaling sets one font over all the explanation; this also rescales the window once, when it's dropped on
        // another monitor
        DpiFollower.Attach(this, _ =>
        {
            NumberTabs();
            DrawCopyIcons();
            WriteExplanation();
        });
    }

    public event EventHandler? InputChanged;

    public event EventHandler<RegexRowModel>? RowChosen;

    public event EventHandler<RegexPieceRequestModel>? PieceChosen;

    public event EventHandler<RegexExampleModel>? ExampleChosen;

    public event EventHandler<RegexExplanationModel>? ExplanationChosen;

    public event EventHandler? CopyResultRequested;

    public event EventHandler<bool>? CopyInputRequested;

    public event EventHandler<RegexWindowModel>? WindowChanged;

    public RegexInputModel Input => new(
        PatternBox.Text,
        SampleBox.Text,
        ReplacementBox.Text,
        IgnoreCaseCheckBox.Checked,
        MultilineCheckBox.Checked,
        DotAllCheckBox.Checked,
        VsCodeCheckBox.Checked);

    /// <summary>The text box, for the tests.</summary>
    internal CodeTextControl Sample => SampleBox;

    /// <summary>The matches list, for the tests.</summary>
    internal ListView Matches => MatchesList;

    /// <summary>The Matches and Result tabs, for the tests.</summary>
    internal TabControl Tabs => ResultTabs;

    /// <summary>The text replaced and its button, for the tests.</summary>
    internal (CodeTextControl Box, Button Copy) Result => (ResultBox, CopyResultButton);

    /// <summary>The copy buttons beside the pattern and the replacement, for the tests.</summary>
    internal (Button Pattern, Button Replacement) CopyInput => (CopyPatternButton, CopyReplacementButton);

    /// <summary>The explanation, for the tests.</summary>
    internal RichTextBox Words => WordsBox;

    /// <summary>The replacement box, for the tests.</summary>
    internal TextBox Replacement => ReplacementBox;

    /// <summary>The divider between the text and the tabs, for the tests.</summary>
    internal SplitContainer Divider => MainSplit;

    /// <summary>The pattern box, for the tests.</summary>
    internal TextBox Pattern => PatternBox;

    /// <summary>The Add menu, for the tests.</summary>
    internal ContextMenuStrip Pieces => PieceMenu;

    /// <summary>The Examples menu, for the tests.</summary>
    internal ContextMenuStrip Examples => ExampleMenu;

    /// <summary>The quick reference, for the tests.</summary>
    internal ListView Reference => ReferenceList;

    /// <summary>The color a part is shown in, for the tests.</summary>
    internal static Color ColorOf(RegexHighlightModel highlight) => highlight.Kind switch
    {
        RegexHighlightKind.Match => _matchColor,
        RegexHighlightKind.OtherMatch => _otherMatchColor,
        _ => _groupColors[(Math.Max(1, highlight.Group) - 1) % _groupColors.Length],
    };

    public void ShowInput(RegexInputModel input)
    {
        _isShowing = true;

        try
        {
            PatternBox.Text = input.Pattern;
            ReplacementBox.Text = input.Replacement;
            IgnoreCaseCheckBox.Checked = input.IgnoreCase;
            MultilineCheckBox.Checked = input.Multiline;
            DotAllCheckBox.Checked = input.DotAll;
            VsCodeCheckBox.Checked = input.ChecksVsCode;

            // A new text: undo starts here. The same text (an example on the user's) keeps its undo.
            if (SampleBox.Text != input.Text)
            {
                SampleBox.SetCode(input.Text);
            }
        }
        finally
        {
            _isShowing = false;
        }
    }

    public void ShowHighlights(IReadOnlyList<RegexHighlightModel> highlights) =>
        SampleBox.SetBackgrounds(BackgroundsOf(highlights));

    public void ShowRows(IReadOnlyList<RegexRowModel> rows)
    {
        _rows = rows;
        MatchesList.BeginUpdate();

        try
        {
            MatchesList.Items.Clear();

            foreach (RegexRowModel row in rows)
            {
                var item = new ListViewItem([row.Name, row.Value, row.Place]);

                if (row.IsGroup)
                {
                    item.ForeColor = SystemColors.GrayText;
                }

                MatchesList.Items.Add(item);
            }
        }
        finally
        {
            MatchesList.EndUpdate();
        }
    }

    public void ShowStatus(string text, bool isProblem)
    {
        StatusLabel.Text = text;
        StatusLabel.ForeColor = isProblem ? Color.Firebrick : SystemColors.ControlText;
    }

    public void ShowReplaced(string? text, IReadOnlyList<RegexHighlightModel> highlights)
    {
        string shown = text ?? string.Empty;

        if (ResultBox.Text != shown)
        {
            // Kept where it was scrolled to: a change of the replacement would go back to the top of a long text
            int line = ResultBox.GetLineFromCharIndex(ResultBox.GetCharIndexFromPosition(Point.Empty));

            ResultBox.SetCode(shown);
            _ = User32.SendMessage(ResultBox.Handle, User32.EM_LINESCROLL, 0, line);
        }

        ResultBox.SetBackgrounds(BackgroundsOf(highlights));
        ResultLabel.Text = text is null ? "Write what to replace with, above" : "The text, with each match replaced";
        CopyResultButton.Enabled = shown.Length > 0;
    }

    public void ShowResultTab(bool isResult)
    {
        // The user is reading another tab
        if (ResultTabs.SelectedTab == WordsPage || ResultTabs.SelectedTab == ReferencePage)
        {
            return;
        }

        ChooseTab(isResult ? ResultPage : MatchesPage);
    }

    public void ShowExplanation(IReadOnlyList<RegexExplanationModel> lines)
    {
        // Typing in the text changes nothing of it: it stays scrolled where it was
        if (!_explanation.SequenceEqual(lines))
        {
            _explanation = lines;
            WriteExplanation();
        }
    }

    public void SelectPart(bool isReplacement, int start, int length)
    {
        TextBox box = isReplacement ? ReplacementBox : PatternBox;

        // Typed in since the explanation was written, it may be shorter
        start = Math.Min(start, box.TextLength);
        box.Focus();
        box.Select(start, Math.Min(length, box.TextLength - start));
        box.ScrollToCaret();
    }

    public void ShowWindow(RegexWindowModel window)
    {
        // It may have been saved on a larger screen than this one
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;

        Size = new Size(Math.Min(window.Width, area.Width), Math.Min(window.Height, area.Height));

        // The divider keeps its part of the width as the window grows, so before it's maximized
        MainSplit.SplitterDistance = Math.Clamp(
            (int)Math.Round(MainSplit.Width * Math.Clamp(window.TextPart, 0, 1)),
            MainSplit.Panel1MinSize,
            MainSplit.Width - MainSplit.SplitterWidth - MainSplit.Panel2MinSize);
        WindowState = window.IsMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
    }

    public void WriteClipboard(string text) => Clipboard.SetText(text);

    public void ShowPattern(RegexEditModel pattern, bool eachLine)
    {
        // A change of the user's: it runs once they pause, as typing does
        PatternBox.Text = pattern.Text;
        PatternBox.Select(pattern.SelectionStart, pattern.SelectionLength);
        PatternBox.Focus();

        if (eachLine)
        {
            MultilineCheckBox.Checked = true;
        }
    }

    public void SelectText(int start, int length)
    {
        SampleBox.Select(start, length);
        SampleBox.ScrollToCaret();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ctrl and a number: a tab. Always taken, even past the last one: RichEdit would change the line spacing
        if ((keyData & Keys.Modifiers) == Keys.Control && NoteTabButton.IndexOfKey(keyData & Keys.KeyCode) is int tab)
        {
            if (tab < ResultTabs.TabCount)
            {
                ChooseTab(ResultTabs.TabPages[tab]);
            }

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    // WinForms gives the focus to the tab chosen, from under what's being typed: it goes back to where it was, unless
    // that was in the tab left
    private void ChooseTab(TabPage page)
    {
        Control? focused = ActiveControl;

        while (focused is ContainerControl { ActiveControl: Control inner })
        {
            focused = inner;
        }

        bool goesBack = focused is { Focused: true } && !ResultTabs.Contains(focused);
        (int start, int length) = focused is TextBoxBase box ? (box.SelectionStart, box.SelectionLength) : (0, 0);

        ResultTabs.SelectedTab = page;

        if (goesBack && focused is { Focused: false })
        {
            focused.Focus();
            (focused as TextBoxBase)?.Select(start, length);
        }
    }

    // The number Ctrl and it choose each tab with, as the notes' tabs show it, drawn for the monitor's scaling
    private void NumberTabs()
    {
        ImageList? before = ResultTabs.ImageList;
        var badges = new ImageList { ColorDepth = ColorDepth.Depth32Bit };

        for (int i = 0; i < ResultTabs.TabCount; i++)
        {
            using Bitmap badge = NoteTabButton.BadgeOf(NoteTabButton.NumberOf(i) ?? string.Empty, ResultTabs.Font);

            if (i == 0)
            {
                // Once it has its handle, it copies each picture added; before, it keeps the picture, freed here
                badges.ImageSize = badge.Size;
                _ = badges.Handle;
            }

            badges.Images.Add(badge);
        }

        ResultTabs.ImageList = badges;
        before?.Dispose();

        for (int i = 0; i < ResultTabs.TabCount; i++)
        {
            ResultTabs.TabPages[i].ImageIndex = i;
        }
    }

    private void DrawCopyIcons()
    {
        foreach (Button button in new[] { CopyPatternButton, CopyReplacementButton })
        {
            Image? before = button.Image;
            button.Image = ToolbarIcons.DrawGlyph(
                ToolbarGlyphs.Copy, DpiFollower.Scaled(16, DeviceDpi), SystemColors.ControlText);
            before?.Dispose();
        }
    }

    private static CodeBackground[] BackgroundsOf(IReadOnlyList<RegexHighlightModel> highlights) =>
        [.. highlights.Select(part => new CodeBackground(part.Start, part.Length, ColorOf(part)))];

    // A paragraph per line: its number, the part as written, then what it means, further in for what's inside another
    private void WriteExplanation()
    {
        int indent = DpiFollower.Scaled(18, DeviceDpi);
        int margin = DpiFollower.Scaled(6, DeviceDpi);

        using var partFont = new Font("Consolas", WordsBox.Font.Size);
        using var headingFont = new Font(WordsBox.Font, FontStyle.Bold);

        _explanationStarts.Clear();
        WordsBox.Clear();

        foreach (RegexExplanationModel line in _explanation)
        {
            // A line between the pattern and the replacement
            if (line.IsHeading && _explanationStarts.Count > 0)
            {
                WordsBox.AppendText("\n");
            }

            _explanationStarts.Add(WordsBox.TextLength);
            WordsBox.Select(WordsBox.TextLength, 0);
            WordsBox.SelectionIndent = margin + (line.IsHeading ? 0 : indent * (line.Level + 1));
            WordsBox.SelectionHangingIndent = line.IsHeading ? 0 : indent;

            if (line.Number.Length > 0)
            {
                Write(line.Number + ".  ", WordsBox.Font, SystemColors.GrayText);
            }

            if (line.Part.Length > 0)
            {
                Write(line.Part, partFont, _partColor);
                Write("   ", WordsBox.Font, WordsBox.ForeColor);
            }

            Write(line.Meaning + "\n", line.IsHeading ? headingFont : WordsBox.Font, WordsBox.ForeColor);
        }

        WordsBox.Select(0, 0);
        WordsBox.ScrollToCaret();
    }

    private void Write(string text, Font font, Color color)
    {
        WordsBox.Select(WordsBox.TextLength, 0);
        WordsBox.SelectionFont = font;
        WordsBox.SelectionColor = color;
        WordsBox.SelectedText = text;
    }

    /// <summary>The line of the explanation at a character of its box; null when there's none.</summary>
    internal RegexExplanationModel? ExplanationAt(int character)
    {
        int line = _explanationStarts.FindLastIndex(start => start <= character);

        return line < 0 ? null : _explanation[line];
    }

    // An item per part, in a submenu per group: what it writes beside its title, what it matches as its tooltip.
    // The items are made here, from the list, so their Click is wired here.
    private void FillPieceMenu()
    {
        var submenus = new Dictionary<string, ToolStripMenuItem>();

        foreach (RegexPieceModel piece in RegexPieces.All)
        {
            var item = new ToolStripMenuItem(piece.Title)
            {
                ShortcutKeyDisplayString = piece.Example,
                ToolTipText = piece.Description,
                Tag = piece,
            };
            item.Click += PieceItem_Click;

            if (piece.Group.Length == 0)
            {
                PieceMenu.Items.Add(item);
                continue;
            }

            if (!submenus.TryGetValue(piece.Group, out ToolStripMenuItem? submenu))
            {
                if (submenus.Count == 0)
                {
                    PieceMenu.Items.Add(new ToolStripSeparator());
                }

                submenu = new ToolStripMenuItem(piece.Group);
                submenu.DropDown.ShowItemToolTips = true;
                submenus.Add(piece.Group, submenu);
                PieceMenu.Items.Add(submenu);
            }

            submenu.DropDownItems.Add(item);
        }
    }

    // A submenu per group, an item per example with what it matches as its tooltip. Made here, from the list, so
    // their Click is wired here.
    private void FillExampleMenu()
    {
        foreach (IGrouping<string, RegexExampleModel> group in RegexExamples.All.GroupBy(example => example.Group))
        {
            var submenu = new ToolStripMenuItem(group.Key);
            submenu.DropDown.ShowItemToolTips = true;

            foreach (RegexExampleModel example in group)
            {
                var item = new ToolStripMenuItem(example.Title) { ToolTipText = example.Description, Tag = example };
                item.Click += ExampleItem_Click;
                submenu.DropDownItems.Add(item);
            }

            ExampleMenu.Items.Add(submenu);
        }
    }

    // A row per part, under its heading
    private void FillReference()
    {
        var groups = new Dictionary<string, ListViewGroup>();
        ReferenceList.BeginUpdate();

        foreach (RegexReferenceModel row in RegexReference.All)
        {
            if (!groups.TryGetValue(row.Group, out ListViewGroup? group))
            {
                group = new ListViewGroup(row.Group);
                groups.Add(row.Group, group);
                ReferenceList.Groups.Add(group);
            }

            // The tooltip shows a description the column cuts
            ReferenceList.Items.Add(
                new ListViewItem([row.Pattern, row.Description], group) { ToolTipText = row.Description });
        }

        ReferenceList.EndUpdate();
    }

    // The descriptions take the width the patterns leave
    private void ReferenceList_Resize(object? sender, EventArgs e) =>
        ReferenceDescriptionColumn.Width =
            Math.Max(ReferencePatternColumn.Width, ReferenceList.ClientSize.Width - ReferencePatternColumn.Width);

    private void ExamplesButton_Click(object? sender, EventArgs e) =>
        ExampleMenu.Show(ExamplesButton, new Point(0, ExamplesButton.Height));

    private void ExampleItem_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripItem { Tag: RegexExampleModel example })
        {
            InputTimer.Stop();
            ExampleChosen?.Invoke(this, example);
        }
    }

    private void AddButton_Click(object? sender, EventArgs e) =>
        PieceMenu.Show(AddButton, new Point(0, AddButton.Height));

    // The sample's text can be added only while some of it is selected
    private void PieceMenu_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        foreach (ToolStripItem item in PieceMenu.Items)
        {
            if (item.Tag is RegexPieceModel { IsSampleText: true })
            {
                item.Enabled = SampleBox.SelectionLength > 0;
            }
        }
    }

    private void PieceItem_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripItem { Tag: RegexPieceModel piece })
        {
            PieceChosen?.Invoke(
                this,
                new RegexPieceRequestModel(
                    piece,
                    new RegexEditModel(PatternBox.Text, PatternBox.SelectionStart, PatternBox.SelectionLength),
                    SampleBox.SelectedText));
        }
    }

    private void Input_Changed(object? sender, EventArgs e)
    {
        CopyPatternButton.Enabled = PatternBox.TextLength > 0;
        CopyReplacementButton.Enabled = ReplacementBox.TextLength > 0;

        if (_isShowing)
        {
            return;
        }

        InputTimer.Stop();
        InputTimer.Start();
    }

    private void InputTimer_Tick(object? sender, EventArgs e)
    {
        InputTimer.Stop();
        InputChanged?.Invoke(this, EventArgs.Empty);
    }

    // Not a drag, which selects some of it to copy
    private void WordsBox_MouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left
            && WordsBox.SelectionLength == 0
            && ExplanationAt(WordsBox.GetCharIndexFromPosition(e.Location)) is RegexExplanationModel line)
        {
            ExplanationChosen?.Invoke(this, line);
        }
    }

    private void CopyPatternButton_Click(object? sender, EventArgs e) => CopyInputRequested?.Invoke(this, false);

    private void CopyReplacementButton_Click(object? sender, EventArgs e) => CopyInputRequested?.Invoke(this, true);

    private void CopyResultButton_Click(object? sender, EventArgs e) =>
        CopyResultRequested?.Invoke(this, EventArgs.Empty);

    private void MainSplit_SplitterMoving(object? sender, SplitterCancelEventArgs e) => _isDividerDragged = true;

    private void MainSplit_SplitterMoved(object? sender, SplitterEventArgs e)
    {
        if (_isDividerDragged)
        {
            _isDividerDragged = false;
            TellWindow();
        }
    }

    private void RegexTesterForm_ResizeEnd(object? sender, EventArgs e) => TellWindow();

    private void RegexTesterForm_FormClosing(object? sender, FormClosingEventArgs e) => TellWindow();

    // At each change, not only at closing: the app may be ended without closing its windows
    private void TellWindow()
    {
        // Its normal size, also while it's maximized or minimized
        Size size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;

        WindowChanged?.Invoke(
            this,
            new RegexWindowModel(
                size.Width,
                size.Height,
                WindowState == FormWindowState.Maximized,
                (double)MainSplit.SplitterDistance / MainSplit.Width));
    }

    private void MatchesList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (MatchesList.SelectedIndices.Count == 1 && MatchesList.SelectedIndices[0] < _rows.Count)
        {
            RowChosen?.Invoke(this, _rows[MatchesList.SelectedIndices[0]]);
        }
    }
}
