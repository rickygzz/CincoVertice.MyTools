using System.ComponentModel;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.Diagramming;

/// <summary>
///     The text of a Mermaid object, to change: says under it, as it's typed, whether it can be drawn, and why not.
///     OK keeps one that can't, which then says why in its box. Ctrl+Enter is OK, Esc cancels, Tab writes four spaces.
///     Templates offers flowcharts to start from (<see cref="MermaidTemplates"/>); empty, the line under the text says so.
///     Apply hands the text to the diagram, which draws it while the window stays open (Alt+A).
/// </summary>
public partial class MermaidTextForm : Form
{
    public const string EmptyHint = "Empty: write a flowchart, or start from one of the Templates.";

    private static readonly Color _goodColor = Color.FromArgb(0, 120, 60);
    private static readonly Color _problemColor = Color.Firebrick;

    private readonly Func<string, string?> _problemOf;
    private readonly Action<string>? _apply;

    /// <param name="problemOf">Why a text can't be drawn; null when it can.</param>
    /// <param name="apply">Draws the text in the diagram, as a preview; null hides Apply.</param>
    public MermaidTextForm(string text, Func<string, string?> problemOf, Action<string>? apply = null)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _problemOf = problemOf;
        _apply = apply;
        ApplyButton.Visible = apply is not null;
        AskReplace = AskReplaceWithMessageBox;
        FillTemplates();
        CodeBox.Text = ToBoxText(text);
        CodeBox.Select(CodeBox.TextLength, 0);
        ShowProblem();
    }

    /// <summary>
    ///     Asked before a template replaces a flowchart the user wrote; true to replace it. A message box, but in
    ///     the tests.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<bool> AskReplace { get; set; }

    /// <summary>The text, with \n for each new line.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MermaidText => CodeBox.Text.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>What the line under the text says; for the tests.</summary>
    internal string ProblemText => ProblemLabel.Text;

    /// <summary>The text box; for the tests.</summary>
    internal TextBox Box => CodeBox;

    /// <summary>The Templates menu; for the tests.</summary>
    internal ContextMenuStrip Templates => TemplatesMenu;

    /// <summary>The Apply button; for the tests.</summary>
    internal Button Apply => ApplyButton;

    /// <summary>A key pressed, as the window gets it; for the tests.</summary>
    internal bool Press(Keys keyData)
    {
        Message message = default;

        return ProcessCmdKey(ref message, keyData);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter))
        {
            DialogResult = DialogResult.OK;

            return true;
        }

        if (keyData == Keys.Tab && CodeBox.Focused)
        {
            CodeBox.SelectedText = "    ";

            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    ///     Puts a template in the box. Over a flowchart the user wrote, asks first; over nothing, another template or
    ///     the sample a new object starts with, unchanged, doesn't.
    /// </summary>
    internal void UseTemplate(MermaidTemplateModel template)
    {
        string current = MermaidText.Trim();
        bool isOwn = current.Length > 0
            && current != DiagramMermaid.Sample.Trim()
            && !MermaidTemplates.All.Any(other => other.Text.Trim() == current);

        if (isOwn && !AskReplace())
        {
            return;
        }

        CodeBox.Text = ToBoxText(template.Text);
        CodeBox.Select(CodeBox.TextLength, 0);
        CodeBox.Focus();
    }

    // \r\n for the text box, whatever the text had
    private static string ToBoxText(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);

    private bool AskReplaceWithMessageBox() =>
        MessageBox.Show(
            this,
            "Replace the flowchart with the template? What's written now is lost.",
            "Mermaid",
            MessageBoxButtons.OKCancel,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.OK;

    private void FillTemplates()
    {
        foreach (MermaidTemplateModel template in MermaidTemplates.All)
        {
            var item = new ToolStripMenuItem(template.Title) { ToolTipText = template.Description, Tag = template };
            item.Click += TemplateItem_Click;
            TemplatesMenu.Items.Add(item);
        }
    }

    private void ShowProblem()
    {
        if (MermaidText.Trim().Length == 0)
        {
            ProblemLabel.Text = EmptyHint;
            ProblemLabel.ForeColor = SystemColors.GrayText;

            return;
        }

        string? problem = _problemOf(MermaidText);

        ProblemLabel.Text = problem ?? "The flowchart can be drawn.";
        ProblemLabel.ForeColor = problem is null ? _goodColor : _problemColor;
    }

    private void CodeBox_TextChanged(object? sender, EventArgs e) => ShowProblem();

    private void ApplyButton_Click(object? sender, EventArgs e)
    {
        _apply?.Invoke(MermaidText);
        CodeBox.Focus();
    }

    private void TemplatesButton_Click(object? sender, EventArgs e)
    {
        TemplatesMenu.Show(TemplatesButton, new Point(0, TemplatesButton.Height));
    }

    private void TemplateItem_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem { Tag: MermaidTemplateModel template })
        {
            UseTemplate(template);
        }
    }
}
