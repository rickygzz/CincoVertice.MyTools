namespace CincoVertice.MyTools.Ui.Win.Keyboard;

partial class KeyboardForm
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
        Tools = new ToolStrip();
        HotkeysButton = new ToolStripButton();
        CharactersButton = new ToolStripButton();
        ToolsSeparator = new ToolStripSeparator();
        HeldLabel = new ToolStripLabel();
        CtrlButton = new ToolStripButton();
        AltButton = new ToolStripButton();
        ShiftButton = new ToolStripButton();
        WinButton = new ToolStripButton();
        LayoutLabel = new ToolStripLabel();
        KeyboardView = new KeyboardControl();
        DetailsBox = new TextBox();
        Tools.SuspendLayout();
        SuspendLayout();
        //
        // Tools
        //
        Tools.GripStyle = ToolStripGripStyle.Hidden;
        Tools.Items.AddRange(new ToolStripItem[] { HotkeysButton, CharactersButton, ToolsSeparator, HeldLabel, CtrlButton, AltButton, ShiftButton, WinButton, LayoutLabel });
        Tools.Location = new Point(0, 0);
        Tools.Name = "Tools";
        Tools.Size = new Size(1100, 25);
        Tools.TabIndex = 0;
        //
        // HotkeysButton
        //
        HotkeysButton.Checked = true;
        HotkeysButton.CheckState = CheckState.Checked;
        HotkeysButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        HotkeysButton.Name = "HotkeysButton";
        HotkeysButton.Text = "&Hotkeys";
        HotkeysButton.ToolTipText = "The My Tools actions on each key, with the keys held chosen on the right";
        HotkeysButton.Click += HotkeysButton_Click;
        //
        // CharactersButton
        //
        CharactersButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CharactersButton.Name = "CharactersButton";
        CharactersButton.Text = "&Characters";
        CharactersButton.ToolTipText = "What each key types in your keyboard layout: alone, with Shift, with AltGr";
        CharactersButton.Click += CharactersButton_Click;
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // HeldLabel
        //
        HeldLabel.Name = "HeldLabel";
        HeldLabel.Text = "Held:";
        //
        // CtrlButton
        //
        CtrlButton.CheckOnClick = true;
        CtrlButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        CtrlButton.Name = "CtrlButton";
        CtrlButton.Text = "Ctrl";
        CtrlButton.ToolTipText = "Hotkeys with Ctrl held";
        CtrlButton.Click += ModifierButton_Click;
        //
        // AltButton
        //
        AltButton.CheckOnClick = true;
        AltButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        AltButton.Name = "AltButton";
        AltButton.Text = "Alt";
        AltButton.ToolTipText = "Hotkeys with Alt held";
        AltButton.Click += ModifierButton_Click;
        //
        // ShiftButton
        //
        ShiftButton.CheckOnClick = true;
        ShiftButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ShiftButton.Name = "ShiftButton";
        ShiftButton.Text = "Shift";
        ShiftButton.ToolTipText = "Hotkeys with Shift held";
        ShiftButton.Click += ModifierButton_Click;
        //
        // WinButton
        //
        WinButton.CheckOnClick = true;
        WinButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        WinButton.Name = "WinButton";
        WinButton.Text = "Win";
        WinButton.ToolTipText = "Hotkeys with the Windows key held";
        WinButton.Click += ModifierButton_Click;
        //
        // LayoutLabel
        //
        LayoutLabel.Alignment = ToolStripItemAlignment.Right;
        LayoutLabel.Name = "LayoutLabel";
        LayoutLabel.ToolTipText = "The keyboard layout this window types with; switch it with Win+Space";
        //
        // KeyboardView
        //
        KeyboardView.Dock = DockStyle.Fill;
        KeyboardView.Location = new Point(0, 25);
        KeyboardView.Name = "KeyboardView";
        KeyboardView.Size = new Size(1100, 395);
        KeyboardView.TabIndex = 1;
        KeyboardView.KeyClicked += KeyboardView_KeyClicked;
        //
        // DetailsBox
        //
        DetailsBox.Dock = DockStyle.Bottom;
        DetailsBox.Location = new Point(0, 420);
        DetailsBox.Multiline = true;
        DetailsBox.Name = "DetailsBox";
        DetailsBox.ReadOnly = true;
        DetailsBox.ScrollBars = ScrollBars.Vertical;
        DetailsBox.Size = new Size(1100, 80);
        DetailsBox.TabIndex = 2;
        //
        // KeyboardForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1100, 500);
        Controls.Add(KeyboardView);
        Controls.Add(DetailsBox);
        Controls.Add(Tools);
        MinimumSize = new Size(640, 320);
        Name = "KeyboardForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Keyboard";
        Activated += KeyboardForm_Activated;
        InputLanguageChanged += KeyboardForm_InputLanguageChanged;
        Tools.ResumeLayout(false);
        Tools.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolStrip Tools;
    private ToolStripButton HotkeysButton;
    private ToolStripButton CharactersButton;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripLabel HeldLabel;
    private ToolStripButton CtrlButton;
    private ToolStripButton AltButton;
    private ToolStripButton ShiftButton;
    private ToolStripButton WinButton;
    private ToolStripLabel LayoutLabel;
    private KeyboardControl KeyboardView;
    private TextBox DetailsBox;
}
