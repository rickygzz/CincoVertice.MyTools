using System.ComponentModel;
using System.Diagnostics;
using System.Media;
using CincoVertice.Common.WinApi.Helpers;
using CincoVertice.Common.WinApi.Libs;
using CincoVertice.MyTools.Ui.Help.Models;
using CincoVertice.MyTools.Ui.Help.Views;
using CincoVertice.MyTools.Ui.Win.Behaviors;
using CincoVertice.MyTools.Ui.Win.Help.Models;
using CincoVertice.MyTools.Ui.Win.Help.Services;

namespace CincoVertice.MyTools.Ui.Win.Help;

/// <summary>
///     The user guide reader: on the left a search box over the pages, or the pages a search found; on the right the
///     page in a RichTextBox, with back and forward, its outline, and find in the page. Dark when Windows' apps are,
///     until its button chooses dark or light.
///     <see cref="Ui.Help.Presenters.HelpPresenter"/> decides what to show; the form shows it, and says what was
///     clicked.
/// </summary>
public partial class HelpForm : Form, IHelpView
{
    private const string BaseTitle = "My Tools help";

    // How many lines show above a text found by a search, for what it's in
    private const int LinesAboveFound = 3;

    private readonly ToolbarIcons _toolbarIcons;

    // As Windows' apps are when the window opens, or as chosen with its button
    private bool _isDark;

    // The list's bold font, at the size of the monitor the window is on
    private Font _boldFont;

    private MarkdownDocumentModel? _document;
    private string? _shownPage;

    // While the list is filled, its changes are not the user's
    private bool _isUpdating;

    public HelpForm()
        : this(DarkMode.IsOn())
    {
    }

    /// <param name="isDark">Dark, whatever Windows' mode is; for the tests.</param>
    internal HelpForm(bool isDark)
    {
        _isDark = isDark;
        InitializeComponent();
        VersionInTitle.Attach(this);
        _toolbarIcons = new ToolbarIcons
        {
            { BackButton, ToolbarGlyphs.Back },
            { ForwardButton, ToolbarGlyphs.Forward },
            { OutlineButton, ToolbarGlyphs.List },
            { FindNextButton, ToolbarGlyphs.ChevronDown },
            { ThemeButton, ToolbarGlyphs.Moon },
        };
        _toolbarIcons.Attach(this);
        _boldFont = new Font(PagesListBox.Font, FontStyle.Bold);
        ActiveControl = PageTextBox;
        ApplyColors();
        DpiFollower.Attach(this, _ => FollowDpi());
    }

    /// <summary>
    ///     On a monitor with other scaling: the list's rows measured again with its font, and the page laid out again,
    ///     where it was read. RichEdit sizes the page's text for the monitor itself, but WinForms' rescaling of the
    ///     box's font sets that font over all of it.
    /// </summary>
    private void FollowDpi()
    {
        Font old = _boldFont;
        _boldFont = new Font(PagesListBox.Font, FontStyle.Bold);
        old.Dispose();

        if (PagesListBox.Items.Count > 0)
        {
            int selected = PagesListBox.SelectedIndex;
            FillList([.. PagesListBox.Items.Cast<object>()]);
            _isUpdating = true;
            PagesListBox.SelectedIndex = selected;
            _isUpdating = false;
        }

        PageTextBox.LayOutAgain();
    }

    public event EventHandler<string>? LinkClicked;

    public event EventHandler<string>? PageChosen;

    public event EventHandler? BackRequested;

    public event EventHandler? ForwardRequested;

    public event EventHandler<string>? SearchRequested;

    public event EventHandler<HelpSearchResultModel>? SearchResultChosen;

    public event EventHandler? ThemeToggled;

    public event EventHandler? WindowClosing;

    /// <summary>Where each link of the page shown starts, in the text, how long it is, and where it goes.</summary>
    public IReadOnlyList<(int Start, int Length, string Target)> Links => PageTextBox.Links;

    public int TopPosition => PageTextBox.TopPosition;

    public Rectangle WindowBounds => WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

    public bool IsMaximized => WindowState == FormWindowState.Maximized;

    public bool IsDark => _isDark;

    /// <summary>The page's text box, for the tests.</summary>
    internal MarkdownPreviewControl Page => PageTextBox;

    /// <summary>What the list on the left shows, for the tests.</summary>
    internal IReadOnlyList<object> ListItems => [.. PagesListBox.Items.Cast<object>()];

    /// <returns>Where the heading starts in the text; null when the page has no such heading.</returns>
    public int? PositionOf(string anchor) => PageTextBox.PositionOf(anchor);

    public void PlaceWindow(Rectangle bounds, bool isMaximized)
    {
        // Not on a monitor that's gone
        if (Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
        }

        if (isMaximized)
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    public void ShowPages(IReadOnlyList<HelpPageModel> pages)
    {
        FillList(pages.Cast<object>());
        SelectShownPage();
    }

    public void ShowSearchResults(string text, IReadOnlyList<HelpSearchResultModel> results)
    {
        FillList(results.Count > 0 ? results.Cast<object>() : [$"No page has \"{text}\"."]);
    }

    public void ShowPage(HelpPageModel page, MarkdownDocumentModel document, string? anchor)
    {
        _document = document;
        _shownPage = page.Name;
        Text = page.Title.Length == 0 ? BaseTitle : $"{page.Title} - {BaseTitle}";
        SelectShownPage();
        ShowOutline(document);
        PageTextBox.ShowDocument(document);
        ScrollTo(anchor);
    }

    public void ScrollTo(string? anchor)
    {
        ScrollToPosition(anchor is not null && PageTextBox.PositionOf(anchor) is int position ? position : 0);
    }

    public void ScrollToPosition(int position) => PageTextBox.ScrollToPosition(position);

    public void HighlightText(string text)
    {
        FindTextBox.Text = text;
        Find(0);

        if (PageTextBox.SelectionLength > 0)
        {
            PageTextBox.ScrollLineToTop(PageTextBox.SelectionStart, LinesAboveFound);
        }
    }

    public void ShowNavigation(bool canGoBack, bool canGoForward)
    {
        BackButton.Enabled = canGoBack;
        ForwardButton.Enabled = canGoForward;
    }

    public void OpenExternal(string url)
    {
        try
        {
            using var _ = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            ShowProblem($"Could not open {url}: {ex.Message}");
        }
    }

    public void ShowTheme(bool isDark)
    {
        if (isDark == _isDark)
        {
            return;
        }

        // The page's colors are in its RTF: laid out again in them, the same text at the top
        int top = TopPosition;

        _isDark = isDark;
        ApplyColors();

        if (_document is not null)
        {
            ScrollToPosition(top);
        }

        if (IsHandleCreated)
        {
            ApplyWindowTheme();
        }

        foreach (ToolStripItem item in OutlineButton.DropDownItems)
        {
            item.ForeColor = Tools.ForeColor;
        }

        PagesListBox.Invalidate();
    }

    public void ShowProblem(string message)
    {
        MessageBox.Show(this, message, BaseTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>Windows draws the title bar and the scroll bars; dark, it's told so once they're there.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_isDark)
        {
            ApplyWindowTheme();
        }
    }

    private void ApplyWindowTheme()
    {
        DarkMode.UseDarkTitleBar(Handle, _isDark);
        DarkMode.UseDarkScrollBars(PageTextBox.Handle, _isDark);
        DarkMode.UseDarkScrollBars(PagesListBox.Handle, _isDark);
    }

    /// <summary>
    ///     Tab and Shift+Tab in the page go from link to link, selecting it; Enter opens the one selected, or the one
    ///     the caret is in. Tab never reaches KeyDown: the form takes it to move the focus first.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (PageTextBox.Focused && PageTextBox.Links.Count > 0)
        {
            switch (keyData)
            {
                case Keys.Tab:
                    PageTextBox.SelectLink(forward: true);
                    return true;

                case Keys.Shift | Keys.Tab:
                    PageTextBox.SelectLink(forward: false);
                    return true;

                case Keys.Enter when PageTextBox.LinkAtCaret() is string target:
                    LinkClicked?.Invoke(this, target);
                    return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>The window's colors, dark or light; light ones are Windows' own, as the designer has them.</summary>
    private void ApplyColors()
    {
        Color page = MarkdownRtfWriter.BackgroundOf(_isDark);
        Color side = _isDark ? Color.FromArgb(37, 37, 38) : SystemColors.Window;
        Color text = _isDark ? DarkColorTable.Text : SystemColors.WindowText;

        BackColor = _isDark ? DarkColorTable.Background : SystemColors.Control;
        ForeColor = _isDark ? text : SystemColors.ControlText;

        DarkToolStrips.Apply(_isDark, Tools, OutlineButton.DropDown);
        ThemeButton.Text = _isDark ? "&Light" : "&Dark";
        _toolbarIcons.Set(ThemeButton, _isDark ? ToolbarGlyphs.Sun : ToolbarGlyphs.Moon);
        ThemeButton.ToolTipText = _isDark ? "Show the help in light colors" : "Show the help in dark colors";
        FindTextBox.BackColor = side;
        FindTextBox.ForeColor = text;
        Split.BackColor = BackColor;
        Split.Panel1.BackColor = side;
        PagesListBox.BackColor = side;
        PagesListBox.ForeColor = text;
        SearchTextBox.BackColor = page;
        SearchTextBox.ForeColor = text;
        PagePanel.BackColor = page;
        PageTextBox.IsDark = _isDark;
        PageTextBox.ForeColor = text;
    }

    private void FillList(IEnumerable<object> items)
    {
        _isUpdating = true;
        PagesListBox.BeginUpdate();
        PagesListBox.Items.Clear();
        PagesListBox.Items.AddRange(items.ToArray());
        PagesListBox.EndUpdate();
        _isUpdating = false;
    }

    // The page shown, when the list has it
    private void SelectShownPage()
    {
        _isUpdating = true;
        PagesListBox.SelectedItem = PagesListBox.Items.OfType<HelpPageModel>().FirstOrDefault(
            item => item.Name == _shownPage);
        _isUpdating = false;
    }

    // The page's headings, but the title, to go to
    private void ShowOutline(MarkdownDocumentModel document)
    {
        foreach (ToolStripItem item in OutlineButton.DropDownItems.Cast<ToolStripItem>().ToList())
        {
            item.Dispose();
        }

        IEnumerable<MarkdownBlockModel> headings = document.Blocks.Where(
            block => block.Kind == MarkdownBlockKind.Heading && block.Level is 2 or 3 && block.Anchor is not null);

        foreach (MarkdownBlockModel heading in headings)
        {
            string anchor = heading.Anchor!;

            // A level 3 heading in from its level 2; an & shown, not taken as the item's key
            string text = (heading.Level == 3 ? "      " : string.Empty)
                + heading.PlainText.Replace("&", "&&", StringComparison.Ordinal);
            var item = new ToolStripMenuItem(
                text,
                null,
                (_, _) => LinkClicked?.Invoke(this, "#" + anchor));

            item.ForeColor = Tools.ForeColor;
            OutlineButton.DropDownItems.Add(item);
        }

        OutlineButton.Enabled = OutlineButton.DropDownItems.Count > 0;
    }

    private void Find(int start)
    {
        string text = FindTextBox.Text;

        if (text.Length == 0)
        {
            return;
        }

        int position = start < PageTextBox.TextLength ? PageTextBox.Find(text, start, RichTextBoxFinds.None) : -1;

        // From the top again
        if (position < 0 && start > 0)
        {
            position = PageTextBox.Find(text, 0, RichTextBoxFinds.None);
        }

        if (position < 0)
        {
            SystemSounds.Beep.Play();

            return;
        }

        PageTextBox.ScrollToCaret();
    }

    private void FindNext() => Find(PageTextBox.SelectionStart + PageTextBox.SelectionLength);

    /// <summary>Esc clears what's being found or searched first; then it closes the window.</summary>
    /// <returns>Whether there was something to clear.</returns>
    internal bool ClearFindOrSearch()
    {
        if (SearchTextBox.Focused && SearchTextBox.TextLength > 0)
        {
            SearchTextBox.Clear();

            return true;
        }

        if (FindTextBox.TextLength > 0)
        {
            FindTextBox.Clear();
            PageTextBox.Select(PageTextBox.SelectionStart, 0);
            PageTextBox.Focus();

            return true;
        }

        return false;
    }

    private void Search()
    {
        SearchTimer.Stop();
        SearchRequested?.Invoke(this, SearchTextBox.Text);
    }

    private void BackButton_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void ForwardButton_Click(object? sender, EventArgs e) => ForwardRequested?.Invoke(this, EventArgs.Empty);

    private void FindNextButton_Click(object? sender, EventArgs e) => FindNext();

    private void ThemeButton_Click(object? sender, EventArgs e) => ThemeToggled?.Invoke(this, EventArgs.Empty);

    private void FindTextBox_TextChanged(object? sender, EventArgs e) => Find(PageTextBox.SelectionStart);

    private void FindTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            FindNext();
            e.SuppressKeyPress = true;
        }
    }

    // Searched once the typing stops for a moment
    private void SearchTextBox_TextChanged(object? sender, EventArgs e)
    {
        SearchTimer.Stop();
        SearchTimer.Start();
    }

    private void SearchTimer_Tick(object? sender, EventArgs e) => Search();

    private void SearchTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter:
                Search();
                break;

            // To the list, to go through what it found
            case Keys.Down when PagesListBox.Items.Count > 0:
                PagesListBox.Focus();
                break;

            default:
                return;
        }

        e.SuppressKeyPress = true;
    }

    private void PagesListBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_isUpdating)
        {
            return;
        }

        switch (PagesListBox.SelectedItem)
        {
            case HelpPageModel page:
                PageChosen?.Invoke(this, page.Name);
                break;

            case HelpSearchResultModel result:
                SearchResultChosen?.Invoke(this, result);
                break;
        }
    }

    // A page is a line; a page a search found is two: its title and how often, then the text around it
    private void PagesListBox_MeasureItem(object? sender, MeasureItemEventArgs e)
    {
        int line = PagesListBox.Font.Height;
        e.ItemHeight = PagesListBox.Items[e.Index] is HelpSearchResultModel ? (line * 2) + 10 : line + 6;
    }

    private void PagesListBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        bool isSelected = (e.State & DrawItemState.Selected) != 0;
        Color selected = _isDark ? Color.FromArgb(0, 84, 153) : SystemColors.Highlight;
        Color back = isSelected ? selected : PagesListBox.BackColor;
        Color text = isSelected ? (_isDark ? Color.White : SystemColors.HighlightText) : PagesListBox.ForeColor;
        Color quiet = isSelected ? text : (_isDark ? Color.FromArgb(160, 160, 160) : SystemColors.GrayText);

        using (var brush = new SolidBrush(back))
        {
            e.Graphics.FillRectangle(brush, e.Bounds);
        }

        const TextFormatFlags Line =
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        int line = PagesListBox.Font.Height;
        var first = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + 3, e.Bounds.Width - 8, line);

        switch (PagesListBox.Items[e.Index])
        {
            case HelpSearchResultModel result:
                string times = result.Count == 1 ? "once" : $"{result.Count} times";
                TextRenderer.DrawText(e.Graphics, $"{result.Title} ({times})", _boldFont, first, text, Line);
                first.Offset(0, line + 2);
                TextRenderer.DrawText(e.Graphics, result.Snippet, PagesListBox.Font, first, quiet, Line);
                break;

            case HelpPageModel page:
                TextRenderer.DrawText(e.Graphics, page.Title, PagesListBox.Font, first, text, Line);
                break;

            case string message:
                TextRenderer.DrawText(e.Graphics, message, PagesListBox.Font, first, quiet, Line);
                break;
        }

        e.DrawFocusRectangle();
    }

    private void PageTextBox_PageLinkClicked(object? sender, string target) => LinkClicked?.Invoke(this, target);

    // The mouse's back and forward buttons
    private void PageTextBox_MouseUp(object? sender, MouseEventArgs e)
    {
        switch (e.Button)
        {
            case MouseButtons.XButton1:
                BackRequested?.Invoke(this, EventArgs.Empty);
                break;

            case MouseButtons.XButton2:
                ForwardRequested?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    // Laid out again once the size stops changing, the same text at the top
    private void PageTextBox_Resize(object? sender, EventArgs e)
    {
        if (_document is not null && !PageTextBox.IsLaidOutAtWidth)
        {
            ResizeTimer.Stop();
            ResizeTimer.Start();
        }
    }

    private void ResizeTimer_Tick(object? sender, EventArgs e)
    {
        ResizeTimer.Stop();
        PageTextBox.LayOutAgain();
    }

    private void HelpForm_KeyDown(object? sender, KeyEventArgs e)
    {
        bool isTyping = FindTextBox.Focused || SearchTextBox.Focused;

        switch (e.KeyData)
        {
            case Keys.Alt | Keys.Left or Keys.BrowserBack:
            case Keys.Back when !isTyping:
                BackRequested?.Invoke(this, EventArgs.Empty);
                break;

            case Keys.Alt | Keys.Right or Keys.BrowserForward:
                ForwardRequested?.Invoke(this, EventArgs.Empty);
                break;

            case Keys.Control | Keys.F:
                FindTextBox.Focus();
                FindTextBox.SelectAll();
                break;

            case Keys.Control | Keys.E:
                SearchTextBox.Focus();
                SearchTextBox.SelectAll();
                break;

            case Keys.F3:
                FindNext();
                break;

            case Keys.Escape:
                if (!ClearFindOrSearch())
                {
                    Close();
                }

                break;

            default:
                return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void HelpForm_FormClosing(object? sender, FormClosingEventArgs e) =>
        WindowClosing?.Invoke(this, EventArgs.Empty);
}
