namespace CincoVertice.MyTools.Ui.Win.RegexTester;

partial class RegexTesterForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        if (disposing)
        {
            ResultTabs?.ImageList?.Dispose();
            CopyPatternButton?.Image?.Dispose();
            CopyReplacementButton?.Image?.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        PatternPanel = new TableLayoutPanel();
        ButtonTips = new ToolTip(components);
        CopyPatternButton = new Button();
        CopyReplacementButton = new Button();
        PatternLabel = new Label();
        PatternBox = new TextBox();
        AddButton = new Button();
        ExamplesButton = new Button();
        ReferencePage = new TabPage();
        ReferenceList = new ListView();
        ReferencePatternColumn = new ColumnHeader();
        ReferenceDescriptionColumn = new ColumnHeader();
        ExampleMenu = new ContextMenuStrip(components);
        PieceMenu = new ContextMenuStrip(components);
        OptionsPanel = new FlowLayoutPanel();
        IgnoreCaseCheckBox = new CheckBox();
        MultilineCheckBox = new CheckBox();
        DotAllCheckBox = new CheckBox();
        VsCodeCheckBox = new CheckBox();
        MainSplit = new SplitContainer();
        SampleBox = new CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl();
        TextLabel = new Label();
        MatchesList = new ListView();
        NameColumn = new ColumnHeader();
        ValueColumn = new ColumnHeader();
        PlaceColumn = new ColumnHeader();
        MatchesLabel = new Label();
        ResultTabs = new TabControl();
        MatchesPage = new TabPage();
        ResultPage = new TabPage();
        ResultPanel = new TableLayoutPanel();
        WordsPage = new TabPage();
        WordsBox = new RichTextBox();
        ReplaceLabel = new Label();
        ReplacementBox = new TextBox();
        ResultLabel = new Label();
        CopyResultButton = new Button();
        ResultBox = new CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        InputTimer = new System.Windows.Forms.Timer(components);
        PatternPanel.SuspendLayout();
        OptionsPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)MainSplit).BeginInit();
        MainSplit.Panel1.SuspendLayout();
        MainSplit.Panel2.SuspendLayout();
        MainSplit.SuspendLayout();
        ResultTabs.SuspendLayout();
        MatchesPage.SuspendLayout();
        ResultPage.SuspendLayout();
        ResultPanel.SuspendLayout();
        WordsPage.SuspendLayout();
        ReferencePage.SuspendLayout();
        StatusBar.SuspendLayout();
        SuspendLayout();
        //
        // PatternPanel
        //
        PatternPanel.ColumnCount = 5;
        PatternPanel.ColumnStyles.Add(new ColumnStyle());
        PatternPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        PatternPanel.ColumnStyles.Add(new ColumnStyle());
        PatternPanel.ColumnStyles.Add(new ColumnStyle());
        PatternPanel.ColumnStyles.Add(new ColumnStyle());
        PatternPanel.Controls.Add(PatternLabel, 0, 0);
        PatternPanel.Controls.Add(PatternBox, 1, 0);
        PatternPanel.Controls.Add(CopyPatternButton, 2, 0);
        PatternPanel.Controls.Add(AddButton, 3, 0);
        PatternPanel.Controls.Add(ExamplesButton, 4, 0);
        PatternPanel.Controls.Add(OptionsPanel, 1, 1);
        PatternPanel.SetColumnSpan(OptionsPanel, 4);
        PatternPanel.Controls.Add(ReplaceLabel, 0, 2);
        PatternPanel.Controls.Add(ReplacementBox, 1, 2);
        PatternPanel.Controls.Add(CopyReplacementButton, 2, 2);
        PatternPanel.Dock = DockStyle.Top;
        PatternPanel.Name = "PatternPanel";
        PatternPanel.Padding = new Padding(6, 6, 6, 0);
        PatternPanel.RowCount = 3;
        PatternPanel.RowStyles.Add(new RowStyle());
        PatternPanel.RowStyles.Add(new RowStyle());
        PatternPanel.RowStyles.Add(new RowStyle());
        PatternPanel.Size = new Size(900, 98);
        PatternPanel.TabIndex = 0;
        //
        // PatternLabel
        //
        PatternLabel.Anchor = AnchorStyles.Left;
        PatternLabel.AutoSize = true;
        PatternLabel.Name = "PatternLabel";
        PatternLabel.TabIndex = 0;
        PatternLabel.Text = "&Pattern";
        //
        // PatternBox
        //
        PatternBox.Dock = DockStyle.Fill;
        PatternBox.Font = new Font("Consolas", 11F);
        PatternBox.Name = "PatternBox";
        PatternBox.PlaceholderText = "A .NET regular expression, as (\\w+)@(\\w+)\\.com";
        PatternBox.TabIndex = 1;
        PatternBox.TextChanged += Input_Changed;
        //
        // CopyPatternButton
        //
        CopyPatternButton.AccessibleName = "Copy the pattern";
        CopyPatternButton.Anchor = AnchorStyles.Left;
        CopyPatternButton.Enabled = false;
        CopyPatternButton.FlatAppearance.BorderSize = 0;
        CopyPatternButton.FlatStyle = FlatStyle.Flat;
        CopyPatternButton.Name = "CopyPatternButton";
        CopyPatternButton.Size = new Size(28, 26);
        CopyPatternButton.TabIndex = 2;
        CopyPatternButton.UseVisualStyleBackColor = true;
        CopyPatternButton.Click += CopyPatternButton_Click;
        ButtonTips.SetToolTip(CopyPatternButton, "Copy the pattern");
        //
        // AddButton
        //
        AddButton.Anchor = AnchorStyles.Left;
        AddButton.AutoSize = true;
        AddButton.Name = "AddButton";
        AddButton.TabIndex = 3;
        AddButton.Text = "&Add ▾";
        AddButton.UseVisualStyleBackColor = true;
        AddButton.Click += AddButton_Click;
        //
        // PieceMenu
        //
        PieceMenu.Name = "PieceMenu";
        PieceMenu.ShowItemToolTips = true;
        PieceMenu.Opening += PieceMenu_Opening;
        //
        // ExamplesButton
        //
        ExamplesButton.Anchor = AnchorStyles.Left;
        ExamplesButton.AutoSize = true;
        ExamplesButton.Name = "ExamplesButton";
        ExamplesButton.TabIndex = 4;
        ExamplesButton.Text = "&Examples ▾";
        ExamplesButton.UseVisualStyleBackColor = true;
        ExamplesButton.Click += ExamplesButton_Click;
        //
        // ExampleMenu
        //
        ExampleMenu.Name = "ExampleMenu";
        ExampleMenu.ShowItemToolTips = true;
        //
        // ReferencePage
        //
        ReferencePage.Controls.Add(ReferenceList);
        ReferencePage.Name = "ReferencePage";
        ReferencePage.TabIndex = 3;
        ReferencePage.Text = "Quick reference";
        ReferencePage.UseVisualStyleBackColor = true;
        //
        // ReferenceList
        //
        ReferenceList.Columns.AddRange(new ColumnHeader[] { ReferencePatternColumn, ReferenceDescriptionColumn });
        ReferenceList.BorderStyle = BorderStyle.None;
        ReferenceList.Dock = DockStyle.Fill;
        ReferenceList.FullRowSelect = true;
        ReferenceList.HeaderStyle = ColumnHeaderStyle.None;
        ReferenceList.MultiSelect = false;
        ReferenceList.ShowItemToolTips = true;
        ReferenceList.Name = "ReferenceList";
        ReferenceList.TabIndex = 0;
        ReferenceList.UseCompatibleStateImageBehavior = false;
        ReferenceList.View = View.Details;
        ReferenceList.Resize += ReferenceList_Resize;
        //
        // ReferencePatternColumn
        //
        ReferencePatternColumn.Text = "Pattern";
        ReferencePatternColumn.Width = 110;
        //
        // ReferenceDescriptionColumn
        //
        ReferenceDescriptionColumn.Text = "Description";
        ReferenceDescriptionColumn.Width = 245;
        //
        // OptionsPanel
        //
        OptionsPanel.AutoSize = true;
        OptionsPanel.Controls.Add(IgnoreCaseCheckBox);
        OptionsPanel.Controls.Add(MultilineCheckBox);
        OptionsPanel.Controls.Add(DotAllCheckBox);
        OptionsPanel.Controls.Add(VsCodeCheckBox);
        OptionsPanel.Dock = DockStyle.Fill;
        OptionsPanel.Name = "OptionsPanel";
        OptionsPanel.TabIndex = 5;
        //
        // IgnoreCaseCheckBox
        //
        IgnoreCaseCheckBox.AutoSize = true;
        IgnoreCaseCheckBox.Name = "IgnoreCaseCheckBox";
        IgnoreCaseCheckBox.TabIndex = 0;
        IgnoreCaseCheckBox.Text = "&Ignore case";
        IgnoreCaseCheckBox.CheckedChanged += Input_Changed;
        //
        // MultilineCheckBox
        //
        MultilineCheckBox.AutoSize = true;
        MultilineCheckBox.Name = "MultilineCheckBox";
        MultilineCheckBox.TabIndex = 1;
        MultilineCheckBox.Text = "^ and $ at each &line";
        MultilineCheckBox.CheckedChanged += Input_Changed;
        //
        // DotAllCheckBox
        //
        DotAllCheckBox.AutoSize = true;
        DotAllCheckBox.Name = "DotAllCheckBox";
        DotAllCheckBox.TabIndex = 2;
        DotAllCheckBox.Text = ". matches &new lines too";
        DotAllCheckBox.CheckedChanged += Input_Changed;
        //
        // VsCodeCheckBox
        //
        VsCodeCheckBox.AutoSize = true;
        VsCodeCheckBox.Margin = new Padding(24, 3, 3, 3);
        VsCodeCheckBox.Name = "VsCodeCheckBox";
        VsCodeCheckBox.TabIndex = 3;
        VsCodeCheckBox.Text = "Check for &VS Code";
        VsCodeCheckBox.CheckedChanged += Input_Changed;
        ButtonTips.SetToolTip(VsCodeCheckBox, "Tell what VS Code's search and find would refuse, or do another way");
        //
        // MainSplit
        //
        MainSplit.Dock = DockStyle.Fill;
        MainSplit.Name = "MainSplit";
        MainSplit.Panel1.Controls.Add(SampleBox);
        MainSplit.Panel1.Controls.Add(TextLabel);
        MainSplit.Panel2.Controls.Add(ResultTabs);
        MainSplit.Size = new Size(900, 500);
        MainSplit.SplitterDistance = 520;
        MainSplit.TabIndex = 1;
        MainSplit.SplitterMoving += MainSplit_SplitterMoving;
        MainSplit.SplitterMoved += MainSplit_SplitterMoved;
        //
        // SampleBox
        //
        SampleBox.BorderStyle = BorderStyle.None;
        SampleBox.Dock = DockStyle.Fill;
        SampleBox.HideSelection = false;
        SampleBox.Name = "SampleBox";
        SampleBox.TabIndex = 1;
        SampleBox.Text = "";
        SampleBox.TextChanged += Input_Changed;
        //
        // TextLabel
        //
        TextLabel.AutoSize = true;
        TextLabel.Dock = DockStyle.Top;
        TextLabel.Name = "TextLabel";
        TextLabel.Padding = new Padding(3, 6, 0, 3);
        TextLabel.TabIndex = 0;
        TextLabel.Text = "&Text to try it on: each match colored, every other one in another color, its groups over it";
        //
        // MatchesList
        //
        MatchesList.Columns.AddRange(new ColumnHeader[] { NameColumn, ValueColumn, PlaceColumn });
        MatchesList.Dock = DockStyle.Fill;
        MatchesList.FullRowSelect = true;
        MatchesList.HideSelection = false;
        MatchesList.MultiSelect = false;
        MatchesList.Name = "MatchesList";
        MatchesList.TabIndex = 1;
        MatchesList.UseCompatibleStateImageBehavior = false;
        MatchesList.View = View.Details;
        MatchesList.SelectedIndexChanged += MatchesList_SelectedIndexChanged;
        //
        // NameColumn
        //
        NameColumn.Text = "Match or group";
        NameColumn.Width = 110;
        //
        // ValueColumn
        //
        ValueColumn.Text = "Value";
        ValueColumn.Width = 150;
        //
        // PlaceColumn
        //
        PlaceColumn.Text = "Where";
        PlaceColumn.Width = 100;
        //
        // MatchesLabel
        //
        MatchesLabel.AutoSize = true;
        MatchesLabel.Dock = DockStyle.Top;
        MatchesLabel.Name = "MatchesLabel";
        MatchesLabel.Padding = new Padding(3, 6, 0, 3);
        MatchesLabel.TabIndex = 0;
        MatchesLabel.Text = "&Matches: choose one to select it in the text";
        //
        // ResultTabs
        //
        ResultTabs.Controls.Add(MatchesPage);
        ResultTabs.Controls.Add(ResultPage);
        ResultTabs.Controls.Add(WordsPage);
        ResultTabs.Controls.Add(ReferencePage);
        ResultTabs.Dock = DockStyle.Fill;
        ResultTabs.Name = "ResultTabs";
        ResultTabs.SelectedIndex = 0;
        ResultTabs.TabIndex = 0;
        //
        // MatchesPage
        //
        MatchesPage.Controls.Add(MatchesList);
        MatchesPage.Controls.Add(MatchesLabel);
        MatchesPage.Name = "MatchesPage";
        MatchesPage.TabIndex = 0;
        MatchesPage.Text = "Matches";
        MatchesPage.UseVisualStyleBackColor = true;
        //
        // ResultPage
        //
        ResultPage.Controls.Add(ResultBox);
        ResultPage.Controls.Add(ResultPanel);
        ResultPage.Name = "ResultPage";
        ResultPage.TabIndex = 1;
        ResultPage.Text = "Result";
        ResultPage.UseVisualStyleBackColor = true;
        //
        // WordsPage
        //
        WordsPage.Controls.Add(WordsBox);
        WordsPage.Name = "WordsPage";
        WordsPage.TabIndex = 2;
        WordsPage.Text = "In words";
        WordsPage.UseVisualStyleBackColor = true;
        //
        // WordsBox
        //
        WordsBox.BackColor = SystemColors.Window;
        WordsBox.BorderStyle = BorderStyle.None;
        WordsBox.DetectUrls = false;
        WordsBox.Dock = DockStyle.Fill;
        WordsBox.Font = new Font("Segoe UI", 10F);
        WordsBox.Name = "WordsBox";
        WordsBox.ReadOnly = true;
        WordsBox.ScrollBars = RichTextBoxScrollBars.Vertical;
        WordsBox.TabIndex = 0;
        WordsBox.Text = "";
        WordsBox.MouseClick += WordsBox_MouseClick;
        //
        // ResultPanel
        //
        ResultPanel.AutoSize = true;
        ResultPanel.ColumnCount = 2;
        ResultPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        ResultPanel.ColumnStyles.Add(new ColumnStyle());
        ResultPanel.Controls.Add(ResultLabel, 0, 0);
        ResultPanel.Controls.Add(CopyResultButton, 1, 0);
        ResultPanel.Dock = DockStyle.Top;
        ResultPanel.Name = "ResultPanel";
        ResultPanel.RowCount = 1;
        ResultPanel.RowStyles.Add(new RowStyle());
        ResultPanel.Size = new Size(368, 31);
        ResultPanel.TabIndex = 0;
        //
        // ReplaceLabel
        //
        ReplaceLabel.Anchor = AnchorStyles.Left;
        ReplaceLabel.AutoSize = true;
        ReplaceLabel.Name = "ReplaceLabel";
        ReplaceLabel.TabIndex = 6;
        ReplaceLabel.Text = "&Replace with";
        //
        // ReplacementBox
        //
        ReplacementBox.Dock = DockStyle.Fill;
        ReplacementBox.Font = new Font("Consolas", 11F);
        ReplacementBox.Name = "ReplacementBox";
        ReplacementBox.PlaceholderText = "What each match becomes: $1 or ${name} for a group, $0 for the whole match";
        ReplacementBox.TabIndex = 7;
        ReplacementBox.TextChanged += Input_Changed;
        //
        // CopyReplacementButton
        //
        CopyReplacementButton.AccessibleName = "Copy the replacement";
        CopyReplacementButton.Anchor = AnchorStyles.Left;
        CopyReplacementButton.Enabled = false;
        CopyReplacementButton.FlatAppearance.BorderSize = 0;
        CopyReplacementButton.FlatStyle = FlatStyle.Flat;
        CopyReplacementButton.Name = "CopyReplacementButton";
        CopyReplacementButton.Size = new Size(28, 26);
        CopyReplacementButton.TabIndex = 8;
        CopyReplacementButton.UseVisualStyleBackColor = true;
        CopyReplacementButton.Click += CopyReplacementButton_Click;
        ButtonTips.SetToolTip(CopyReplacementButton, "Copy the replacement");
        //
        // ResultLabel
        //
        ResultLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        ResultLabel.AutoEllipsis = true;
        ResultLabel.Name = "ResultLabel";
        ResultLabel.Size = new Size(260, 15);
        ResultLabel.TabIndex = 0;
        ResultLabel.Text = "Write what to replace with, above";
        //
        // CopyResultButton
        //
        CopyResultButton.Anchor = AnchorStyles.Right;
        CopyResultButton.AutoSize = true;
        CopyResultButton.Enabled = false;
        CopyResultButton.Name = "CopyResultButton";
        CopyResultButton.TabIndex = 1;
        CopyResultButton.Text = "&Copy result";
        CopyResultButton.UseVisualStyleBackColor = true;
        CopyResultButton.Click += CopyResultButton_Click;
        //
        // ResultBox
        //
        ResultBox.BorderStyle = BorderStyle.None;
        ResultBox.Dock = DockStyle.Fill;
        ResultBox.Name = "ResultBox";
        ResultBox.ReadOnly = true;
        ResultBox.BackColor = SystemColors.Window;
        ResultBox.TabIndex = 1;
        ResultBox.Text = "";
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel });
        StatusBar.Name = "StatusBar";
        StatusBar.TabIndex = 3;
        //
        // StatusLabel
        //
        StatusLabel.Name = "StatusLabel";
        StatusLabel.Spring = true;
        StatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // InputTimer
        //
        InputTimer.Interval = 250;
        InputTimer.Tick += InputTimer_Tick;
        //
        // RegexTesterForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 620);
        Controls.Add(MainSplit);
        Controls.Add(PatternPanel);
        Controls.Add(StatusBar);
        MinimumSize = new Size(600, 400);
        Name = "RegexTesterForm";
        Text = "Regex tester";
        FormClosing += RegexTesterForm_FormClosing;
        ResizeEnd += RegexTesterForm_ResizeEnd;
        PatternPanel.ResumeLayout(false);
        PatternPanel.PerformLayout();
        OptionsPanel.ResumeLayout(false);
        OptionsPanel.PerformLayout();
        MainSplit.Panel1.ResumeLayout(false);
        MainSplit.Panel1.PerformLayout();
        MainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)MainSplit).EndInit();
        MainSplit.ResumeLayout(false);
        ResultTabs.ResumeLayout(false);
        MatchesPage.ResumeLayout(false);
        MatchesPage.PerformLayout();
        ResultPage.ResumeLayout(false);
        ResultPage.PerformLayout();
        WordsPage.ResumeLayout(false);
        ReferencePage.ResumeLayout(false);
        ResultPanel.ResumeLayout(false);
        ResultPanel.PerformLayout();
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel PatternPanel;
    private ToolTip ButtonTips;
    private Button CopyPatternButton;
    private Button CopyReplacementButton;
    private Label PatternLabel;
    private TextBox PatternBox;
    private Button AddButton;
    private ContextMenuStrip PieceMenu;
    private Button ExamplesButton;
    private ContextMenuStrip ExampleMenu;
    private TabPage ReferencePage;
    private ListView ReferenceList;
    private ColumnHeader ReferencePatternColumn;
    private ColumnHeader ReferenceDescriptionColumn;
    private FlowLayoutPanel OptionsPanel;
    private CheckBox IgnoreCaseCheckBox;
    private CheckBox MultilineCheckBox;
    private CheckBox DotAllCheckBox;
    private CheckBox VsCodeCheckBox;
    private SplitContainer MainSplit;
    private CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl SampleBox;
    private Label TextLabel;
    private ListView MatchesList;
    private ColumnHeader NameColumn;
    private ColumnHeader ValueColumn;
    private ColumnHeader PlaceColumn;
    private Label MatchesLabel;
    private TabControl ResultTabs;
    private TabPage MatchesPage;
    private TabPage ResultPage;
    private TableLayoutPanel ResultPanel;
    private TabPage WordsPage;
    private RichTextBox WordsBox;
    private Label ReplaceLabel;
    private TextBox ReplacementBox;
    private Label ResultLabel;
    private Button CopyResultButton;
    private CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl ResultBox;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
    private System.Windows.Forms.Timer InputTimer;
}
