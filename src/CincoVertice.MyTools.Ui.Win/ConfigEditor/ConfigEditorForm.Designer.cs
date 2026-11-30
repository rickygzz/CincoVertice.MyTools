namespace CincoVertice.MyTools.Ui.Win.ConfigEditor;

partial class ConfigEditorForm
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
        ToolStrip = new ToolStrip();
        NewScriptButton = new ToolStripButton();
        SaveButton = new ToolStripButton();
        RefreshButton = new ToolStripButton();
        HotkeysWindowButton = new ToolStripButton();
        ZoomButton = new ToolStripButton();
        ThemeButton = new ToolStripButton();
        MainSplit = new SplitContainer();
        FilesList = new ListBox();
        CodeEditor = new CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl();
        ProblemsList = new ListBox();
        SuggestionsList = new ListBox();
        EditedTimer = new System.Windows.Forms.Timer(components);
        ToolStrip.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)MainSplit).BeginInit();
        MainSplit.Panel1.SuspendLayout();
        MainSplit.Panel2.SuspendLayout();
        MainSplit.SuspendLayout();
        SuspendLayout();
        //
        // ToolStrip
        //
        ToolStrip.GripStyle = ToolStripGripStyle.Hidden;
        ToolStrip.Items.AddRange(
            new ToolStripItem[]
            {
                NewScriptButton, SaveButton, RefreshButton, HotkeysWindowButton, ZoomButton, ThemeButton,
            });
        ToolStrip.Location = new Point(0, 0);
        ToolStrip.Name = "ToolStrip";
        ToolStrip.Size = new Size(884, 25);
        ToolStrip.TabIndex = 1;
        //
        // NewScriptButton
        //
        NewScriptButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        NewScriptButton.Name = "NewScriptButton";
        NewScriptButton.Size = new Size(70, 22);
        NewScriptButton.Text = "New script...";
        NewScriptButton.Click += NewScriptButton_Click;
        //
        // SaveButton
        //
        SaveButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        SaveButton.Name = "SaveButton";
        SaveButton.Size = new Size(35, 22);
        SaveButton.Text = "Save";
        SaveButton.ToolTipText = "Save (Ctrl+S)";
        SaveButton.Click += SaveButton_Click;
        //
        // RefreshButton
        //
        RefreshButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        RefreshButton.Name = "RefreshButton";
        RefreshButton.Size = new Size(50, 22);
        RefreshButton.Text = "Refresh";
        RefreshButton.ToolTipText = "Read the list of files again, as after adding a script elsewhere (F5)";
        RefreshButton.Click += RefreshButton_Click;
        //
        // HotkeysWindowButton
        //
        HotkeysWindowButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        HotkeysWindowButton.Name = "HotkeysWindowButton";
        HotkeysWindowButton.Text = "Hotkeys window...";
        HotkeysWindowButton.ToolTipText = "Assign shortcuts by pressing them, in the hotkeys window";
        HotkeysWindowButton.Visible = false;
        HotkeysWindowButton.Click += HotkeysWindowButton_Click;
        //
        // ZoomButton
        //
        ZoomButton.Alignment = ToolStripItemAlignment.Right;
        ZoomButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ZoomButton.Name = "ZoomButton";
        ZoomButton.Overflow = ToolStripItemOverflow.Never;
        ZoomButton.Text = "100%";
        ZoomButton.ToolTipText = "Ctrl+wheel to zoom. Click, or Ctrl+0, for 100%";
        ZoomButton.Click += ZoomButton_Click;
        //
        // ThemeButton
        //
        ThemeButton.Alignment = ToolStripItemAlignment.Right;
        ThemeButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ThemeButton.Name = "ThemeButton";
        ThemeButton.Overflow = ToolStripItemOverflow.Never;
        ThemeButton.Text = "&Dark";
        ThemeButton.ToolTipText = "Show the editor in dark colors";
        ThemeButton.Click += ThemeButton_Click;
        //
        // MainSplit
        //
        MainSplit.Dock = DockStyle.Fill;
        MainSplit.FixedPanel = FixedPanel.Panel1;
        MainSplit.Location = new Point(0, 25);
        MainSplit.Name = "MainSplit";
        MainSplit.Size = new Size(884, 536);
        MainSplit.SplitterDistance = 190;
        MainSplit.TabIndex = 0;
        //
        // MainSplit.Panel1
        //
        MainSplit.Panel1.Controls.Add(FilesList);
        //
        // MainSplit.Panel2
        //
        MainSplit.Panel2.Controls.Add(CodeEditor);
        MainSplit.Panel2.Controls.Add(ProblemsList);
        //
        // FilesList
        //
        FilesList.BorderStyle = BorderStyle.None;
        FilesList.DisplayMember = "Name";
        FilesList.Dock = DockStyle.Fill;
        FilesList.IntegralHeight = false;
        FilesList.Name = "FilesList";
        FilesList.TabIndex = 0;
        FilesList.SelectedIndexChanged += FilesList_SelectedIndexChanged;
        //
        // CodeEditor
        //
        CodeEditor.BorderStyle = BorderStyle.None;
        CodeEditor.Dock = DockStyle.Fill;
        CodeEditor.Name = "CodeEditor";
        CodeEditor.TabIndex = 0;
        CodeEditor.Text = "";
        CodeEditor.TextChanged += CodeEditor_TextChanged;
        CodeEditor.KeyDown += CodeEditor_KeyDown;
        CodeEditor.KeyPress += CodeEditor_KeyPress;
        CodeEditor.Leave += CodeEditor_Leave;
        CodeEditor.MouseDown += CodeEditor_MouseDown;
        CodeEditor.ZoomChanged += CodeEditor_ZoomChanged;
        //
        // ProblemsList
        //
        ProblemsList.Dock = DockStyle.Bottom;
        ProblemsList.IntegralHeight = false;
        ProblemsList.Name = "ProblemsList";
        ProblemsList.Size = new Size(690, 90);
        ProblemsList.TabIndex = 1;
        ProblemsList.Visible = false;
        ProblemsList.SelectedIndexChanged += ProblemsList_SelectedIndexChanged;
        //
        // SuggestionsList
        //
        SuggestionsList.DrawMode = DrawMode.OwnerDrawFixed;
        SuggestionsList.IntegralHeight = false;
        SuggestionsList.ItemHeight = 20;
        SuggestionsList.Name = "SuggestionsList";
        SuggestionsList.Size = new Size(520, 160);
        SuggestionsList.TabIndex = 2;
        SuggestionsList.TabStop = false;
        SuggestionsList.Visible = false;
        SuggestionsList.DrawItem += SuggestionsList_DrawItem;
        SuggestionsList.MouseClick += SuggestionsList_MouseClick;
        //
        // EditedTimer
        //
        EditedTimer.Interval = 200;
        EditedTimer.Tick += EditedTimer_Tick;
        //
        // ConfigEditorForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(884, 561);
        Controls.Add(SuggestionsList);
        Controls.Add(MainSplit);
        Controls.Add(ToolStrip);
        MinimumSize = new Size(500, 300);
        Name = "ConfigEditorForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Config editor";
        Activated += ConfigEditorForm_Activated;
        Deactivate += ConfigEditorForm_Deactivate;
        FormClosing += ConfigEditorForm_FormClosing;
        ToolStrip.ResumeLayout(false);
        ToolStrip.PerformLayout();
        MainSplit.Panel1.ResumeLayout(false);
        MainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)MainSplit).EndInit();
        MainSplit.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip ToolStrip;
    private ToolStripButton NewScriptButton;
    private ToolStripButton SaveButton;
    private ToolStripButton RefreshButton;
    private ToolStripButton HotkeysWindowButton;
    private ToolStripButton ZoomButton;
    private ToolStripButton ThemeButton;
    private SplitContainer MainSplit;
    private ListBox FilesList;
    private CincoVertice.Common.Ui.Win.Controls.Rtf.CodeTextControl CodeEditor;
    private ListBox ProblemsList;
    private ListBox SuggestionsList;
    private System.Windows.Forms.Timer EditedTimer;
}
