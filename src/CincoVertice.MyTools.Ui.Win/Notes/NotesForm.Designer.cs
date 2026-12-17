namespace CincoVertice.MyTools.Ui.Win.Notes;

partial class NotesForm
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            EmojiMenu.Image?.Dispose();
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Tools = new ToolStrip();
        NewButton = new ToolStripButton();
        OpenButton = new ToolStripButton();
        RenameButton = new ToolStripButton();
        CloseTabButton = new ToolStripButton();
        ExportMenu = new ToolStripDropDownButton();
        ExportHtmlItem = new ToolStripMenuItem();
        ExportPdfItem = new ToolStripMenuItem();
        ToolsSeparator = new ToolStripSeparator();
        FindButton = new ToolStripButton();
        SearchButton = new ToolStripButton();
        ViewMenu = new ToolStripDropDownButton();
        LineNumbersItem = new ToolStripMenuItem();
        WordWrapItem = new ToolStripMenuItem();
        PreviewItem = new ToolStripMenuItem();
        PreviewOnlyItem = new ToolStripMenuItem();
        DarkItem = new ToolStripMenuItem();
        EmojiMenu = new ToolStripDropDownButton();
        RecentEmojisLabel = new ToolStripLabel();
        RecentEmojis = new Snipping.EmojiPaletteControl();
        RecentEmojisHost = new ToolStripControlHost(RecentEmojis);
        RecentEmojisSeparator = new ToolStripSeparator();
        CodeBlockMenu = new ToolStripDropDownButton();
        InsertSeparator = new ToolStripSeparator();
        ZoomSeparator = new ToolStripSeparator();
        ZoomInItem = new ToolStripMenuItem();
        ZoomOutItem = new ToolStripMenuItem();
        ResetZoomItem = new ToolStripMenuItem();
        HelpMenu = new ToolStripDropDownButton();
        MarkdownHelpItem = new ToolStripMenuItem();
        CodeBlocksHelpItem = new ToolStripMenuItem();
        NotesHelpItem = new ToolStripMenuItem();
        ThemeButton = new ToolStripButton();
        TabStrip = new ToolStrip();
        FindBar = new ToolStrip();
        FindLabel = new ToolStripLabel();
        FindBox = new ToolStripTextBox();
        FindPreviousButton = new ToolStripButton();
        FindNextButton = new ToolStripButton();
        MatchCaseButton = new ToolStripButton();
        FindStatusLabel = new ToolStripLabel();
        FindCloseButton = new ToolStripButton();
        EditorPanel = new Panel();
        Gutter = new NoteLineGutter();
        PreviewSplitter = new Splitter();
        PreviewPanel = new Panel();
        PreviewBox = new Help.MarkdownPreviewControl();
        SearchSplitter = new Splitter();
        SearchPanel = new Panel();
        SearchList = new ListView();
        NoteColumn = new ColumnHeader();
        LineColumn = new ColumnHeader();
        TextColumn = new ColumnHeader();
        SearchTools = new ToolStrip();
        SearchLabel = new ToolStripLabel();
        SearchBox = new ToolStripTextBox();
        SearchMatchCaseButton = new ToolStripButton();
        SearchStatusLabel = new ToolStripLabel();
        SearchCloseButton = new ToolStripButton();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        AutosaveTimer = new System.Windows.Forms.Timer(components);
        SearchTimer = new System.Windows.Forms.Timer(components);
        PreviewTimer = new System.Windows.Forms.Timer(components);
        Tools.SuspendLayout();
        EditorPanel.SuspendLayout();
        FindBar.SuspendLayout();
        SearchPanel.SuspendLayout();
        PreviewPanel.SuspendLayout();
        SearchTools.SuspendLayout();
        StatusBar.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { NewButton, OpenButton, RenameButton, CloseTabButton, ExportMenu, ToolsSeparator, EmojiMenu, CodeBlockMenu, InsertSeparator, FindButton, SearchButton, ViewMenu, HelpMenu, ThemeButton });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(900, 25);
        Tools.TabIndex = 0;
        //
        // NewButton
        //
        NewButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        NewButton.Name = "NewButton";
        NewButton.Text = "&New";
        NewButton.ToolTipText = "A new note in the notes folder (Ctrl+N)";
        NewButton.Click += NewButton_Click;
        //
        // OpenButton
        //
        OpenButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        OpenButton.Name = "OpenButton";
        OpenButton.Text = "&Open...";
        OpenButton.ToolTipText = "Open a note or any text file (Ctrl+O)";
        OpenButton.Click += OpenButton_Click;
        //
        // RenameButton
        //
        RenameButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RenameButton.Name = "RenameButton";
        RenameButton.Text = "&Rename...";
        RenameButton.ToolTipText = "Rename the note shown, and its file (F2)";
        RenameButton.Click += RenameButton_Click;
        //
        // CloseTabButton
        //
        CloseTabButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CloseTabButton.Name = "CloseTabButton";
        CloseTabButton.Text = "&Close tab";
        CloseTabButton.ToolTipText = "Close the note shown; it stays in its file, and an empty note is deleted (Ctrl+W)";
        CloseTabButton.Click += CloseTabButton_Click;
        //
        // ExportMenu
        //
        ExportMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ExportMenu.DropDownItems.AddRange(new ToolStripItem[] { ExportHtmlItem, ExportPdfItem });
        ExportMenu.Name = "ExportMenu";
        ExportMenu.Text = "&Export";
        ExportMenu.ToolTipText = "Save the note shown as a page, as the preview shows it";
        //
        // ExportHtmlItem
        //
        ExportHtmlItem.Name = "ExportHtmlItem";
        ExportHtmlItem.Text = "As &HTML...";
        ExportHtmlItem.Click += ExportHtmlItem_Click;
        //
        // ExportPdfItem
        //
        ExportPdfItem.Name = "ExportPdfItem";
        ExportPdfItem.Text = "As &PDF...";
        ExportPdfItem.Click += ExportPdfItem_Click;
        //
        // EmojiMenu
        //
        EmojiMenu.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        EmojiMenu.DropDownItems.AddRange(new ToolStripItem[] { RecentEmojisLabel, RecentEmojisHost, RecentEmojisSeparator });
        EmojiMenu.Name = "EmojiMenu";
        EmojiMenu.Text = "&Emoji";
        EmojiMenu.ToolTipText = "Emoji at the caret: the ones used last, then all of them by group";
        //
        // RecentEmojisLabel
        //
        RecentEmojisLabel.ForeColor = SystemColors.GrayText;
        RecentEmojisLabel.Name = "RecentEmojisLabel";
        RecentEmojisLabel.Text = "Used last";
        //
        // RecentEmojis
        //
        RecentEmojis.Name = "RecentEmojis";
        RecentEmojis.EmojiPicked += EmojiPalette_EmojiPicked;
        //
        // RecentEmojisHost
        //
        RecentEmojisHost.AutoSize = true;
        RecentEmojisHost.Name = "RecentEmojisHost";
        //
        // RecentEmojisSeparator
        //
        RecentEmojisSeparator.Name = "RecentEmojisSeparator";
        //
        // CodeBlockMenu
        //
        CodeBlockMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CodeBlockMenu.Name = "CodeBlockMenu";
        CodeBlockMenu.Text = "&Code block";
        CodeBlockMenu.ToolTipText = "A code block of a language, around the selection or at the caret";
        //
        // InsertSeparator
        //
        InsertSeparator.Name = "InsertSeparator";
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // FindButton
        //
        FindButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FindButton.Name = "FindButton";
        FindButton.Text = "&Find";
        FindButton.ToolTipText = "Find in the note shown (Ctrl+F; F3 for the next)";
        FindButton.Click += FindButton_Click;
        //
        // SearchButton
        //
        SearchButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SearchButton.Name = "SearchButton";
        SearchButton.Text = "&Search all notes";
        SearchButton.ToolTipText = "Find in every note, as a list of the lines (Ctrl+Shift+F)";
        SearchButton.Click += SearchButton_Click;
        //
        // ViewMenu
        //
        ViewMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ViewMenu.DropDownItems.AddRange(new ToolStripItem[] { LineNumbersItem, WordWrapItem, PreviewItem, PreviewOnlyItem, DarkItem, ZoomSeparator, ZoomInItem, ZoomOutItem, ResetZoomItem });
        ViewMenu.Name = "ViewMenu";
        ViewMenu.Text = "&View";
        //
        // LineNumbersItem
        //
        LineNumbersItem.Checked = true;
        LineNumbersItem.CheckState = CheckState.Checked;
        LineNumbersItem.Name = "LineNumbersItem";
        LineNumbersItem.Text = "&Line numbers";
        LineNumbersItem.Click += LineNumbersItem_Click;
        //
        // WordWrapItem
        //
        WordWrapItem.Checked = true;
        WordWrapItem.CheckState = CheckState.Checked;
        WordWrapItem.Name = "WordWrapItem";
        WordWrapItem.ShortcutKeyDisplayString = "Alt+Z";
        WordWrapItem.Text = "&Word wrap";
        WordWrapItem.Click += WordWrapItem_Click;
        //
        // PreviewItem
        //
        PreviewItem.Name = "PreviewItem";
        PreviewItem.ShortcutKeyDisplayString = "Ctrl+P";
        PreviewItem.Text = "&Preview";
        PreviewItem.Click += PreviewItem_Click;
        //
        // PreviewOnlyItem
        //
        PreviewOnlyItem.Name = "PreviewOnlyItem";
        PreviewOnlyItem.ShortcutKeyDisplayString = "Ctrl+Shift+P";
        PreviewOnlyItem.Text = "Preview &only";
        PreviewOnlyItem.Click += PreviewOnlyItem_Click;
        //
        // DarkItem
        //
        DarkItem.Name = "DarkItem";
        DarkItem.Text = "&Dark colors";
        DarkItem.Click += ThemeButton_Click;
        //
        // ZoomSeparator
        //
        ZoomSeparator.Name = "ZoomSeparator";
        //
        // ZoomInItem
        //
        ZoomInItem.Name = "ZoomInItem";
        ZoomInItem.ShortcutKeyDisplayString = "Ctrl++";
        ZoomInItem.Text = "Zoom &in";
        ZoomInItem.Click += ZoomInItem_Click;
        //
        // ZoomOutItem
        //
        ZoomOutItem.Name = "ZoomOutItem";
        ZoomOutItem.ShortcutKeyDisplayString = "Ctrl+-";
        ZoomOutItem.Text = "Zoom &out";
        ZoomOutItem.Click += ZoomOutItem_Click;
        //
        // ResetZoomItem
        //
        ResetZoomItem.Enabled = false;
        ResetZoomItem.Name = "ResetZoomItem";
        ResetZoomItem.Text = "&Reset zoom (100%)";
        ResetZoomItem.Click += ResetZoomItem_Click;
        //
        // HelpMenu
        //
        HelpMenu.DisplayStyle = ToolStripItemDisplayStyle.Text;
        HelpMenu.DropDownItems.AddRange(new ToolStripItem[] { MarkdownHelpItem, CodeBlocksHelpItem, NotesHelpItem });
        HelpMenu.Name = "HelpMenu";
        HelpMenu.Text = "&Help";
        //
        // MarkdownHelpItem
        //
        MarkdownHelpItem.Name = "MarkdownHelpItem";
        MarkdownHelpItem.Text = "&Markdown in notes";
        MarkdownHelpItem.Click += MarkdownHelpItem_Click;
        //
        // CodeBlocksHelpItem
        //
        CodeBlocksHelpItem.Name = "CodeBlocksHelpItem";
        CodeBlocksHelpItem.Text = "&Code blocks";
        CodeBlocksHelpItem.Click += CodeBlocksHelpItem_Click;
        //
        // NotesHelpItem
        //
        NotesHelpItem.Name = "NotesHelpItem";
        NotesHelpItem.ShortcutKeyDisplayString = "F1";
        NotesHelpItem.Text = "&Notes guide";
        NotesHelpItem.Click += NotesHelpItem_Click;
        //
        // ThemeButton
        //
        ThemeButton.Alignment = ToolStripItemAlignment.Right;
        ThemeButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ThemeButton.Name = "ThemeButton";
        ThemeButton.Text = "&Dark";
        ThemeButton.Click += ThemeButton_Click;
        //
        // TabStrip
        //
        TabStrip.GripStyle = ToolStripGripStyle.Hidden;
        TabStrip.Location = new Point(0, 25);
        TabStrip.Name = "TabStrip";
        TabStrip.Size = new Size(900, 25);
        TabStrip.TabIndex = 1;
        TabStrip.MouseMove += TabStrip_MouseMove;
        TabStrip.MouseUp += TabStrip_MouseUp;
        //
        // FindBar
        //
        FindBar.GripStyle = ToolStripGripStyle.Hidden;
        FindBar.Items.AddRange(new ToolStripItem[] { FindLabel, FindBox, FindPreviousButton, FindNextButton, MatchCaseButton, FindStatusLabel, FindCloseButton });
        FindBar.Location = new Point(0, 50);
        FindBar.Name = "FindBar";
        FindBar.Size = new Size(900, 25);
        FindBar.TabIndex = 2;
        FindBar.Visible = false;
        //
        // FindLabel
        //
        FindLabel.Name = "FindLabel";
        FindLabel.Text = "Find:";
        //
        // FindBox
        //
        FindBox.Name = "FindBox";
        FindBox.Size = new Size(250, 25);
        FindBox.ToolTipText = "Enter for the next match, Shift+Enter for the one before, Esc to close";
        FindBox.KeyDown += FindBox_KeyDown;
        FindBox.TextChanged += FindBox_TextChanged;
        //
        // FindPreviousButton
        //
        FindPreviousButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FindPreviousButton.Name = "FindPreviousButton";
        FindPreviousButton.Text = "Previous";
        FindPreviousButton.ToolTipText = "The match before (Shift+F3)";
        FindPreviousButton.Click += FindPreviousButton_Click;
        //
        // FindNextButton
        //
        FindNextButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FindNextButton.Name = "FindNextButton";
        FindNextButton.Text = "Next";
        FindNextButton.ToolTipText = "The next match (F3)";
        FindNextButton.Click += FindNextButton_Click;
        //
        // MatchCaseButton
        //
        MatchCaseButton.CheckOnClick = true;
        MatchCaseButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        MatchCaseButton.Name = "MatchCaseButton";
        MatchCaseButton.Text = "Aa";
        MatchCaseButton.ToolTipText = "Match case";
        MatchCaseButton.Click += MatchCaseButton_Click;
        //
        // FindStatusLabel
        //
        FindStatusLabel.Name = "FindStatusLabel";
        //
        // FindCloseButton
        //
        FindCloseButton.Alignment = ToolStripItemAlignment.Right;
        FindCloseButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FindCloseButton.Name = "FindCloseButton";
        FindCloseButton.Text = "✕";
        FindCloseButton.ToolTipText = "Close (Esc)";
        FindCloseButton.Click += FindCloseButton_Click;
        //
        // EditorPanel
        //
        EditorPanel.BackColor = SystemColors.Window;
        EditorPanel.Controls.Add(Gutter);
        EditorPanel.Dock = DockStyle.Fill;
        EditorPanel.Font = new Font("Segoe UI", 11F);
        EditorPanel.Location = new Point(0, 75);
        EditorPanel.Name = "EditorPanel";
        EditorPanel.Padding = new Padding(8, 6, 0, 0);
        EditorPanel.Size = new Size(900, 503);
        EditorPanel.TabIndex = 3;
        //
        // Gutter
        //
        Gutter.Dock = DockStyle.Left;
        Gutter.Location = new Point(8, 6);
        Gutter.Name = "Gutter";
        Gutter.Size = new Size(40, 497);
        Gutter.TabIndex = 0;
        //
        // PreviewSplitter
        //
        PreviewSplitter.Dock = DockStyle.Right;
        PreviewSplitter.Location = new Point(476, 75);
        PreviewSplitter.Name = "PreviewSplitter";
        PreviewSplitter.Size = new Size(4, 300);
        PreviewSplitter.TabStop = false;
        PreviewSplitter.Visible = false;
        //
        // PreviewPanel
        //
        PreviewPanel.BackColor = SystemColors.Window;
        PreviewPanel.Controls.Add(PreviewBox);
        PreviewPanel.Dock = DockStyle.Right;
        PreviewPanel.Location = new Point(480, 75);
        PreviewPanel.Name = "PreviewPanel";
        PreviewPanel.Padding = new Padding(12, 8, 0, 0);
        PreviewPanel.Size = new Size(420, 300);
        PreviewPanel.TabIndex = 6;
        PreviewPanel.Visible = false;
        //
        // PreviewBox
        //
        PreviewBox.Dock = DockStyle.Fill;
        PreviewBox.Location = new Point(12, 8);
        PreviewBox.Name = "PreviewBox";
        PreviewBox.Size = new Size(408, 292);
        PreviewBox.TabIndex = 0;
        PreviewBox.Text = "";
        PreviewBox.PageLinkClicked += PreviewBox_PageLinkClicked;
        PreviewBox.ZoomWheeled += Editor_ZoomWheeled;
        //
        // SearchSplitter
        //
        SearchSplitter.Dock = DockStyle.Bottom;
        SearchSplitter.Location = new Point(0, 375);
        SearchSplitter.Name = "SearchSplitter";
        SearchSplitter.Size = new Size(900, 4);
        SearchSplitter.TabStop = false;
        SearchSplitter.Visible = false;
        //
        // SearchPanel
        //
        SearchPanel.Controls.Add(SearchList);
        SearchPanel.Controls.Add(SearchTools);
        SearchPanel.Dock = DockStyle.Bottom;
        SearchPanel.Location = new Point(0, 379);
        SearchPanel.Name = "SearchPanel";
        SearchPanel.Size = new Size(900, 199);
        SearchPanel.TabIndex = 4;
        SearchPanel.Visible = false;
        //
        // SearchList
        //
        SearchList.BorderStyle = BorderStyle.None;
        SearchList.Columns.AddRange(new ColumnHeader[] { NoteColumn, LineColumn, TextColumn });
        SearchList.Dock = DockStyle.Fill;
        SearchList.FullRowSelect = true;
        SearchList.Location = new Point(0, 25);
        SearchList.MultiSelect = false;
        SearchList.Name = "SearchList";
        SearchList.OwnerDraw = true;
        SearchList.Size = new Size(900, 174);
        SearchList.TabIndex = 1;
        SearchList.UseCompatibleStateImageBehavior = false;
        SearchList.View = View.Details;
        SearchList.KeyDown += SearchList_KeyDown;
        SearchList.DrawColumnHeader += SearchList_DrawColumnHeader;
        SearchList.ClientSizeChanged += SearchList_ClientSizeChanged;
        SearchList.ColumnWidthChanged += SearchList_ColumnWidthChanged;
        SearchList.DrawItem += SearchList_DrawItem;
        SearchList.DrawSubItem += SearchList_DrawSubItem;
        SearchList.MouseClick += SearchList_MouseClick;
        //
        // NoteColumn
        //
        NoteColumn.Text = "Note";
        NoteColumn.Width = 160;
        //
        // LineColumn
        //
        LineColumn.Text = "Line";
        LineColumn.TextAlign = HorizontalAlignment.Right;
        LineColumn.Width = 50;
        //
        // TextColumn
        //
        TextColumn.Text = "Text";
        TextColumn.Width = 660;
        //
        // SearchTools
        //
        SearchTools.GripStyle = ToolStripGripStyle.Hidden;
        SearchTools.Items.AddRange(new ToolStripItem[] { SearchLabel, SearchBox, SearchMatchCaseButton, SearchStatusLabel, SearchCloseButton });
        SearchTools.Location = new Point(0, 0);
        SearchTools.Name = "SearchTools";
        SearchTools.Size = new Size(900, 25);
        SearchTools.TabIndex = 0;
        //
        // SearchLabel
        //
        SearchLabel.Name = "SearchLabel";
        SearchLabel.Text = "Search all notes:";
        //
        // SearchBox
        //
        SearchBox.Name = "SearchBox";
        SearchBox.Size = new Size(250, 25);
        SearchBox.ToolTipText = "Down to go to the results; Enter on one, or a click, opens its note there";
        SearchBox.KeyDown += SearchBox_KeyDown;
        SearchBox.TextChanged += SearchBox_TextChanged;
        //
        // SearchMatchCaseButton
        //
        SearchMatchCaseButton.CheckOnClick = true;
        SearchMatchCaseButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SearchMatchCaseButton.Name = "SearchMatchCaseButton";
        SearchMatchCaseButton.Text = "Aa";
        SearchMatchCaseButton.ToolTipText = "Match case";
        SearchMatchCaseButton.Click += SearchMatchCaseButton_Click;
        //
        // SearchStatusLabel
        //
        SearchStatusLabel.Name = "SearchStatusLabel";
        //
        // SearchCloseButton
        //
        SearchCloseButton.Alignment = ToolStripItemAlignment.Right;
        SearchCloseButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SearchCloseButton.Name = "SearchCloseButton";
        SearchCloseButton.Text = "✕";
        SearchCloseButton.ToolTipText = "Close (Esc)";
        SearchCloseButton.Click += SearchCloseButton_Click;
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel });
        StatusBar.Location = new Point(0, 578);
        StatusBar.Name = "StatusBar";
        StatusBar.Size = new Size(900, 22);
        StatusBar.TabIndex = 5;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // AutosaveTimer
        //
        AutosaveTimer.Enabled = true;
        AutosaveTimer.Interval = 1000;
        AutosaveTimer.Tick += AutosaveTimer_Tick;
        //
        // SearchTimer
        //
        SearchTimer.Interval = 300;
        SearchTimer.Tick += SearchTimer_Tick;
        //
        // PreviewTimer
        //
        PreviewTimer.Interval = 250;
        PreviewTimer.Tick += PreviewTimer_Tick;
        //
        // NotesForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 600);
        Controls.Add(EditorPanel);
        Controls.Add(PreviewSplitter);
        Controls.Add(PreviewPanel);
        Controls.Add(SearchSplitter);
        Controls.Add(SearchPanel);
        Controls.Add(StatusBar);
        Controls.Add(FindBar);
        Controls.Add(TabStrip);
        Controls.Add(Tools);
        MinimumSize = new Size(400, 300);
        Name = "NotesForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Notes";
        Activated += NotesForm_Activated;
        FormClosing += NotesForm_FormClosing;
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        FindBar.ResumeLayout(false);
        FindBar.PerformLayout();
        SearchTools.ResumeLayout(false);
        SearchTools.PerformLayout();
        PreviewPanel.ResumeLayout(false);
        EditorPanel.ResumeLayout(false);
        SearchPanel.ResumeLayout(false);
        SearchPanel.PerformLayout();
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton NewButton;
    private ToolStripButton OpenButton;
    private ToolStripButton RenameButton;
    private ToolStripButton CloseTabButton;
    private ToolStripDropDownButton ExportMenu;
    private ToolStripMenuItem ExportHtmlItem;
    private ToolStripMenuItem ExportPdfItem;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripButton FindButton;
    private ToolStripButton SearchButton;
    private ToolStripButton ThemeButton;
    private ToolStrip TabStrip;
    private ToolStrip FindBar;
    private ToolStripLabel FindLabel;
    private ToolStripTextBox FindBox;
    private ToolStripButton FindPreviousButton;
    private ToolStripButton FindNextButton;
    private ToolStripButton MatchCaseButton;
    private ToolStripLabel FindStatusLabel;
    private ToolStripButton FindCloseButton;
    private Panel EditorPanel;
    private NoteLineGutter Gutter;
    private ToolStripDropDownButton ViewMenu;
    private ToolStripMenuItem LineNumbersItem;
    private ToolStripMenuItem WordWrapItem;
    private ToolStripMenuItem PreviewItem;
    private ToolStripMenuItem PreviewOnlyItem;
    private ToolStripMenuItem DarkItem;
    private ToolStripDropDownButton EmojiMenu;
    private ToolStripLabel RecentEmojisLabel;
    private Snipping.EmojiPaletteControl RecentEmojis;
    private ToolStripControlHost RecentEmojisHost;
    private ToolStripSeparator RecentEmojisSeparator;
    private ToolStripDropDownButton CodeBlockMenu;
    private ToolStripSeparator InsertSeparator;
    private ToolStripSeparator ZoomSeparator;
    private ToolStripMenuItem ZoomInItem;
    private ToolStripMenuItem ZoomOutItem;
    private ToolStripMenuItem ResetZoomItem;
    private ToolStripDropDownButton HelpMenu;
    private ToolStripMenuItem MarkdownHelpItem;
    private ToolStripMenuItem CodeBlocksHelpItem;
    private ToolStripMenuItem NotesHelpItem;
    private Splitter PreviewSplitter;
    private Panel PreviewPanel;
    private Help.MarkdownPreviewControl PreviewBox;
    private Splitter SearchSplitter;
    private Panel SearchPanel;
    private ListView SearchList;
    private ColumnHeader NoteColumn;
    private ColumnHeader LineColumn;
    private ColumnHeader TextColumn;
    private ToolStrip SearchTools;
    private ToolStripLabel SearchLabel;
    private ToolStripTextBox SearchBox;
    private ToolStripButton SearchMatchCaseButton;
    private ToolStripLabel SearchStatusLabel;
    private ToolStripButton SearchCloseButton;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
    private System.Windows.Forms.Timer AutosaveTimer;
    private System.Windows.Forms.Timer SearchTimer;
    private System.Windows.Forms.Timer PreviewTimer;
}
