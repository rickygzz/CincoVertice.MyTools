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
