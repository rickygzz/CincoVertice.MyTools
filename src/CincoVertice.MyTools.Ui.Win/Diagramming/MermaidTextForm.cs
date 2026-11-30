using System.ComponentModel;
using CincoVertice.MyTools.Ui.Win.Behaviors;

namespace CincoVertice.MyTools.Ui.Win.Diagramming;

/// <summary>
///     The text of a Mermaid object, to change: says under it, as it's typed, whether it can be drawn, and why not.
///     OK keeps one that can't, which then says why in its box. Ctrl+Enter is OK, Esc cancels, Tab writes four spaces.
/// </summary>
public partial class MermaidTextForm : Form
{
    private static readonly Color _goodColor = Color.FromArgb(0, 120, 60);
    private static readonly Color _problemColor = Color.Firebrick;

    private readonly Func<string, string?> _problemOf;

    /// <param name="problemOf">Why a text can't be drawn; null when it can.</param>
    public MermaidTextForm(string text, Func<string, string?> problemOf)
    {
        InitializeComponent();
        VersionInTitle.Attach(this);
        DpiFollower.Attach(this, _ => { });
        _problemOf = problemOf;
        CodeBox.Text = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\n", "\r\n", StringComparison.Ordinal);
        CodeBox.Select(CodeBox.TextLength, 0);
        ShowProblem();
    }

    /// <summary>The text, with \n for each new line.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MermaidText => CodeBox.Text.Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>What the line under the text says; for the tests.</summary>
    internal string ProblemText => ProblemLabel.Text;

    /// <summary>The text box; for the tests.</summary>
    internal TextBox Box => CodeBox;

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

    private void ShowProblem()
    {
        string? problem = _problemOf(MermaidText);

        ProblemLabel.Text = problem ?? "The flowchart can be drawn.";
        ProblemLabel.ForeColor = problem is null ? _goodColor : _problemColor;
    }

    private void CodeBox_TextChanged(object? sender, EventArgs e) => ShowProblem();
}
