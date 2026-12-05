namespace CincoVertice.MyTools.Ui.Win.Diagramming;

partial class MermaidTextForm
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
        HintLabel = new Label();
        CodeBox = new TextBox();
        BottomPanel = new Panel();
        ProblemLabel = new Label();
        OkButton = new Button();
        CancelDialogButton = new Button();
        TemplatesButton = new Button();
        TemplatesMenu = new ContextMenuStrip(components);
        ApplyButton = new Button();
        BottomPanel.SuspendLayout();
        SuspendLayout();
        //
        // HintLabel
        //
        HintLabel.Dock = DockStyle.Top;
        HintLabel.Location = new Point(0, 0);
        HintLabel.Name = "HintLabel";
        HintLabel.Padding = new Padding(6, 6, 6, 0);
        HintLabel.Size = new Size(684, 44);
        HintLabel.TabIndex = 0;
        HintLabel.Text = "A flowchart: flowchart TD (or LR), then nodes and links, one to a line: "
            + "A[Start] --> B{Choice}, "
            + "B -->|yes| C(Done). Subgraphs: subgraph title ... end. Ctrl+Enter for OK.";
        //
        // CodeBox
        //
        CodeBox.AcceptsReturn = true;
        CodeBox.Dock = DockStyle.Fill;
        CodeBox.Font = new Font("Consolas", 11F);
        CodeBox.Location = new Point(0, 44);
        CodeBox.Multiline = true;
        CodeBox.Name = "CodeBox";
        CodeBox.ScrollBars = ScrollBars.Both;
        CodeBox.Size = new Size(684, 343);
        CodeBox.TabIndex = 1;
        CodeBox.WordWrap = false;
        CodeBox.TextChanged += CodeBox_TextChanged;
        //
        // BottomPanel
        //
        BottomPanel.Controls.Add(ProblemLabel);
        BottomPanel.Controls.Add(OkButton);
        BottomPanel.Controls.Add(CancelDialogButton);
        BottomPanel.Controls.Add(ApplyButton);
        BottomPanel.Controls.Add(TemplatesButton);
        BottomPanel.Dock = DockStyle.Bottom;
        BottomPanel.Location = new Point(0, 387);
        BottomPanel.Name = "BottomPanel";
        BottomPanel.Padding = new Padding(6);
        BottomPanel.Size = new Size(684, 44);
        BottomPanel.TabIndex = 2;
        //
        // ProblemLabel
        //
        ProblemLabel.AutoEllipsis = true;
        ProblemLabel.Dock = DockStyle.Fill;
        ProblemLabel.Location = new Point(6, 6);
        ProblemLabel.Name = "ProblemLabel";
        ProblemLabel.Size = new Size(492, 32);
        ProblemLabel.TabIndex = 0;
        ProblemLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // OkButton
        //
        OkButton.DialogResult = DialogResult.OK;
        OkButton.Dock = DockStyle.Right;
        OkButton.Location = new Point(498, 6);
        OkButton.Name = "OkButton";
        OkButton.Size = new Size(90, 32);
        OkButton.TabIndex = 1;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        //
        // CancelDialogButton
        //
        CancelDialogButton.DialogResult = DialogResult.Cancel;
        CancelDialogButton.Dock = DockStyle.Right;
        CancelDialogButton.Location = new Point(588, 6);
        CancelDialogButton.Name = "CancelDialogButton";
        CancelDialogButton.Size = new Size(90, 32);
        CancelDialogButton.TabIndex = 2;
        CancelDialogButton.Text = "Cancel";
        CancelDialogButton.UseVisualStyleBackColor = true;
        //
        // ApplyButton
        //
        ApplyButton.Dock = DockStyle.Right;
        ApplyButton.Location = new Point(678, 6);
        ApplyButton.Name = "ApplyButton";
        ApplyButton.Size = new Size(90, 32);
        ApplyButton.TabIndex = 4;
        ApplyButton.Text = "&Apply";
        ApplyButton.UseVisualStyleBackColor = true;
        ApplyButton.Click += ApplyButton_Click;
        //
        // TemplatesButton
        //
        TemplatesButton.Dock = DockStyle.Left;
        TemplatesButton.Location = new Point(6, 6);
        TemplatesButton.Name = "TemplatesButton";
        TemplatesButton.Size = new Size(110, 32);
        TemplatesButton.TabIndex = 3;
        TemplatesButton.Text = "Templates ▾";
        TemplatesButton.UseVisualStyleBackColor = true;
        TemplatesButton.Click += TemplatesButton_Click;
        //
        // TemplatesMenu
        //
        TemplatesMenu.Name = "TemplatesMenu";
        TemplatesMenu.ShowItemToolTips = true;
        //
        // MermaidTextForm
        //
        AcceptButton = null;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = CancelDialogButton;
        ClientSize = new Size(780, 431);
        Controls.Add(CodeBox);
        Controls.Add(BottomPanel);
        Controls.Add(HintLabel);
        MinimizeBox = false;
        MinimumSize = new Size(560, 260);
        Name = "MermaidTextForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Mermaid";
        BottomPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label HintLabel;
    private TextBox CodeBox;
    private Panel BottomPanel;
    private Label ProblemLabel;
    private Button OkButton;
    private Button CancelDialogButton;
    private Button TemplatesButton;
    private ContextMenuStrip TemplatesMenu;
    private Button ApplyButton;
}
