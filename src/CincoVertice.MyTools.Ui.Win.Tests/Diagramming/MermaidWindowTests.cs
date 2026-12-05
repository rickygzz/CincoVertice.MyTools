using System.Drawing;
using System.Windows.Forms;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Diagramming.Views;
using CincoVertice.MyTools.Ui.Win.Diagramming;
using CincoVertice.MyTools.Ui.Win.Diagramming.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Win.Tests.Diagramming;

public sealed class MermaidWindowTests
{
    private static readonly DiagramStyleModel _style = new(
        Color.White, Color.FromArgb(64, 64, 64), 2, false, Color.Black, 14);

    [Fact]
    public void TheDialog_SaysAsItsTyped_WhetherItCanBeDrawn_TabIsSpaces_AndCtrlEnterIsOk()
    {
        // Arrange
        using var dialog = new MermaidTextForm("flowchart TD\n  A --> B", DiagramMermaid.ProblemOf);
        string good = dialog.ProblemText;

        // Act: broken, then mended with a Tab, then Ctrl+Enter
        dialog.Box.Text = "flowchart TD\r\n  A -->";
        string broken = dialog.ProblemText;
        dialog.Box.Select(dialog.Box.TextLength, 0);
        dialog.Box.SelectedText = " B\r\n";
        dialog.Show();
        dialog.Box.Focus();
        bool tookTab = dialog.Press(Keys.Tab);
        dialog.Box.SelectedText = "B --> C";
        dialog.Press(Keys.Control | Keys.Enter);

        // Assert
        Assert.Equal("The flowchart can be drawn.", good);
        Assert.Equal("Line 2: a link needs a node after it.", broken);
        Assert.True(tookTab);
        Assert.Equal("flowchart TD\n  A --> B\n    B --> C", dialog.MermaidText);
        Assert.Equal(DialogResult.OK, dialog.DialogResult);
    }

    [Fact]
    public void Apply_HandsTheTextOver_AndTheWindowStaysOpen()
    {
        // Arrange
        var applied = new List<string>();
        using var dialog = new MermaidTextForm("flowchart TD\n  A --> B", DiagramMermaid.ProblemOf, applied.Add);
        dialog.Show();
        dialog.Box.Text = "flowchart LR\r\n  A --> C";

        // Act
        dialog.Apply.PerformClick();

        // Assert: \n lines, as the diagram keeps them
        Assert.Equal(["flowchart LR\n  A --> C"], applied);
        Assert.True(dialog.Visible);
        Assert.Equal(DialogResult.None, dialog.DialogResult);
    }

    [Fact]
    public void Apply_WithNothingToPreviewIn_IsHidden()
    {
        // Arrange & Act
        using var dialog = new MermaidTextForm("flowchart TD\n  A --> B", DiagramMermaid.ProblemOf);
        dialog.Show();

        // Assert
        Assert.False(dialog.Apply.Visible);
    }

    [Fact]
    public void TheDialog_Empty_SuggestsTheTemplates_AndOneChosenFillsIt()
    {
        // Arrange: a new Mermaid object
        using var dialog = new MermaidTextForm(string.Empty, DiagramMermaid.ProblemOf);
        dialog.AskReplace = () => throw new InvalidOperationException("Nothing to lose: not asked.");
        string hint = dialog.ProblemText;
        var item = (ToolStripMenuItem)dialog.Templates.Items[1];

        // Act
        item.PerformClick();

        // Assert
        Assert.Equal(MermaidTextForm.EmptyHint, hint);
        Assert.Equal(
            MermaidTemplates.All.Select(template => template.Title),
            dialog.Templates.Items.Cast<ToolStripItem>().Select(menuItem => menuItem.Text));
        Assert.Equal(MermaidTemplates.All[1].Text, dialog.MermaidText);
        Assert.Equal("The flowchart can be drawn.", dialog.ProblemText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATemplate_OverAFlowchartWritten_IsAskedFirst(bool replaces)
    {
        // Arrange
        const string Written = "flowchart TD\n  Mine --> Yours";
        using var dialog = new MermaidTextForm(Written, DiagramMermaid.ProblemOf);
        int asked = 0;
        dialog.AskReplace = () =>
        {
            asked++;

            return replaces;
        };

        // Act
        dialog.UseTemplate(MermaidTemplates.All[0]);

        // Assert
        Assert.Equal(1, asked);
        Assert.Equal(replaces ? MermaidTemplates.All[0].Text : Written, dialog.MermaidText);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATemplate_OverAnotherTemplateOrTheSampleUnchanged_ReplacesItWithoutAsking(bool isSample)
    {
        // Arrange: a new object, which starts with the sample; or trying the templates one after another
        using var dialog = new MermaidTextForm(
            isSample ? DiagramMermaid.Sample : MermaidTemplates.All[0].Text,
            DiagramMermaid.ProblemOf);
        dialog.AskReplace = () => throw new InvalidOperationException("Nothing written: not asked.");

        // Act
        dialog.UseTemplate(MermaidTemplates.All[2]);

        // Assert
        Assert.Equal(MermaidTemplates.All[2].Text, dialog.MermaidText);
    }

    [Fact]
    public void TheMenuOverTheSelection_OffersMermaid_OnlyWithAnObjectSelected()
    {
        // Arrange
        using var form = new DiagramEditorForm
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, 100),
            ShowInTaskbar = false,
        };
        IDiagramEditorView view = form;
        form.Show();
        ContextMenuStrip menu = form.SelectionMenuShown;

        // Act
        view.ShowContextMenu(new Point(10, 10), new DiagramContextMenuModel(false, false, false, HasMermaid: true));
        bool withObject = menu.Items["ConvertMermaidContextMenuItem"]!.Visible;
        menu.Close();
        view.ShowContextMenu(new Point(10, 10), new DiagramContextMenuModel(false, false, false));
        bool without = menu.Items["ConvertMermaidContextMenuItem"]!.Visible;
        menu.Close();

        // Assert
        Assert.True(withObject);
        Assert.False(without);
    }

    [Fact]
    public void AnObject_IsDrawnOnTheCanvas_WithItsNodes_AndAFileHasNoBox()
    {
        // Arrange
        Size size = DiagramMermaid.SizeFor(DiagramMermaid.Sample, _style);
        var shape = new DiagramShapeModel(
            1, DiagramShapeKind.Mermaid, new Rectangle(new Point(10, 10), size), DiagramMermaid.Sample, _style);
        var diagram = new DiagramModel([shape], []);

        // Act: along the box's left side
        int side = LeftSide(Drawn(diagram, size, isCanvas: true), size);
        int sideInFile = LeftSide(Drawn(diagram, size, isCanvas: false), size);
        int ink = CountInk(Drawn(diagram, size, isCanvas: false));

        // Assert: the dashed box only on the canvas; the nodes drawn either way
        Assert.True(side > 10);
        Assert.Equal(0, sideInFile);
        Assert.True(ink > 500);
    }

    private static Bitmap Drawn(DiagramModel diagram, Size size, bool isCanvas)
    {
        var image = new Bitmap(size.Width + 20, size.Height + 20);

        using Graphics graphics = Graphics.FromImage(image);
        graphics.Clear(Color.White);
        DiagramRenderer.DrawDiagram(graphics, diagram, new HashSet<int>(), 1, isCanvas);

        return image;
    }

    private static int LeftSide(Bitmap image, Size size) => Enumerable.Range(10, size.Height)
        .Count(y => image.GetPixel(10, y).R < 250 || image.GetPixel(9, y).R < 250 || image.GetPixel(11, y).R < 250);

    private static int CountInk(Bitmap image) => Enumerable.Range(0, image.Width)
        .SelectMany(x => Enumerable.Range(0, image.Height).Select(y => image.GetPixel(x, y)))
        .Count(pixel => pixel.R < 128);
}
