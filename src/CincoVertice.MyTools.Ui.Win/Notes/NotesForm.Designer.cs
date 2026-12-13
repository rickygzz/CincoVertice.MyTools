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
        TabStrip = new ToolStrip();
        EditorPanel = new Panel();
        StatusBar = new StatusStrip();
        StatusLabel = new ToolStripStatusLabel();
        AutosaveTimer = new System.Windows.Forms.Timer(components);
        Tools.SuspendLayout();
        StatusBar.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { NewButton, OpenButton, RenameButton, CloseTabButton });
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
        // TabStrip
        //
        TabStrip.GripStyle = ToolStripGripStyle.Hidden;
        TabStrip.Location = new Point(0, 25);
        TabStrip.Name = "TabStrip";
        TabStrip.Size = new Size(900, 25);
        TabStrip.TabIndex = 1;
        //
        // EditorPanel
        //
        EditorPanel.BackColor = SystemColors.Window;
        EditorPanel.Dock = DockStyle.Fill;
        EditorPanel.Font = new Font("Segoe UI", 11F);
        EditorPanel.Location = new Point(0, 50);
        EditorPanel.Name = "EditorPanel";
        EditorPanel.Padding = new Padding(8, 6, 0, 0);
        EditorPanel.Size = new Size(900, 528);
        EditorPanel.TabIndex = 2;
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { StatusLabel });
        StatusBar.Location = new Point(0, 578);
        StatusBar.Name = "StatusBar";
        StatusBar.Size = new Size(900, 22);
        StatusBar.TabIndex = 3;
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
        // NotesForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 600);
        Controls.Add(EditorPanel);
        Controls.Add(StatusBar);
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
    private ToolStrip TabStrip;
    private Panel EditorPanel;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel StatusLabel;
    private System.Windows.Forms.Timer AutosaveTimer;
}
