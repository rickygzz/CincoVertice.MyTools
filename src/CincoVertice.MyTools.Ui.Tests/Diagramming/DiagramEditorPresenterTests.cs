using System.ComponentModel;
using System.Drawing;
using CincoVertice.MyTools.Ui.ColorPicker.Interfaces;
using CincoVertice.MyTools.Ui.ColorPicker.Models;
using CincoVertice.MyTools.Ui.Diagramming.Interfaces;
using CincoVertice.MyTools.Ui.Diagramming.Models;
using CincoVertice.MyTools.Ui.Diagramming.Presenters;
using CincoVertice.MyTools.Ui.Diagramming.Services;
using CincoVertice.MyTools.Ui.Diagramming.Views;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Diagramming;

public class DiagramEditorPresenterTests
{
    private readonly FakeView _view = new();
    private readonly FakeStore _store = new();
    private readonly FakeSettingsStore _settings = new();
    private readonly FakeExporter _exporter = new();
    private readonly FakePngExporter _pngExporter = new();
    private readonly FakeImageCatalog _catalog = new();
    private readonly FakeRecoveryStore _recovery = new();
    private readonly FakeScreenColorPicker _picker = new();
    private readonly DiagramEditorPresenter _presenter;

    public DiagramEditorPresenterTests()
    {
        _presenter =
            new DiagramEditorPresenter(_view, _store, _settings, _exporter, _pngExporter, _catalog, _recovery, _picker);
        _presenter.Start();
    }

    private DiagramModel Diagram => _presenter.Diagram;

    private static Rectangle Box(int x, int y, int width, int height) => new(x, y, width, height);

    /// <summary>Drags a new rectangle out, which leaves the select tool on and the rectangle selected.</summary>
    private DiagramShapeModel AddShape(int x, int y, int width = 100, int height = 50)
    {
        _view.Tool(DiagramTool.Rectangle);
        _view.Drag(x, y, x + width, y + height);

        return Diagram.Shapes[^1];
    }

    private void Connect(DiagramShapeModel from, DiagramShapeModel to)
    {
        _view.Tool(DiagramTool.Connector);
        _view.Drag(from.Bounds.X + 5, from.Bounds.Y + 5, to.Bounds.X + 5, to.Bounds.Y + 5);
        _view.Tool(DiagramTool.Select);
    }

    private void ClickEmpty() => _view.Click(5000, 5000);

    [Fact]
    public void TextOutline_IsOffAtFirst()
    {
        // Act
        DiagramShapeModel shape = AddShape(100, 100);

        // Assert
        Assert.Equal(0, shape.Style.TextOutlineWidth);
        Assert.Equal(DiagramStyleModel.DefaultTextOutlineColor, shape.Style.TextOutlineColor);
        Assert.Equal(0, _view.Properties!.TextOutlineWidth);
        Assert.Equal(DiagramStyleModel.DefaultTextOutlineColor, _view.Properties.TextOutlineColor);
    }

    [Fact]
    public void TextOutlineChoices_ChangeTheSelection_AndCanBeUndone()
    {
        // Arrange
        Color blue = Color.FromArgb(255, 0, 0, 255);
        AddShape(100, 100);

        // Act
        _view.SelectTextOutlineWidth(3);
        _view.SelectColor(DiagramColorTarget.TextOutline, Color.Blue);

        // Assert
        DiagramStyleModel style = Diagram.Shapes[0].Style;
        Assert.Equal((3, blue), (style.TextOutlineWidth, style.TextOutlineColor));
        Assert.Equal((3, blue), (_view.ShownStyle!.TextOutlineWidth, _view.ShownStyle.TextOutlineColor));
        Assert.Equal(3, _view.Properties!.TextOutlineWidth);

        // Act
        _view.Command(DiagramCommand.Undo);

        // Assert: the color was the last step, and the width stays
        Assert.Equal(3, Diagram.Shapes[0].Style.TextOutlineWidth);
        Assert.Equal(DiagramStyleModel.DefaultTextOutlineColor, Diagram.Shapes[0].Style.TextOutlineColor);
    }

    [Fact]
    public void TextOutline_ChosenWithNothingSelected_GoesToNewShapes_AndIsSaved()
    {
        // Act
        _view.SelectTextOutlineWidth(2);

        // Assert
        Assert.Equal(2, AddShape(100, 100).Style.TextOutlineWidth);
        Assert.Equal(2, _settings.Saved[^1].Style.TextOutlineWidth);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(1000, DiagramStyleModel.MaxTextOutlineWidth)]
    public void TextOutlineWidth_IsKeptInRange(int width, int expected)
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.SelectTextOutlineWidth(width);

        // Assert
        Assert.Equal(expected, Diagram.Shapes[0].Style.TextOutlineWidth);
    }

    [Fact]
    public void MoreColors_ForTheTextOutline_StartsFromItAndChangesIt()
    {
        // Arrange
        Color picked = Color.FromArgb(255, 18, 52, 86);
        AddShape(100, 100);
        _view.ColorToPick = picked;

        // Act
        _view.RequestMoreColors(DiagramColorTarget.TextOutline);

        // Assert
        Assert.Equal(DiagramStyleModel.DefaultTextOutlineColor, _view.AskedColorFrom);
        Assert.Equal(picked, Diagram.Shapes[0].Style.TextOutlineColor);
    }

    [Fact]
    public void Start_ShowsTheChoicesAndAnEmptyDiagram()
    {
        Assert.NotEmpty(_view.Palette!.ThemeColors);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
        Assert.Empty(_view.Scene!.Diagram.Shapes);
        Assert.Equal(DiagramEditorPresenter.UntitledName, _view.DocumentName);
        Assert.False(_view.HasChanges);
    }

    [Theory]
    [InlineData(DiagramTool.Rectangle, DiagramShapeKind.Rectangle)]
    [InlineData(DiagramTool.RoundedRectangle, DiagramShapeKind.RoundedRectangle)]
    [InlineData(DiagramTool.Ellipse, DiagramShapeKind.Ellipse)]
    [InlineData(DiagramTool.Diamond, DiagramShapeKind.Diamond)]
    [InlineData(DiagramTool.Parallelogram, DiagramShapeKind.Parallelogram)]
    [InlineData(DiagramTool.Hexagon, DiagramShapeKind.Hexagon)]
    [InlineData(DiagramTool.Cylinder, DiagramShapeKind.Cylinder)]
    [InlineData(DiagramTool.Document, DiagramShapeKind.Document)]
    public void ShapeTool_DragMakesThatShape_SelectsIt_AndGoesBackToSelect(DiagramTool tool, DiagramShapeKind kind)
    {
        // Act
        _view.Tool(tool);
        _view.Drag(100, 100, 300, 200);

        // Assert
        DiagramShapeModel shape = Assert.Single(Diagram.Shapes);
        Assert.Equal(kind, shape.Kind);
        Assert.Equal(Box(100, 100, 200, 100), shape.Bounds);
        Assert.Equal([shape.Id], _presenter.SelectedShapeIds);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
    }

    [Fact]
    public void ShapeTool_DraggedUpAndLeft_IsTheSameShape()
    {
        // Act
        _view.Tool(DiagramTool.Rectangle);
        _view.Drag(300, 200, 100, 100);

        // Assert
        Assert.Equal(Box(100, 100, 200, 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void ShapeTool_AClick_MakesTheUsualSizeAroundThePoint()
    {
        // Act
        _view.Tool(DiagramTool.Rectangle);
        _view.Click(200, 200);

        // Assert
        Assert.Equal(Box(140, 170, 120, 60), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Drag_ShowsAPreview_ButChangesTheDiagramOnlyAtTheEnd()
    {
        // Act
        _view.Tool(DiagramTool.Rectangle);
        _view.Press(100, 100);
        _view.Move(300, 200);

        // Assert
        Assert.Empty(Diagram.Shapes);
        Assert.Single(_view.Scene!.Diagram.Shapes);

        // Act
        _view.Release(300, 200);

        // Assert
        Assert.Single(Diagram.Shapes);
    }

    [Fact]
    public void Select_ClickOnAShape_SelectsIt_AndOnNothing_ClearsIt()
    {
        // Arrange
        DiagramShapeModel shape = AddShape(100, 100);
        ClickEmpty();

        // Act & Assert
        _view.Click(120, 120);
        Assert.Equal([shape.Id], _presenter.SelectedShapeIds);
        Assert.Equal([shape.Id], _view.Scene!.SelectedShapeIds);
        Assert.Equal(shape.Bounds, _view.Scene.HandleBounds);

        ClickEmpty();
        Assert.Empty(_presenter.SelectedShapeIds);
        Assert.Null(_view.Scene.HandleBounds);
    }

    [Fact]
    public void Select_ShiftClick_AddsAndRemoves()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        ClickEmpty();

        // Act & Assert
        _view.Click(120, 120, shift: true);
        _view.Click(420, 120, shift: true);
        Assert.Equal(2, _presenter.SelectedShapeIds.Count);

        _view.Click(120, 120, shift: true);
        Assert.Equal([b.Id], _presenter.SelectedShapeIds);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public void Select_DraggingOnNothing_SelectsWhatsFullyInside()
    {
        // Arrange
        DiagramShapeModel inside = AddShape(100, 100);
        AddShape(400, 100);
        ClickEmpty();

        // Act
        _view.Press(50, 50);
        _view.Move(350, 300);
        Assert.Equal(Box(50, 50, 300, 250), _view.Scene!.SelectionBand);
        _view.Release(350, 300);

        // Assert
        Assert.Equal([inside.Id], _presenter.SelectedShapeIds);
        Assert.Null(_view.Scene!.SelectionBand);
    }

    [Fact]
    public void Move_DraggingAShape_MovesIt_AndSnapsToTheGrid()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Drag(120, 120, 223, 237);

        // Assert
        Assert.Equal(Box(200, 220, 100, 50), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Move_WithAlt_DoesntSnap()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Drag(120, 120, 223, 237, alt: true);

        // Assert
        Assert.Equal(Box(203, 217, 100, 50), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Move_NearAnotherShape_LinesUpAndShowsAGuide()
    {
        // Arrange: a shape off the grid, so only lining up explains where the other one lands
        DiagramShapeModel other = AddShape(100, 100);
        _view.Drag(120, 120, 123, 123, alt: true);
        DiagramShapeModel moving = AddShape(400, 300);

        // Act: its left goes 2 away from the other's left
        _view.Press(420, 320);
        _view.Move(125, 320);

        // Assert
        Assert.NotEmpty(_view.Scene!.Guides);
        Assert.Equal(
            Diagram.Shapes.First(s => s.Id == other.Id).Bounds.Left,
            _view.Scene.Diagram.Shapes.First(s => s.Id == moving.Id).Bounds.Left);

        // Act
        _view.Release(125, 320);

        // Assert
        Assert.Empty(_view.Scene!.Guides);
    }

    [Fact]
    public void Move_ASmallMovement_IsStillAClick()
    {
        // Arrange
        AddShape(103, 103);
        DiagramModel before = Diagram;

        // Act
        _view.Drag(120, 120, 121, 120);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Move_BackToWhereItWas_HasNothingToUndo()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.Press(120, 120);
        _view.Move(200, 200);
        _view.Release(120, 120);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Move_WithCtrl_CopiesWhereItsDropped_Selected_AndTheOriginalStays_OneStep()
    {
        // Arrange: two connected shapes, both selected
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        _view.Command(DiagramCommand.SelectAll);

        // Act: dragged 200 down with Ctrl, which shows the copies moving and the originals in place
        _view.Press(120, 120, control: true);
        _view.Move(120, 320, control: true);
        Assert.Equal(4, _view.Scene!.Diagram.Shapes.Count);
        Assert.Equal(Box(100, 100, 100, 50), _view.Scene.Diagram.Shapes[0].Bounds);
        _view.Release(120, 320, control: true);

        // Assert: copies of both and of their connector, selected
        Assert.Equal([100, 100, 300, 300], Diagram.Shapes.Select(shape => shape.Bounds.Top));
        Assert.Equal(2, Diagram.Connectors.Count);
        Assert.Equal([Diagram.Shapes[2].Id, Diagram.Shapes[3].Id], _presenter.SelectedShapeIds.Order());
        Assert.Equal(Diagram.Shapes[2].Id, Diagram.Connectors[1].FromShapeId);

        _view.Command(DiagramCommand.Undo);
        Assert.Equal(2, Diagram.Shapes.Count);
    }

    [Fact]
    public void Move_CtrlLetGoBeforeTheDrop_MovesInstead()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Press(120, 120, control: true);
        _view.Move(120, 220, control: true);
        _view.Release(120, 320);

        // Assert
        Assert.Equal(Box(100, 300, 100, 50), Assert.Single(Diagram.Shapes).Bounds);
    }

    [Fact]
    public void CtrlClick_OnASelectedShape_StillLeavesItOutOfTheSelection()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);
        DiagramModel before = Diagram;

        // Act
        _view.Press(120, 120, control: true);
        _view.Release(120, 120, control: true);

        // Assert
        Assert.Equal([b.Id], _presenter.SelectedShapeIds);
        Assert.Same(before, Diagram);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public void Move_DraggingOneOfSeveralSelected_MovesThemAll()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Drag(120, 120, 120, 220);

        // Assert
        Assert.Equal([200, 200], Diagram.Shapes.Select(shape => shape.Bounds.Top));
    }

    [Theory]
    [InlineData(300, 150)]
    [InlineData(150, 170)]
    public void Scale_TheBottomRightHandle_ChangesTheSize(int toX, int toY)
    {
        // Arrange: from 100, 100 to 200, 150
        DiagramShapeModel shape = AddShape(100, 100);

        // Act
        _view.Drag(shape.Bounds.Right, shape.Bounds.Bottom, toX, toY);

        // Assert
        Assert.Equal(Box(100, 100, toX - 100, toY - 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Lock_X_ThenDrag_OnlyMovesItUpAndDown()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.X, isLocked: true);

        // Act
        _view.Drag(150, 125, 250, 225, alt: true);

        // Assert
        Assert.Equal(Box(100, 200, 100, 50), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Lock_Width_ThenScaleByTheLeftEdge_LeavesIt()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.Width, isLocked: true);
        DiagramModel before = Diagram;

        // Act
        _view.Drag(100, 125, 50, 125, alt: true);

        // Assert: not slid to the left either
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Lock_Width_ThenScaleByACorner_OnlyChangesTheHeight()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.Width, isLocked: true);

        // Act
        _view.Drag(200, 150, 300, 200, alt: true);

        // Assert
        Assert.Equal(Box(100, 100, 100, 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Lock_Height_ThenTypeTheBounds_KeepsTheHeight()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.Height, isLocked: true);

        // Act
        _view.EditBounds(10, 20, 300, 400);

        // Assert
        Assert.Equal(Box(10, 20, 300, 50), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Lock_XAndY_ThenNudge_IsNothingToUndo()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.X, isLocked: true);
        _view.ToggleLock(DiagramLock.Y, isLocked: true);
        DiagramModel before = Diagram;

        // Act
        _view.Nudge(10, 10);

        // Assert
        Assert.Same(before, Diagram);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(DiagramLock.X, Diagram.Shapes[0].Locks);
    }

    [Fact]
    public void Lock_IsAChangeToTheDiagram_ThatCanBeUndone_AndShowsInTheProperties()
    {
        // Arrange
        AddShape(100, 100);
        _view.PathToSave = @"C:\Diagrams\flow.svg";
        _view.Command(DiagramCommand.Save);

        // Act
        _view.ToggleLock(DiagramLock.Width, isLocked: true);

        // Assert
        Assert.Equal(DiagramLock.Width, Diagram.Shapes[0].Locks);
        Assert.Equal(DiagramLock.Width, _view.Properties!.Locks);
        Assert.True(_view.HasChanges);

        _view.Command(DiagramCommand.Undo);
        Assert.Equal(DiagramLock.None, Diagram.Shapes[0].Locks);
        Assert.Equal(DiagramLock.None, _view.Properties!.Locks);
    }

    [Fact]
    public void Lock_OfSeveralShapes_ShowsTheLocksAllOfThemHave_AndGoesToEachOfThem()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.X, isLocked: true);
        _view.ToggleLock(DiagramLock.Width, isLocked: true);
        AddShape(300, 100);
        _view.ToggleLock(DiagramLock.X, isLocked: true);
        _view.Command(DiagramCommand.SelectAll);
        Assert.Equal(DiagramLock.X, _view.Properties!.Locks);

        // Act
        _view.ToggleLock(DiagramLock.X, isLocked: false);
        _view.ToggleLock(DiagramLock.Y, isLocked: true);

        // Assert
        Assert.Equal(DiagramLock.Width | DiagramLock.Y, Diagram.Shapes[0].Locks);
        Assert.Equal(DiagramLock.Y, Diagram.Shapes[1].Locks);
        Assert.Equal(DiagramLock.Y, _view.Properties!.Locks);
    }

    [Fact]
    public void Lock_OnlyLocksSomeShapes_WhenSeveralMoveTogether()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.Y, isLocked: true);
        AddShape(300, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Nudge(0, 10);

        // Assert
        Assert.Equal(Box(100, 100, 100, 50), Diagram.Shapes[0].Bounds);
        Assert.Equal(Box(300, 110, 100, 50), Diagram.Shapes[1].Bounds);
    }

    [Fact]
    public void Properties_WithNothingSelected_HaveNoLocks()
    {
        // Assert
        Assert.Null(_view.Properties!.Locks);
    }

    /// <summary>Draws a line, from 100, 100 to 300, 200 unless told; it ends with the line selected.</summary>
    private DiagramConnectorModel DrawLine(int fromX = 100, int fromY = 100, int toX = 300, int toY = 200)
    {
        _view.Tool(DiagramTool.Line);
        _view.Drag(fromX, fromY, toX, toY, alt: true);

        return Diagram.Connectors[^1];
    }

    [Fact]
    public void Line_Drag_DrawsALineOnItsOwn_WithTheArrowsChosen_AndSelectsIt()
    {
        // Arrange
        _view.SelectHeads(DiagramArrowHeads.Both);

        // Act
        DiagramConnectorModel line = DrawLine();

        // Assert
        Assert.True(line.IsLine);
        Assert.Null(line.FromShapeId);
        Assert.Equal(new Point(100, 100), line.FromPoint);
        Assert.Equal(new Point(300, 200), line.ToPoint);
        Assert.Equal(DiagramArrowHeads.Both, line.Heads);
        Assert.Equal(DiagramRouting.Straight, line.Routing);
        Assert.Equal("Line", _view.Properties!.Title);
        Assert.Null(_view.Properties.Routing);
        Assert.Equal(DiagramArrowHeads.Both, _view.Properties.Heads);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
    }

    [Fact]
    public void Line_AClick_DrawsNothing()
    {
        // Arrange
        _view.Tool(DiagramTool.Line);

        // Act
        _view.Click(100, 100);

        // Assert
        Assert.Empty(Diagram.Connectors);
        Assert.False(_view.CanUndo);
    }

    [Theory]
    [InlineData(300, 110, 300, 100)]
    [InlineData(110, 300, 100, 300)]
    [InlineData(290, 310, 300, 300)]
    public void Line_WithShift_IsLevelUprightOrDiagonal(int toX, int toY, int expectedX, int expectedY)
    {
        // Arrange
        _view.Tool(DiagramTool.Line);

        // Act
        _view.Drag(100, 100, toX, toY, shift: true);

        // Assert: as long as it was dragged
        Point end = Diagram.Connectors[0].ToPoint!.Value;
        Assert.InRange(end.X, expectedX - 2, expectedX + 2);
        Assert.InRange(end.Y, expectedY - 2, expectedY + 2);
        Assert.True(end.X == 100 || end.Y == 100 || Math.Abs(end.X - 100) == Math.Abs(end.Y - 100));
    }

    [Fact]
    public void Line_OverShapes_IsntAttachedToThem()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);

        // Act
        DiagramConnectorModel line = DrawLine(150, 125, 450, 125);
        _view.Click(500, 500);
        _view.Drag(150, 145, 150, 300, alt: true);

        // Assert: the shape moved, and the line stayed
        Assert.Equal(Box(100, 255, 100, 50), Diagram.Shapes[0].Bounds);
        Assert.Null(line.FromShapeId);
        Assert.Null(line.ToShapeId);
        Assert.Equal(line, Diagram.Connectors[0]);
    }

    [Fact]
    public void Line_DragItsMiddle_MovesIt()
    {
        // Arrange
        DrawLine();

        // Act
        _view.Drag(200, 150, 250, 150, alt: true);

        // Assert
        Assert.Equal(new Point(150, 100), Diagram.Connectors[0].FromPoint);
        Assert.Equal(new Point(350, 200), Diagram.Connectors[0].ToPoint);
    }

    [Fact]
    public void Line_OnAShape_IsPickedBeforeTheShape()
    {
        // Arrange
        AddShape(100, 100);
        DrawLine(50, 125, 250, 125);
        _view.Click(500, 500);

        // Act
        _view.Click(150, 125);

        // Assert
        Assert.Equal("Line", _view.Properties!.Title);
    }

    [Fact]
    public void Line_DragAnEnd_MovesOnlyThatEnd()
    {
        // Arrange
        DrawLine();

        // Act
        _view.Drag(300, 200, 400, 250, alt: true);

        // Assert
        Assert.Equal(new Point(100, 100), Diagram.Connectors[0].FromPoint);
        Assert.Equal(new Point(400, 250), Diagram.Connectors[0].ToPoint);
    }

    [Fact]
    public void Line_DragAnEndOntoTheOther_LeavesIt()
    {
        // Arrange
        DiagramConnectorModel line = DrawLine();

        // Act
        _view.Drag(300, 200, 100, 100, alt: true);

        // Assert: a line of no length has no direction
        Assert.Equal(line, Diagram.Connectors[0]);
    }

    [Fact]
    public void Line_NudgeDeleteAndUndo()
    {
        // Arrange
        DrawLine();

        // Act / Assert
        _view.Nudge(10, 0);
        Assert.Equal(new Point(110, 100), Diagram.Connectors[0].FromPoint);

        _view.Command(DiagramCommand.Delete);
        Assert.Empty(Diagram.Connectors);

        _view.Command(DiagramCommand.Undo);
        Assert.Equal(new Point(110, 100), Diagram.Connectors[0].FromPoint);
    }

    [Fact]
    public void Line_CopyAndPaste_AddsAMovedCopy_Selected()
    {
        // Arrange
        DiagramConnectorModel line = DrawLine();

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(2, Diagram.Connectors.Count);
        DiagramConnectorModel copy = Diagram.Connectors[1];
        Assert.NotEqual(line.Id, copy.Id);
        Assert.Equal(new Point(120, 120), copy.FromPoint);
        Assert.Equal(new Point(320, 220), copy.ToPoint);
        Assert.Equal("Line", _view.Properties!.Title);
    }

    [Fact]
    public void Line_SelectedWithShapes_MovesAndScalesWithThem()
    {
        // Arrange
        AddShape(100, 100);
        DrawLine(100, 200, 200, 200);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Nudge(0, 10);

        // Assert
        Assert.Equal(Box(100, 110, 100, 50), Diagram.Shapes[0].Bounds);
        Assert.Equal(new Point(100, 210), Diagram.Connectors[0].FromPoint);
    }

    [Fact]
    public void Line_InsideTheSelectionBand_IsSelected()
    {
        // Arrange
        DrawLine();
        _view.Click(500, 500);

        // Act
        _view.Drag(50, 50, 350, 250);

        // Assert
        Assert.Equal("Line", _view.Properties!.Title);
    }

    [Theory]
    [InlineData(DiagramLineDirection.Horizontal, 300, 100)]
    [InlineData(DiagramLineDirection.Vertical, 100, 300)]
    public void LineDirection_TurnsTheLineFromItsStart_AsLongAsItWas(
        DiagramLineDirection direction,
        int toX,
        int toY)
    {
        // Arrange: a line 200 long, going right and down
        DrawLine(100, 100, 220, 260);

        // Act
        _view.SelectLineDirection(direction);

        // Assert
        DiagramConnectorModel line = Diagram.Connectors[0];
        Assert.Equal(direction, line.Direction);
        Assert.Equal(new Point(100, 100), line.FromPoint);
        Assert.Equal(new Point(toX, toY), line.ToPoint);
        Assert.Equal(direction, _view.Properties!.LineDirection);
    }

    [Fact]
    public void LineDirection_ALineGoingBack_KeepsGoingBack()
    {
        // Arrange
        DrawLine(300, 200, 100, 190);

        // Act
        _view.SelectLineDirection(DiagramLineDirection.Horizontal);

        // Assert
        Assert.Equal(new Point(100, 200), Diagram.Connectors[0].ToPoint);
    }

    [Fact]
    public void LineDirection_Horizontal_DraggingAnEnd_KeepsItLevel()
    {
        // Arrange
        DrawLine(100, 100, 300, 100);
        _view.SelectLineDirection(DiagramLineDirection.Horizontal);

        // Act
        _view.Drag(300, 100, 400, 250, alt: true);

        // Assert
        Assert.Equal(new Point(100, 100), Diagram.Connectors[0].FromPoint);
        Assert.Equal(new Point(400, 100), Diagram.Connectors[0].ToPoint);
    }

    [Fact]
    public void LineDirection_Vertical_DraggingAnEndOntoTheOthersLevel_LeavesIt()
    {
        // Arrange
        DrawLine(100, 100, 100, 300);
        _view.SelectLineDirection(DiagramLineDirection.Vertical);
        DiagramConnectorModel line = Diagram.Connectors[0];

        // Act: upright, that end would be on the other one
        _view.Drag(100, 300, 250, 100, alt: true);

        // Assert
        Assert.Equal(line, Diagram.Connectors[0]);
    }

    [Fact]
    public void LineDirection_ChoosingIt_CanBeUndone_AndFreeLeavesTheLineWhereItIs()
    {
        // Arrange
        DiagramConnectorModel drawn = DrawLine();
        _view.SelectLineDirection(DiagramLineDirection.Vertical);
        DiagramConnectorModel upright = Diagram.Connectors[0];

        // Act / Assert
        _view.SelectLineDirection(DiagramLineDirection.Free);
        Assert.Equal(upright with { Direction = DiagramLineDirection.Free }, Diagram.Connectors[0]);

        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(drawn, Diagram.Connectors[0]);
    }

    [Fact]
    public void LineDirection_OnlyForLines()
    {
        // Arrange
        AddShape(100, 100);

        // Act / Assert
        Assert.Null(_view.Properties!.LineDirection);
        DrawLine(300, 300, 400, 400);
        Assert.Equal(DiagramLineDirection.Free, _view.Properties!.LineDirection);
    }

    [Fact]
    public void Line_ChoosingARoute_LeavesItStraight()
    {
        // Arrange
        DrawLine();

        // Act
        _view.SelectRouting(DiagramRouting.Elbow);

        // Assert
        Assert.Equal(DiagramRouting.Straight, Diagram.Connectors[0].Routing);
    }

    [Fact]
    public void Scale_ATopHandle_OnlyChangesTheHeight()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Drag(150, 100, 999, 50);

        // Assert
        Assert.Equal(Box(100, 50, 100, 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Scale_PastTheOppositeSide_StopsAtTheSmallestSize()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Drag(200, 150, 0, 0);

        // Assert
        Assert.Equal(Box(100, 100, 10, 10), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Scale_WithShift_KeepsTheProportions()
    {
        // Arrange
        AddShape(100, 100, 100, 50);

        // Act
        _view.Drag(200, 150, 300, 170, shift: true);

        // Assert
        Assert.Equal(Box(100, 100, 200, 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void Scale_SeveralShapes_ScalesThemTogether()
    {
        // Arrange
        AddShape(100, 100, 100, 100);
        AddShape(300, 100, 100, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act: the box from 100..400 becomes 100..700
        _view.Drag(400, 200, 700, 200);

        // Assert
        Assert.Equal(Box(100, 100, 200, 100), Diagram.Shapes[0].Bounds);
        Assert.Equal(Box(500, 100, 200, 100), Diagram.Shapes[1].Bounds);
    }

    [Fact]
    public void Connector_DragFromOneShapeToAnother_AttachesToBoth_AndStaysOnTheTool()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);

        // Act
        _view.Tool(DiagramTool.Connector);
        _view.Press(110, 110);
        _view.Move(420, 120);
        Assert.Equal(b.Id, _view.Scene!.ConnectTargetId);
        Assert.NotNull(_view.Scene.DraftConnector);
        _view.Release(420, 120);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal((a.Id, b.Id), (connector.FromShapeId, connector.ToShapeId));
        Assert.Equal(DiagramTool.Connector, _view.ShownTool);
        Assert.Null(_view.Scene!.DraftConnector);
    }

    [Fact]
    public void Hover_OnAShape_ShowsItsFourCircles_AndOffItHidesThem()
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act & Assert
        _view.Hover(150, 125);
        Assert.Equal(
            [new PointF(150, 86), new PointF(214, 125), new PointF(150, 164), new PointF(86, 125)],
            _view.Scene!.Anchors!.Points);
        Assert.Null(_view.Scene.Anchors.Highlighted);

        _view.Hover(900, 900);
        Assert.Null(_view.Scene!.Anchors);
    }

    [Fact]
    public void Hover_JustOutsideTheShape_KeepsTheCircles_SoTheMouseCanReachThem()
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act: from the shape to its right circle, across the gap
        _view.Hover(150, 125);
        _view.Hover(205, 125);

        // Assert
        Assert.NotNull(_view.Scene!.Anchors);
    }

    [Fact]
    public void Hover_OnACircle_HighlightsIt_AndShowsTheCrossCursor()
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act
        _view.Hover(214, 125);

        // Assert
        Assert.Equal(new PointF(214, 125), _view.Scene!.Anchors!.Highlighted);
        Assert.Equal(DiagramCursor.Cross, _view.Cursor);
    }

    [Fact]
    public void Hover_LeavingTheCanvas_HidesTheCircles()
    {
        // Arrange
        AddShape(100, 100);
        _view.Hover(150, 125);

        // Act
        _view.LeaveCanvas();

        // Assert
        Assert.Null(_view.Scene!.Anchors);
    }

    [Fact]
    public void Hover_WithAShapeTool_ShowsNoCircles()
    {
        // Arrange
        AddShape(100, 100);
        _view.Tool(DiagramTool.Ellipse);

        // Act
        _view.Hover(150, 125);

        // Assert
        Assert.Null(_view.Scene!.Anchors);
    }

    [Fact]
    public void Hover_ScalesTheCirclesDistanceWithTheZoom()
    {
        // Arrange: at 200%, the right circle stays 14 canvas pixels from the edge
        AddShape(100, 100);
        ClickEmpty();
        _view.Wheel(0, 0, MathF.Log(2) / MathF.Log(1.1f), control: true);

        // Act
        _view.Hover(300, 250);

        // Assert
        Assert.Equal(207, _view.Scene!.Anchors!.Points[1].X, 0.5f);
    }

    [Fact]
    public void DragFromACircle_ToAShape_MakesAConnectorLeavingThatSide_AndStaysOnSelect()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 300);
        ClickEmpty();

        // Act: from the top circle of the first
        _view.Hover(150, 125);
        _view.Drag(150, 86, 450, 325);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal((a.Id, b.Id), (connector.FromShapeId, connector.ToShapeId));
        Assert.Equal(DiagramSide.Top, connector.FromSide);
        Assert.Null(connector.ToSide);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
        Assert.Equal(new Point(100, 100), Diagram.Shapes[0].Bounds.Location);
    }

    [Fact]
    public void DragFromACircle_ToEmptySpace_AddsACopyThere_AlreadyConnected_InOneStep()
    {
        // Arrange: 100 by 50, its right circle at 214, 125
        DiagramShapeModel a = AddShape(100, 100);
        _view.DoubleClick(150, 125);
        _view.CommitText("Start");
        _view.SelectColor(DiagramColorTarget.Fill, Color.Yellow);
        a = Diagram.Shapes[0];
        ClickEmpty();

        // Act: a little below its middle line, which it lines up with
        _view.Hover(150, 125);
        _view.Drag(214, 125, 403, 133);

        // Assert: its kind, size and style, but not its text; entered from the left
        DiagramShapeModel copy = Diagram.Shapes[^1];
        Assert.Equal(2, Diagram.Shapes.Count);
        Assert.Equal(
            (a.Kind, new Rectangle(400, 100, 100, 50), a.Style, string.Empty),
            (copy.Kind, copy.Bounds, copy.Style, copy.Text));
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal(
            (a.Id, copy.Id, DiagramSide.Right, DiagramSide.Left),
            (connector.FromShapeId, connector.ToShapeId, connector.FromSide, connector.ToSide));
        Assert.Equal([copy.Id], _presenter.SelectedShapeIds);

        // Act / Assert: one step to undo
        _view.Command(DiagramCommand.Undo);
        Assert.Single(Diagram.Shapes);
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void DragFromACircle_ToEmptySpace_ShowsTheNewShape_WhileDragging()
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act: from the bottom circle, down and off the middle line
        _view.Hover(150, 125);
        _view.Press(150, 164);
        _view.Move(203, 303);

        // Assert: on the grid, entered from the top; nothing is added yet
        Assert.Equal(new Rectangle(150, 300, 100, 50), _view.Scene!.Diagram.Shapes[^1].Bounds);
        Assert.Equal(DiagramSide.Top, _view.Scene.Diagram.Connectors[0].ToSide);
        Assert.Null(_view.Scene.DraftConnector);
        Assert.Single(Diagram.Shapes);
    }

    [Theory]
    [InlineData(230, 125)]
    [InlineData(120, 140)]
    public void DragFromACircle_DroppedByItsShape_AddsNothing(int x, int y)
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act
        _view.Hover(150, 125);
        _view.Drag(214, 125, x, y);

        // Assert
        Assert.Single(Diagram.Shapes);
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void DragFromAContainersCircle_ToEmptySpace_AddsABoxOfTheUsualSize()
    {
        // Arrange
        _view.Tool(DiagramTool.Container);
        _view.Drag(100, 100, 400, 300);
        ClickEmpty();

        // Act: from its right circle, at 414, 200
        _view.Hover(250, 110);
        _view.Drag(414, 200, 600, 200);

        // Assert
        DiagramShapeModel added = Diagram.Shapes[^1];
        Assert.Equal((DiagramShapeKind.Rectangle, new Size(120, 60)), (added.Kind, added.Bounds.Size));
        Assert.Single(Diagram.Connectors);
    }

    [Fact]
    public void DragFromACircle_ShowsTheDraftFromThatSide_AndTheTargetsCircles()
    {
        // Arrange
        AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 300);
        ClickEmpty();

        // Act
        _view.Press(214, 125);
        _view.Move(450, 325);

        // Assert
        Assert.Equal((new Point(200, 125), new Point(450, 325)), _view.Scene!.DraftConnector);
        Assert.Equal(b.Id, _view.Scene.ConnectTargetId);
        Assert.Equal(4, _view.Scene.Anchors!.Points.Count);
    }

    [Theory]
    [InlineData(386, 325, DiagramSide.Left)]
    [InlineData(400, 325, DiagramSide.Left)]
    [InlineData(450, 286, DiagramSide.Top)]
    [InlineData(514, 325, DiagramSide.Right)]
    public void DragFromACircle_DroppedOnACircleOrEdgeMiddle_ArrivesAtThatSide(int x, int y, DiagramSide expected)
    {
        // Arrange: the second shape's left middle is at 400, 325
        AddShape(100, 100);
        AddShape(400, 300);
        ClickEmpty();

        // Act
        _view.Drag(214, 125, x, y);

        // Assert
        Assert.Equal(expected, Assert.Single(Diagram.Connectors).ToSide);
    }

    [Fact]
    public void DragFromACircle_DroppedOnASide_SnapsTheDraftAndHighlightsIt()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 300);
        ClickEmpty();

        // Act
        _view.Press(214, 125);
        _view.Move(386, 325);

        // Assert
        Assert.Equal(new Point(400, 325), _view.Scene!.DraftConnector!.Value.To);
        Assert.Equal(new PointF(386, 325), _view.Scene.Anchors!.Highlighted);
    }

    [Theory]
    [InlineData(150, 125)]
    public void DragFromACircle_BackOntoItsOwnShape_AddsNothing(int x, int y)
    {
        // Arrange
        AddShape(100, 100);
        ClickEmpty();

        // Act: onto empty space it adds a shape, see DragFromACircle_ToEmptySpace_
        _view.Drag(214, 125, x, y);

        // Assert
        Assert.Empty(Diagram.Connectors);
        Assert.False(_view.CanRedo);
    }

    [Fact]
    public void DragFromACircle_OnASelectedShape_ConnectsInsteadOfScaling()
    {
        // Arrange: the shape stays selected, with its handles
        AddShape(100, 100);
        DiagramShapeModel a = Diagram.Shapes[0];
        AddShape(400, 300);
        ClickEmpty();
        _view.Click(150, 125);

        // Act
        _view.Drag(214, 125, 450, 325);

        // Assert
        Assert.Equal(a.Bounds, Diagram.Shapes[0].Bounds);
        Assert.Single(Diagram.Connectors);
    }

    [Fact]
    public void Scale_OnASelectedShape_StillWorksOnTheEdgeMiddle()
    {
        // Arrange: the handle at the right middle is at 200, 125, and the circle at 214, 125
        AddShape(100, 100);

        // Act
        _view.Drag(200, 125, 300, 125);

        // Assert
        Assert.Equal(Box(100, 100, 200, 50), Diagram.Shapes[0].Bounds);
        Assert.Empty(Diagram.Connectors);
    }

    /// <summary>
    ///     Shapes at 100, 100 and 400, 100, and a third at 400, 300, each 100 by 50, and a selected connector from the
    ///     first to the second: its start at 200, 125 and the tip of its head at 400, 125.
    /// </summary>
    private (DiagramShapeModel A, DiagramShapeModel B, DiagramShapeModel C) AddSelectedConnector()
    {
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        DiagramShapeModel c = AddShape(400, 300);

        Connect(a, b);
        ClickEmpty();
        _view.Click(300, 125);

        return (a, b, c);
    }

    [Fact]
    public void ConnectorEnds_AreShownOnlyWhileItsSelected()
    {
        // Act
        AddSelectedConnector();

        // Assert
        Assert.Equal([new PointF(200, 125), new PointF(400, 125)], _view.Scene!.ConnectorEnds!);

        // Act
        ClickEmpty();

        // Assert
        Assert.Empty(_view.Scene!.ConnectorEnds!);
    }

    [Fact]
    public void ConnectorEnd_ShowsTheCrossCursor()
    {
        // Arrange
        AddSelectedConnector();

        // Act
        _view.Hover(400, 125);

        // Assert
        Assert.Equal(DiagramCursor.Cross, _view.Cursor);
    }

    [Fact]
    public void ConnectorEnd_DraggedToAnotherShape_AttachesThere()
    {
        // Arrange
        (DiagramShapeModel a, _, DiagramShapeModel c) = AddSelectedConnector();

        // Act
        _view.Drag(400, 125, 450, 325);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal((a.Id, c.Id), (connector.FromShapeId, connector.ToShapeId));
        Assert.Null(connector.ToSide);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
    }

    [Fact]
    public void ConnectorStart_DraggedToAnotherShape_AttachesThere()
    {
        // Arrange
        (_, DiagramShapeModel b, DiagramShapeModel c) = AddSelectedConnector();

        // Act
        _view.Drag(200, 125, 450, 325);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal((c.Id, b.Id), (connector.FromShapeId, connector.ToShapeId));
    }

    [Theory]
    [InlineData(450, 286, DiagramSide.Top)]
    [InlineData(514, 325, DiagramSide.Right)]
    [InlineData(450, 350, DiagramSide.Bottom)]
    public void ConnectorEnd_DroppedOnACircleOrEdgeMiddle_ArrivesAtThatSide(int x, int y, DiagramSide expected)
    {
        // Arrange
        AddSelectedConnector();

        // Act
        _view.Drag(400, 125, x, y);

        // Assert
        Assert.Equal(expected, Assert.Single(Diagram.Connectors).ToSide);
    }

    [Fact]
    public void ConnectorEnd_DroppedOnASideOfItsOwnShape_ChangesTheSide_AndOnItsMiddle_PicksItAgain()
    {
        // Arrange
        AddSelectedConnector();

        // Act: from the left side to the bottom one
        _view.Drag(400, 125, 450, 164);

        // Assert
        Assert.Equal(DiagramSide.Bottom, Diagram.Connectors[0].ToSide);

        // Act: the tip is at the bottom middle now
        _view.Drag(450, 150, 450, 125);

        // Assert
        Assert.Null(Diagram.Connectors[0].ToSide);
    }

    [Fact]
    public void ConnectorEnd_WhileDragged_ShowsTheConnectorAttached_OrALineToTheMouse()
    {
        // Arrange
        (_, _, DiagramShapeModel c) = AddSelectedConnector();

        // Act: over nothing
        _view.Press(400, 125);
        _view.Move(700, 500);

        // Assert
        Assert.Empty(_view.Scene!.Diagram.Connectors);
        Assert.Equal((new Point(200, 125), new Point(700, 500)), _view.Scene.DraftConnector);

        // Act: over the third shape
        _view.Move(450, 325);

        // Assert
        Assert.Equal(c.Id, Assert.Single(_view.Scene!.Diagram.Connectors).ToShapeId);
        Assert.Null(_view.Scene.DraftConnector);
        Assert.Equal(c.Id, _view.Scene.ConnectTargetId);
        Assert.NotNull(_view.Scene.Anchors);

        // And the diagram itself only changes at the end
        Assert.NotEqual(c.Id, Assert.Single(Diagram.Connectors).ToShapeId);
    }

    [Theory]
    [InlineData(900, 900)]
    [InlineData(150, 125)]
    public void ConnectorEnd_DroppedOnNothing_OrOnItsOtherEndsShape_StaysAsItWas(int x, int y)
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act
        _view.Drag(400, 125, x, y);

        // Assert
        Assert.Same(before, Diagram);
        Assert.Single(_view.Scene!.Diagram.Connectors);
    }

    [Fact]
    public void ConnectorEnd_DroppedOnAnotherPartOfItsShape_HasNothingToUndo()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act: anywhere inside the shape it's already on
        _view.Drag(400, 125, 450, 125);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void ConnectorEnd_AClick_ChangesNothing()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act
        _view.Click(400, 125);

        // Assert
        Assert.Same(before, Diagram);
        Assert.NotEmpty(_presenter.SelectedConnectorIds);
    }

    [Fact]
    public void ConnectorEnd_Cancel_LeavesItAsItWas()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act
        _view.Press(400, 125);
        _view.Move(450, 325);
        _view.Command(DiagramCommand.Cancel);

        // Assert
        Assert.Same(before, Diagram);
        Assert.Same(before, _view.Scene!.Diagram);
    }

    [Fact]
    public void ConnectorEnd_Undo_PutsItBack()
    {
        // Arrange
        (_, DiagramShapeModel b, _) = AddSelectedConnector();
        _view.Drag(400, 125, 450, 325);

        // Act
        _view.Command(DiagramCommand.Undo);

        // Assert
        Assert.Equal(b.Id, Diagram.Connectors[0].ToShapeId);
    }

    [Fact]
    public void ConnectorEnd_KeepsTheLabelAndStyle()
    {
        // Arrange
        AddSelectedConnector();
        _view.SelectRouting(DiagramRouting.Straight);
        _view.SelectLineWidth(5);
        DiagramConnectorModel before = Diagram.Connectors[0];

        // Act
        _view.Drag(400, 125, 450, 325);

        // Assert
        Assert.Equal((before.Routing, before.Style), (Diagram.Connectors[0].Routing, Diagram.Connectors[0].Style));
    }

    [Fact]
    public void ConnectorEnd_OfAnUnselectedConnector_CantBeDragged()
    {
        // Arrange
        (DiagramShapeModel a, _, _) = AddSelectedConnector();
        ClickEmpty();

        // Act: this presses the second shape's body instead, and moves it
        _view.Drag(405, 125, 405, 325);

        // Assert
        Assert.Equal(a.Id, Diagram.Connectors[0].FromShapeId);
        Assert.NotEqual(100, Diagram.Shapes[1].Bounds.Y);
    }

    private void AssertLineIsLevelAndUpright(DiagramModel diagram)
    {
        foreach (DiagramConnectorModel connector in diagram.Connectors)
        {
            IReadOnlyList<PointF> route = DiagramRouter.RouteFor(connector, diagram)!;

            for (int i = 1; i < route.Count; i++)
            {
                Assert.True(DiagramRouter.IsLevelOrUpright(route[i - 1], route[i]), $"{route[i - 1]} to {route[i]}");
            }
        }
    }

    /// <summary>
    ///     An elbow from the first shape at 100, 100 to the one at 400, 300, selected: across from 200, 125 to 300, down
    ///     to 325, and across to 400.
    /// </summary>
    private void AddSelectedElbowWithCorners()
    {
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel c = AddShape(400, 300);

        Connect(a, c);
        ClickEmpty();
        _view.Click(300, 200);
    }

    [Fact]
    public void Segment_ThePieceOfAStraightLookingLine_StepsAside_WithStubsAtBothShapes_ShownAndSnapped()
    {
        // Arrange: from 200, 125 to 400, 125
        AddSelectedConnector();

        // Act
        _view.Press(300, 125);
        _view.Move(303, 202);

        // Assert: a preview, on the grid, and only sideways
        Assert.Equal(
            [new Point(220, 125), new Point(220, 200), new Point(380, 200), new Point(380, 125)],
            _view.Scene!.Diagram.Connectors[0].Bends!);
        Assert.Null(Diagram.Connectors[0].Bends);

        // Act
        _view.Release(303, 202);

        // Assert
        Assert.Equal(4, Diagram.Connectors[0].Bends!.Count);
        AssertLineIsLevelAndUpright(Diagram);
        Assert.NotEmpty(_presenter.SelectedConnectorIds);
    }

    [Fact]
    public void Segment_NeverMakesASlantedLine_WhereverItsDragged()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act: far off in both directions, which is what made a slanted line with free bends
        _view.Drag(300, 200, 150, 480);

        // Assert
        AssertLineIsLevelAndUpright(Diagram);
        Assert.Equal([new Point(150, 125), new Point(150, 325)], Diagram.Connectors[0].Bends!);
    }

    [Fact]
    public void Segment_WithAlt_DoesntSnap()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act
        _view.Drag(300, 200, 253, 200, alt: true);

        // Assert
        Assert.Equal([new Point(253, 125), new Point(253, 325)], Diagram.Connectors[0].Bends!);
    }

    [Fact]
    public void Segment_NearAShape_LinesUpWithIt_AndShowsAGuide()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act: 3 away from the first shape's left edge
        _view.Press(300, 200);
        _view.Move(103, 400);

        // Assert
        Assert.Equal(100, _view.Scene!.Diagram.Connectors[0].Bends![0].X);
        Assert.All(_view.Scene.Guides, guide => Assert.Equal(guide.From.X, guide.To.X));
        Assert.NotEmpty(_view.Scene.Guides);
    }

    [Fact]
    public void Segment_ThePieceLeavingAShape_KeepsAStubThere()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act
        _view.Drag(250, 125, 250, 160);

        // Assert
        Assert.Equal(
            [new Point(220, 125), new Point(220, 160), new Point(300, 160), new Point(300, 325)],
            Diagram.Connectors[0].Bends!);
        AssertLineIsLevelAndUpright(Diagram);
    }

    [Fact]
    public void Segment_ThePieceArrivingAtAShape_KeepsAStubThere()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act
        _view.Drag(350, 325, 350, 300);

        // Assert
        Assert.Equal(
            [new Point(300, 125), new Point(300, 300), new Point(380, 300), new Point(380, 325)],
            Diagram.Connectors[0].Bends!);
        AssertLineIsLevelAndUpright(Diagram);
    }

    [Fact]
    public void Segment_CanBeDraggedAgain()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);

        // Act
        _view.Drag(250, 200, 350, 200);

        // Assert
        Assert.Equal([new Point(350, 125), new Point(350, 325)], Diagram.Connectors[0].Bends!);
    }

    [Fact]
    public void Segment_AClick_ChangesNothing()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act
        _view.Click(300, 125);

        // Assert
        Assert.Same(before, Diagram);
        Assert.NotEmpty(_presenter.SelectedConnectorIds);
    }

    [Fact]
    public void Segment_BackToWhereItWas_HasNothingToUndo()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        DiagramModel before = Diagram;

        // Act
        _view.Press(300, 200);
        _view.Move(400, 200);
        _view.Release(300, 200);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Segment_OnAnUnselectedConnector_OnlySelectsIt()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        ClickEmpty();

        // Act
        _view.Drag(300, 125, 300, 200);

        // Assert
        Assert.Null(Diagram.Connectors[0].Bends);
        Assert.NotEmpty(_presenter.SelectedConnectorIds);
    }

    [Fact]
    public void Segment_OfAStraightConnector_CantBeMoved()
    {
        // Arrange
        AddSelectedConnector();
        _view.SelectRouting(DiagramRouting.Straight);

        // Act
        _view.Drag(300, 125, 300, 200);

        // Assert
        Assert.Null(Diagram.Connectors[0].Bends);
    }

    [Fact]
    public void Segment_DoubleClickOnTheLine_StillEditsTheLabel()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act
        _view.DoubleClick(300, 200);
        _view.CommitText("yes");

        // Assert
        Assert.Equal("yes", Diagram.Connectors[0].Label);
        Assert.Null(Diagram.Connectors[0].Bends);
    }

    [Fact]
    public void Segment_UndoAndCancel_PutItBack()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act & Assert
        _view.Press(300, 125);
        _view.Move(300, 200);
        _view.Command(DiagramCommand.Cancel);
        Assert.Same(before, Diagram);
        Assert.Null(_view.Scene!.Diagram.Connectors[0].Bends);

        _view.Drag(300, 125, 300, 200);
        _view.Command(DiagramCommand.Undo);
        Assert.Null(Diagram.Connectors[0].Bends);
    }

    [Fact]
    public void Segment_ShiftOnTheLine_TakesItOffTheSelectionInstead()
    {
        // Arrange
        AddSelectedConnector();

        // Act
        _view.Drag(300, 125, 300, 200, shift: true);

        // Assert
        Assert.Null(Diagram.Connectors[0].Bends);
        Assert.Empty(_presenter.SelectedConnectorIds);
    }

    [Fact]
    public void Segment_ShowsTheCursorForTheWayItMoves()
    {
        // Arrange
        AddSelectedElbowWithCorners();

        // Act & Assert: the upright piece moves sideways, the level one up and down
        _view.Hover(300, 200);
        Assert.Equal(DiagramCursor.SizeHorizontal, _view.Cursor);

        _view.Hover(250, 125);
        Assert.Equal(DiagramCursor.SizeVertical, _view.Cursor);
    }

    [Fact]
    public void Segment_MovedThenAShapeMoves_StaysLevelAndUpright()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);
        DiagramShapeModel a = Diagram.Shapes[0];
        ClickEmpty();

        // Act: only the first shape, which the saved corners aren't lined up with any more
        _view.Drag(a.Bounds.X + 10, a.Bounds.Y + 10, a.Bounds.X + 10, a.Bounds.Y - 40);

        // Assert
        Assert.Equal([new Point(250, 125), new Point(250, 325)], Diagram.Connectors[0].Bends!);
        AssertLineIsLevelAndUpright(Diagram);
    }

    [Fact]
    public void Segment_MovedThenBothShapesMove_GoesAlong()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Nudge(10, 20);

        // Assert
        Assert.Equal([new Point(260, 145), new Point(260, 345)], Diagram.Connectors[0].Bends!);
    }

    [Fact]
    public void Segment_MovedThenBothShapesAreScaled_GoesAlong()
    {
        // Arrange: the box from 100, 100 to 500, 350
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);
        ClickEmpty();
        _view.Command(DiagramCommand.SelectAll);

        // Act: twice as wide
        _view.Drag(500, 225, 900, 225, alt: true);

        // Assert
        Assert.Equal(400, Diagram.Connectors[0].Bends![0].X);
        AssertLineIsLevelAndUpright(Diagram);
    }

    [Fact]
    public void Segment_MovedGoesAlongWhenCopied()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal([new Point(270, 145), new Point(270, 345)], Diagram.Connectors[1].Bends!);
    }

    [Fact]
    public void Segment_MovedStaysWhenAnEndIsAttachedElsewhere()
    {
        // Arrange
        (_, _, DiagramShapeModel c) = AddSelectedConnector();
        _view.Drag(300, 125, 300, 200);
        int corners = Diagram.Connectors[0].Bends!.Count;

        // Act
        _view.Drag(400, 125, c.Bounds.X + 50, c.Bounds.Y + 25);

        // Assert
        Assert.Equal(corners, Diagram.Connectors[0].Bends!.Count);
        Assert.Equal(c.Id, Diagram.Connectors[0].ToShapeId);
        AssertLineIsLevelAndUpright(Diagram);
    }

    [Fact]
    public void ResetRoute_LetsItWorkOutItsPathAgain_AndWithoutChangesHasNothingToUndo()
    {
        // Arrange
        AddSelectedConnector();
        DiagramModel before = Diagram;

        // Act & Assert
        _view.Command(DiagramCommand.ResetRoute);
        Assert.Same(before, Diagram);

        _view.Drag(300, 125, 300, 200);
        _view.Command(DiagramCommand.ResetRoute);
        Assert.Null(Diagram.Connectors[0].Bends);
    }

    [Fact]
    public void Routing_ChosenForASelectedConnector_LetsItWorkOutItsPathAgain()
    {
        // Arrange
        AddSelectedConnector();
        _view.Drag(300, 125, 300, 200);

        // Act
        _view.SelectRouting(DiagramRouting.Straight);

        // Assert
        Assert.Null(Diagram.Connectors[0].Bends);
    }

    [Fact]
    public void Properties_WithNothingSelected_ShowOnlyThat()
    {
        // Act
        ClickEmpty();

        // Assert
        Assert.Equal(new DiagramPropertiesModel("Nothing selected"), _view.Properties);
    }

    [Fact]
    public void Properties_OfARectangle_ShowEverythingItHas()
    {
        // Act
        AddShape(100, 100);
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);

        // Assert
        DiagramPropertiesModel properties = _view.Properties!;
        Assert.Equal("Rectangle", properties.Title);
        Assert.Equal(Box(100, 100, 100, 50), properties.Bounds);
        Assert.Equal(0, properties.CornerRadius);
        Assert.Equal(Color.Red.ToArgb(), properties.Fill!.Value.ToArgb());
        Assert.NotNull(properties.Line);
        Assert.Equal(2, properties.LineWidth);
        Assert.False(properties.Dashed);
        Assert.NotNull(properties.TextColor);
        Assert.Equal(14, properties.FontSize);
        Assert.Equal(string.Empty, properties.Text);
        Assert.Null(properties.Routing);
        Assert.Null(properties.Heads);
    }

    [Theory]
    [InlineData(DiagramTool.RoundedRectangle, "Rounded rectangle", 12)]
    [InlineData(DiagramTool.Rectangle, "Rectangle", 0)]
    public void Properties_OfARectangleKind_HaveACornerRadius(DiagramTool tool, string title, int expected)
    {
        // Act
        _view.Tool(tool);
        _view.Drag(100, 100, 300, 200);

        // Assert
        Assert.Equal((title, expected), (_view.Properties!.Title, _view.Properties.CornerRadius));
    }

    [Theory]
    [InlineData(DiagramTool.Ellipse)]
    [InlineData(DiagramTool.Diamond)]
    [InlineData(DiagramTool.Cylinder)]
    public void Properties_OfOtherShapes_HaveNoCornerRadius(DiagramTool tool)
    {
        // Act
        _view.Tool(tool);
        _view.Drag(100, 100, 300, 200);

        // Assert
        Assert.Null(_view.Properties!.CornerRadius);
    }

    [Fact]
    public void Properties_OfAText_HaveNoFillOrBorder()
    {
        // Act
        _view.DoubleClick(300, 300);
        _view.CommitText("Note");

        // Assert
        DiagramPropertiesModel properties = _view.Properties!;
        Assert.Equal(("Text", "Note"), (properties.Title, properties.Text));
        Assert.NotNull(properties.Bounds);
        Assert.Null(properties.Fill);
        Assert.Null(properties.Line);
        Assert.Null(properties.LineWidth);
        Assert.Null(properties.CornerRadius);
    }

    [Fact]
    public void Properties_OfAConnector_HaveItsOptions_AndNoSizeOrFill()
    {
        // Act
        AddSelectedConnector();

        // Assert
        DiagramPropertiesModel properties = _view.Properties!;
        Assert.Equal("Connector", properties.Title);
        Assert.Null(properties.Bounds);
        Assert.Null(properties.Fill);
        Assert.Null(properties.CornerRadius);
        Assert.NotNull(properties.Line);
        Assert.Equal(DiagramRouting.Elbow, properties.Routing);
        Assert.Equal(DiagramArrowHeads.End, properties.Heads);
        Assert.Equal(string.Empty, properties.Text);
    }

    [Fact]
    public void Properties_OfSeveral_ShowTheBoxAroundThem_AndNoText()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 200);

        // Act
        _view.Command(DiagramCommand.SelectAll);

        // Assert
        Assert.Equal("2 shapes", _view.Properties!.Title);
        Assert.Equal(Box(100, 100, 400, 150), _view.Properties.Bounds);
        Assert.Null(_view.Properties.Text);
    }

    [Fact]
    public void Properties_OfShapesAndConnectors_SayObjects()
    {
        // Arrange
        AddSelectedConnector();

        // Act
        _view.Command(DiagramCommand.SelectAll);

        // Assert
        Assert.Equal("4 objects", _view.Properties!.Title);
        Assert.Null(_view.Properties.CornerRadius);
    }

    [Fact]
    public void Properties_FollowADrag_AndUndo()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Press(120, 120);
        _view.Move(220, 220);

        // Assert: while it's still being dragged
        Assert.Equal(new Point(200, 200), _view.Properties!.Bounds!.Value.Location);

        // Act
        _view.Release(220, 220);
        _view.Command(DiagramCommand.Undo);

        // Assert
        Assert.Equal(new Point(100, 100), _view.Properties!.Bounds!.Value.Location);
    }

    [Fact]
    public void Properties_AreOnlySentWhenTheyChange()
    {
        // Arrange
        AddShape(100, 100);
        int count = _view.PropertiesShowCount;

        // Act: only the hover changes
        _view.Hover(150, 125);
        _view.Hover(214, 125);
        _view.Hover(900, 900);

        // Assert
        Assert.Equal(count, _view.PropertiesShowCount);
    }

    [Fact]
    public void Style_IsOnlySentWhenItChanges_NotForEachMoveOrNewShape()
    {
        // Arrange
        AddShape(100, 100);
        int count = _view.StyleShowCount;

        // Act: moved, then another shape of the same style
        _view.Drag(150, 125, 300, 200);
        AddShape(500, 100);
        int unchanged = _view.StyleShowCount;
        _view.SelectLineWidth(5);

        // Assert
        Assert.Equal(count, unchanged);
        Assert.Equal(count + 1, _view.StyleShowCount);
    }

    [Theory]
    [InlineData(300, 100, 100, 50)]
    [InlineData(100, 400, 100, 50)]
    [InlineData(100, 100, 250, 50)]
    [InlineData(100, 100, 100, 170)]
    public void BoundsEdited_MovesOrSizesTheShape(int x, int y, int width, int height)
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.EditBounds(x, y, width, height);

        // Assert
        Assert.Equal(Box(x, y, width, height), Diagram.Shapes[0].Bounds);
        Assert.Equal(Box(x, y, width, height), _view.Properties!.Bounds);
    }

    [Fact]
    public void BoundsEdited_TooSmall_StopsAtTheSmallestSize()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.EditBounds(100, 100, 1, 0);

        // Assert
        Assert.Equal(Box(100, 100, 10, 10), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void BoundsEdited_WithoutAChange_HasNothingToUndo()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.EditBounds(100, 100, 100, 50);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void BoundsEdited_OfSeveral_ScalesThemTogether()
    {
        // Arrange
        AddShape(100, 100, 100, 100);
        AddShape(300, 100, 100, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act: the box from 100..400 becomes 100..700
        _view.EditBounds(100, 100, 600, 100);

        // Assert
        Assert.Equal(Box(100, 100, 200, 100), Diagram.Shapes[0].Bounds);
        Assert.Equal(Box(500, 100, 200, 100), Diagram.Shapes[1].Bounds);
    }

    [Fact]
    public void BoundsEdited_WithNothingSelected_DoesNothing()
    {
        // Act
        _view.EditBounds(0, 0, 100, 100);

        // Assert
        Assert.False(_view.CanUndo);
    }

    [Fact]
    public void BoundsEdited_OfBothShapes_TakesTheConnectorsCornersAlong()
    {
        // Arrange
        AddSelectedElbowWithCorners();
        _view.Drag(300, 200, 250, 200);
        _view.Command(DiagramCommand.SelectAll);

        // Act: 50 further right
        _view.EditBounds(150, 100, 400, 250);

        // Assert
        Assert.Equal(300, Diagram.Connectors[0].Bends![0].X);
    }

    [Fact]
    public void CornerRadiusEdited_ChangesIt_AndCanBeUndone()
    {
        // Arrange
        AddShape(100, 100);

        // Act & Assert
        _view.EditCornerRadius(20);
        Assert.Equal(20, Diagram.Shapes[0].CornerRadius);
        Assert.Equal(20, _view.Properties!.CornerRadius);

        _view.Command(DiagramCommand.Undo);
        Assert.Null(Diagram.Shapes[0].CornerRadius);
    }

    [Fact]
    public void CornerRadiusEdited_ToTheSameValue_HasNothingToUndo()
    {
        // Arrange: a rectangle's usual radius is 0
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.EditCornerRadius(0);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void CornerRadiusEdited_OnlyChangesShapesThatHaveCorners()
    {
        // Arrange
        AddShape(100, 100);
        _view.Tool(DiagramTool.Ellipse);
        _view.Drag(400, 100, 500, 200);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.EditCornerRadius(20);

        // Assert
        Assert.Equal(20, Diagram.Shapes[0].CornerRadius);
        Assert.Null(Diagram.Shapes[1].CornerRadius);
    }

    [Fact]
    public void TextCommitted_WithBoldParts_KeepsThem_AndTheNextEditStartsFromThem()
    {
        // Arrange
        AddShape(100, 100);
        var bold = new DiagramTextSpanModel(0, 4, DiagramTextFormat.Bold);

        // Act: typed with a line break Windows' way and spaces at the end, which are left out
        _view.DoubleClick(150, 125);
        _view.CommitText(new DiagramRichTextModel("Step\r\none  ", [bold, new(5, 6, DiagramTextFormat.Italic)]));
        _view.DoubleClick(150, 125);

        // Assert
        DiagramShapeModel shape = Diagram.Shapes[0];
        Assert.Equal("Step\none", shape.Text);
        Assert.Equal([bold, new DiagramTextSpanModel(4, 4, DiagramTextFormat.Italic)], shape.TextSpans!);
        Assert.Equal("Step\none", _view.TextStarted!.Text);
        Assert.Equal(shape.TextSpans, _view.TextStarted.Spans);
    }

    [Fact]
    public void TextCommitted_Plain_KeepsNoSpans_AndALabelKeepsItsOwn()
    {
        // Arrange
        AddShape(100, 100);
        (_, _, _) = AddSelectedConnector();
        DiagramConnectorModel connector = Diagram.Connectors[0];
        _view.DoubleClick(150, 125);
        _view.CommitText("plain");

        // Act
        _view.Command(DiagramCommand.SelectAll);
        ClickEmpty();
        _view.EditText(string.Empty);

        // Assert
        Assert.Null(Diagram.Shapes[0].TextSpans);
        Assert.Null(connector.LabelSpans);
    }

    [Fact]
    public void TextEdited_InTheProperties_KeepsTheBoldPartsWhereTheyWere()
    {
        // Arrange: "cat" bold
        AddShape(100, 100);
        _view.DoubleClick(150, 125);
        _view.CommitText(new DiagramRichTextModel("big cat", [new(4, 3, DiagramTextFormat.Bold)]));
        _view.Click(150, 125);

        // Act
        _view.EditText("a big cat");

        // Assert
        Assert.Equal([new DiagramTextSpanModel(6, 3, DiagramTextFormat.Bold)], Diagram.Shapes[0].TextSpans!);
    }

    [Fact]
    public void Bold_MakesTheWholeTextOfWhatsSelectedBold_ThenNoLonger_EachOneStep()
    {
        // Arrange: one shape with a text in part italic, one with no text, and a label
        AddShape(100, 100);
        _view.DoubleClick(150, 125);
        _view.CommitText(new DiagramRichTextModel("go home", [new(3, 4, DiagramTextFormat.Italic)]));
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.Bold);

        // Assert: italic stays where it was
        Assert.Equal(
            [
                new DiagramTextSpanModel(0, 3, DiagramTextFormat.Bold),
                new(3, 4, DiagramTextFormat.Bold | DiagramTextFormat.Italic),
            ],
            Diagram.Shapes[0].TextSpans!);
        Assert.Null(Diagram.Shapes[1].TextSpans);

        // Act / Assert: again, all of it is bold already, so none is
        _view.Command(DiagramCommand.Bold);
        Assert.Equal([new DiagramTextSpanModel(3, 4, DiagramTextFormat.Italic)], Diagram.Shapes[0].TextSpans!);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(2, Diagram.Shapes[0].TextSpans!.Count);
    }

    [Fact]
    public void StylePreset_GivesWhatsSelectedItsColors_AsOneStep_AndWhatsDrawnNext()
    {
        // Arrange
        AddShape(100, 100);
        DiagramStylePresetModel accent = _view.Palette!.Presets[1];
        Assert.Equal("Accent 1", accent.Name);

        // Act
        _view.ChoosePreset(accent);

        // Assert
        DiagramStyleModel style = Diagram.Shapes[0].Style;
        Assert.Equal((accent.Fill, accent.Line, accent.TextColor), (style.Fill, style.Line, style.TextColor));
        DiagramShapeModel next = AddShape(400, 100);
        Assert.Equal(accent.Fill, next.Style.Fill);

        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Undo);
        Assert.NotEqual(accent.Fill, Diagram.Shapes[0].Style.Fill);
    }

    [Fact]
    public void Properties_SayTheFormatsAllTheSelectedTextsHave_AndNoneWithoutText()
    {
        // Arrange: a shape with no text, then one in part italic
        AddShape(100, 100);
        Assert.Null(_view.Properties!.TextFormat);
        _view.DoubleClick(150, 125);
        _view.CommitText(new DiagramRichTextModel("go home", [new(3, 4, DiagramTextFormat.Italic)]));
        Assert.Equal(DiagramTextFormat.None, _view.Properties!.TextFormat);

        // Act
        _view.Command(DiagramCommand.Bold);

        // Assert: bold all of it, italic only in part
        Assert.Equal(DiagramTextFormat.Bold, _view.Properties!.TextFormat);
    }

    [Fact]
    public void Italic_OnALabel_AndOnNothingWithText_DoesNothingToUndo()
    {
        // Arrange
        (_, _, _) = AddSelectedConnector();
        _view.EditText("yes");
        int steps = _view.CanUndo ? 1 : 0;

        // Act
        _view.Command(DiagramCommand.Italic);

        // Assert
        Assert.Equal([new DiagramTextSpanModel(0, 3, DiagramTextFormat.Italic)], Diagram.Connectors[0].LabelSpans!);

        // Act / Assert: a shape with no text
        AddShape(600, 100);
        DiagramModel before = Diagram;
        _view.Command(DiagramCommand.Italic);
        Assert.Same(before, Diagram);
        Assert.Equal(1, steps);
    }

    [Fact]
    public void TextEdited_ChangesTheShapesText_OrTheConnectorsLabel()
    {
        // Arrange
        (_, _, _) = AddSelectedConnector();

        // Act & Assert
        _view.EditText("yes\r\n");
        Assert.Equal("yes", Diagram.Connectors[0].Label);

        ClickEmpty();
        _view.Click(120, 120);
        _view.EditText("Hello\r\nthere");
        Assert.Equal("Hello\nthere", Diagram.Shapes[0].Text);
    }

    [Fact]
    public void TextEdited_ToTheSameText_HasNothingToUndo()
    {
        // Arrange: a field that loses the focus sends its text, changed or not
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.EditText(string.Empty);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void TextEdited_WithSeveralSelected_DoesNothing()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.EditText("x");

        // Assert
        Assert.All(Diagram.Shapes, shape => Assert.Equal(string.Empty, shape.Text));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(37, 37)]
    [InlineData(5000, 100)]
    public void LineWidth_TypedInThePanel_CanBeAnyValueInRange(int width, int expected)
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.SelectLineWidth(width);

        // Assert
        Assert.Equal(expected, Diagram.Shapes[0].Style.LineWidth);
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(37, 37)]
    [InlineData(5000, 400)]
    public void FontSize_TypedInThePanel_CanBeAnyValueInRange(int size, int expected)
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.SelectFontSize(size);

        // Assert
        Assert.Equal(expected, Diagram.Shapes[0].Style.FontSize);
    }

    [Fact]
    public void Font_IsRobotoForNewShapes()
    {
        Assert.Equal("Roboto", AddShape(100, 100).Style.FontFamily);
    }

    [Fact]
    public void Font_AppliesToWhatsSelected_AndToWhatComesNext()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);

        // Act: only the second is selected
        _view.SelectFontFamily("Consolas");

        // Assert
        Assert.Equal("Roboto", Diagram.Shapes[0].Style.FontFamily);
        Assert.Equal("Consolas", Diagram.Shapes[1].Style.FontFamily);
        Assert.Equal("Consolas", _view.Properties!.FontFamily);
        Assert.Equal("Consolas", AddShape(700, 100).Style.FontFamily);
    }

    [Fact]
    public void Font_AppliesToAConnectorsLabel_AndCanBeUndone()
    {
        // Arrange
        AddSelectedConnector();

        // Act & Assert
        _view.SelectFontFamily("Consolas");
        Assert.Equal("Consolas", Diagram.Connectors[0].Style.FontFamily);

        _view.Command(DiagramCommand.Undo);
        Assert.Equal("Roboto", Diagram.Connectors[0].Style.FontFamily);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Font_WithoutAName_IsIgnored(string name)
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.SelectFontFamily(name);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Font_IsTheOneTheTextBoxUsesToo()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectFontFamily("Consolas");

        // Act
        _view.DoubleClick(120, 120);

        // Assert
        Assert.Equal("Consolas", _view.TextFontFamily);
    }

    private (FakeView View, DiagramEditorPresenter Presenter) NewEditor(DiagramEditorSettingsModel? saved)
    {
        var view = new FakeView();
        var presenter =
            new DiagramEditorPresenter(
                view,
                _store,
                new FakeSettingsStore(saved),
                _exporter,
                _pngExporter,
                _catalog,
                _recovery,
                _picker);

        presenter.Start();

        return (view, presenter);
    }

    private DiagramEditorPresenter NewEditorWithTheSavedSettings(out FakeView view)
    {
        (view, DiagramEditorPresenter presenter) = NewEditor(_settings.Saved[^1]);

        return presenter;
    }

    [Fact]
    public void Settings_WithoutAnySaved_StartWithTheDefaults()
    {
        // Assert
        Assert.Equal("Roboto", _view.ShownStyle!.FontFamily);
        Assert.Equal(DiagramRouting.Elbow, _view.ShownRouting);
        Assert.Equal(DiagramArrowHeads.End, _view.ShownHeads);
        Assert.True(_view.PanelShown);
        Assert.Null(_view.WindowShown);
        Assert.Empty(_settings.Saved);
    }

    [Fact]
    public void Settings_ANewEditor_StartsWithTheLastStyleUsed()
    {
        // Arrange
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);
        _view.SelectColor(DiagramColorTarget.Line, Color.Blue);
        _view.SelectColor(DiagramColorTarget.Text, Color.Green);
        _view.SelectLineWidth(5);
        _view.SelectDashed(true);
        _view.SelectFontSize(24);
        _view.SelectFontFamily("Consolas");
        _view.SelectRouting(DiagramRouting.Straight);
        _view.SelectHeads(DiagramArrowHeads.Both);

        // Act
        DiagramEditorPresenter presenter = NewEditorWithTheSavedSettings(out FakeView view);

        // Assert: shown, and used by what's drawn next
        DiagramStyleModel expected = new(
            Color.FromArgb(255, Color.Red),
            Color.FromArgb(255, Color.Blue),
            5,
            true,
            Color.FromArgb(255, Color.Green),
            24,
            "Consolas");
        Assert.Equal(expected, view.ShownStyle);
        Assert.Equal(DiagramRouting.Straight, view.ShownRouting);
        Assert.Equal(DiagramArrowHeads.Both, view.ShownHeads);

        view.Tool(DiagramTool.Rectangle);
        view.Drag(100, 100, 200, 200);
        Assert.Equal(expected, presenter.Diagram.Shapes[0].Style);
    }

    [Fact]
    public void Settings_ChangingWhatsSelected_IsWhatsUsedLast()
    {
        // Arrange
        AddShape(100, 100);

        // Act: the shape is selected, and this is what carries over to the next editor
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);

        // Assert
        Assert.Equal(Color.Red.ToArgb(), _settings.Saved[^1].Style.Fill.ToArgb());
    }

    [Fact]
    public void Settings_NoFill_IsKept()
    {
        // Act
        _view.SelectColor(DiagramColorTarget.Fill, Color.Empty);

        // Assert
        Assert.True(_settings.Saved[^1].Style.Fill.IsEmpty);
    }

    [Fact]
    public void Settings_DrawingAndSelecting_SaveNothing()
    {
        // Act
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        _view.Click(120, 120);
        _view.Drag(120, 120, 220, 220);
        _view.Command(DiagramCommand.Undo);
        _view.Wheel(0, 0, steps: 2, control: true);
        _view.DoubleClick(300, 300);
        _view.CommitText("Note");

        // Assert
        Assert.Empty(_settings.Saved);
    }

    [Fact]
    public void Settings_DontIncludeTheTool()
    {
        // Arrange
        _view.Tool(DiagramTool.Ellipse);
        _view.SelectLineWidth(5);

        // Act
        NewEditorWithTheSavedSettings(out FakeView view);

        // Assert
        Assert.Equal(DiagramTool.Select, view.ShownTool);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Settings_ThePropertiesPanel_IsKept(bool isVisible)
    {
        // Act
        _view.TogglePanel(isVisible);
        NewEditorWithTheSavedSettings(out FakeView view);

        // Assert
        Assert.Equal(isVisible, view.PanelShown);
    }

    [Theory]
    [InlineData(true, true, true, "properties")]
    [InlineData(false, true, true, "images")]
    [InlineData(false, false, true, "layers")]
    [InlineData(false, false, false, "none")]
    public void Settings_FromBeforeThePanelsWereTabs_ShowOneTabAtMost(
        bool properties,
        bool images,
        bool layers,
        string shown)
    {
        // Arrange: several panels on, as an older file can have
        DiagramEditorSettingsModel saved = new(
            _view.ShownStyle!,
            DiagramRouting.Elbow,
            DiagramArrowHeads.End,
            properties,
            null,
            images,
            layers);

        // Act
        (FakeView view, _) = NewEditor(saved);

        // Assert
        Assert.Equal(
            (shown == "properties", shown == "images", shown == "layers"),
            (view.PanelShown == true, view.ImagesPanelShown == true, view.LayersPanelShown == true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Settings_TheWindowsSize_IsKeptWhenItCloses(bool isMaximized)
    {
        // Act
        _view.CloseWithSize(900, 600, isMaximized);
        NewEditorWithTheSavedSettings(out FakeView view);

        // Assert
        Assert.Equal(new DiagramWindowSizeModel(new Size(900, 600), isMaximized), view.WindowShown);
    }

    [Fact]
    public void Settings_NoneSaved_TheShippedDefaultsAreUsed()
    {
        // Arrange: the defaults that come with the app, red dashed straight connectors with both heads
        var defaults = new DiagramEditorSettingsModel(
            DiagramEditorSettingsModel.Default.Style with { Line = Color.Red, Dashed = true },
            DiagramRouting.Straight,
            DiagramArrowHeads.Both,
            IsPropertiesPanelVisible: false,
            IsImagesPanelVisible: false,
            IsLayersPanelVisible: true);
        var view = new FakeView();

        // Act
        new DiagramEditorPresenter(
            view, _store, new FakeSettingsStore(defaults: defaults), _exporter, _pngExporter, _catalog, _recovery, _picker)
            .Start();

        // Assert
        Assert.Equal(defaults.Style, view.ShownStyle);
        Assert.Equal((DiagramRouting.Straight, DiagramArrowHeads.Both), (view.ShownRouting, view.ShownHeads));
        Assert.Equal((false, true), (view.PanelShown, view.LayersPanelShown));
    }

    [Fact]
    public void Settings_SavedOnes_WinOverTheShippedDefaults()
    {
        // Arrange
        var saved = DiagramEditorSettingsModel.Default with { Routing = DiagramRouting.Elbow };
        var defaults = DiagramEditorSettingsModel.Default with { Routing = DiagramRouting.Straight };
        var view = new FakeView();

        // Act
        new DiagramEditorPresenter(
            view, _store, new FakeSettingsStore(saved, defaults), _exporter, _pngExporter, _catalog, _recovery, _picker)
            .Start();

        // Assert
        Assert.Equal(DiagramRouting.Elbow, view.ShownRouting);
    }

    [Fact]
    public void ResetSettings_Cancelled_ChangesNothing()
    {
        // Arrange
        _view.SelectLineWidth(5);
        int saves = _settings.Saved.Count;

        // Act
        _view.Command(DiagramCommand.ResetSettings);

        // Assert
        Assert.Equal(1, _view.ResetAsked);
        Assert.Equal(saves, _settings.Saved.Count);
        Assert.Equal(5, _view.ShownStyle!.LineWidth);
    }

    [Fact]
    public void ResetSettings_PutsThePreferencesBack_ToTheShippedDefaults_KeepingTheHistoryAndTheDiagram()
    {
        // Arrange: someone's own settings, a diagram drawn
        var window = new DiagramWindowSizeModel(new Size(900, 600), false);
        var saved = new DiagramEditorSettingsModel(
            DiagramEditorSettingsModel.Default.Style with { LineWidth = 6, FontSize = 30 },
            DiagramRouting.Straight,
            DiagramArrowHeads.None,
            IsPropertiesPanelVisible: false,
            Window: window,
            IsLayersPanelVisible: true,
            Theme: DiagramThemes.All[^1].Name,
            RecentColors: [Color.Teal],
            RecentFiles: [@"C:\Diagrams\a.svg"]);
        var defaults = DiagramEditorSettingsModel.Default with { Heads = DiagramArrowHeads.Both };
        var store = new FakeSettingsStore(saved, defaults);
        var view = new FakeView { ResetAnswer = true };
        var presenter = new DiagramEditorPresenter(
            view, _store, store, _exporter, _pngExporter, _catalog, _recovery, _picker);
        presenter.Start();
        view.Tool(DiagramTool.Rectangle);
        view.Drag(100, 100, 200, 150);
        DiagramModel drawn = presenter.Diagram;

        // Act
        view.Command(DiagramCommand.ResetSettings);

        // Assert: shown at once, saved, and the diagram, the window and the recent lists as they were
        DiagramEditorSettingsModel kept = store.Saved[^1];
        Assert.Equal(
            (defaults.Style, defaults.Routing, defaults.Heads, (string?)null, true, false),
            (kept.Style, kept.Routing, kept.Heads, kept.Theme, kept.IsPropertiesPanelVisible, kept.IsLayersPanelVisible));
        Assert.Equal((window, Color.Teal, @"C:\Diagrams\a.svg"), (kept.Window, kept.RecentColors![0], kept.RecentFiles![0]));
        Assert.Equal((DiagramRouting.Elbow, DiagramArrowHeads.Both), (view.ShownRouting, view.ShownHeads));
        Assert.Equal((true, false), (view.PanelShown, view.LayersPanelShown));
        Assert.Same(drawn, presenter.Diagram);
    }

    [Fact]
    public void ResetSettings_WithoutShippedDefaults_UsesTheEditorsOwn()
    {
        // Arrange
        _view.SelectLineWidth(7);
        _view.ResetAnswer = true;

        // Act
        _view.Command(DiagramCommand.ResetSettings);

        // Assert
        Assert.Equal(DiagramEditorSettingsModel.Default.Style.LineWidth, _settings.Saved[^1].Style.LineWidth);
    }

    [Fact]
    public void Settings_ChangingSomethingElse_KeepsTheWindowsSizeThatWasSaved()
    {
        // Arrange
        var window = new DiagramWindowSizeModel(new Size(900, 600), false);
        var store = new FakeSettingsStore(new DiagramEditorSettingsModel(
            _view.ShownStyle!,
            DiagramRouting.Elbow,
            DiagramArrowHeads.End,
            Window: window));
        var view = new FakeView();

        new DiagramEditorPresenter(view, _store, store, _exporter, _pngExporter, _catalog, _recovery, _picker).Start();

        // Act
        view.SelectLineWidth(5);

        // Assert
        Assert.Equal(window, view.WindowShown);
        Assert.Equal(window, store.Saved[^1].Window);
    }

    [Theory]
    [InlineData(0, 600)]
    [InlineData(900, 0)]
    [InlineData(-1, -1)]
    public void Settings_AWindowSizeThatCantBeUsed_IsIgnored(int width, int height)
    {
        // Act
        (FakeView view, _) = NewEditor(new DiagramEditorSettingsModel(
            _view.ShownStyle!,
            DiagramRouting.Elbow,
            DiagramArrowHeads.End,
            Window: new DiagramWindowSizeModel(new Size(width, height), false)));

        // Assert
        Assert.Null(view.WindowShown);
    }

    [Fact]
    public void Settings_ARoutingOrHeadThatDoesntExist_KeepsTheDefault()
    {
        // Act: e.g. a file edited by hand
        (FakeView view, _) = NewEditor(new DiagramEditorSettingsModel(
            _view.ShownStyle!,
            (DiagramRouting)99,
            (DiagramArrowHeads)99));

        // Assert
        Assert.Equal((DiagramRouting.Elbow, DiagramArrowHeads.End), (view.ShownRouting, view.ShownHeads));
    }

    [Fact]
    public void Connector_WithTheTool_FromAShapesBody_PicksTheSides()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);

        // Act
        Connect(a, b);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Null(connector.FromSide);
        Assert.Null(connector.ToSide);
    }

    [Fact]
    public void Connector_WithSides_KeepsThemWhenCopied()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 300);
        ClickEmpty();
        _view.Drag(214, 125, 386, 325);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(DiagramSide.Right, Diagram.Connectors[1].FromSide);
        Assert.Equal(DiagramSide.Left, Diagram.Connectors[1].ToSide);
    }

    [Theory]
    [InlineData(110, 110)]
    [InlineData(1000, 1000)]
    public void Connector_NotEndingOnAnotherShape_AddsNothing(int toX, int toY)
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Tool(DiagramTool.Connector);
        _view.Drag(110, 110, toX, toY);

        // Assert
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void Connector_FromNothing_AddsNothing()
    {
        // Act
        _view.Tool(DiagramTool.Connector);
        _view.Drag(10, 10, 300, 300);

        // Assert
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void Connector_ClickSelectsIt_AndDeleteRemovesOnlyIt()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        ClickEmpty();

        // Act
        _view.Click(300, 125);

        // Assert
        Assert.Equal([Diagram.Connectors[0].Id], _presenter.SelectedConnectorIds);

        // Act
        _view.Command(DiagramCommand.Delete);

        // Assert
        Assert.Empty(Diagram.Connectors);
        Assert.Equal(2, Diagram.Shapes.Count);
    }

    [Fact]
    public void Delete_AShape_RemovesItsConnectors()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        DiagramShapeModel c = AddShape(100, 400);
        Connect(a, b);
        Connect(b, c);
        Connect(a, c);
        ClickEmpty();
        _view.Click(420, 120);

        // Act
        _view.Command(DiagramCommand.Delete);

        // Assert
        Assert.Equal(2, Diagram.Shapes.Count);
        Assert.Equal((a.Id, c.Id), (Diagram.Connectors[0].FromShapeId, Diagram.Connectors[0].ToShapeId));
        Assert.Single(Diagram.Connectors);
        Assert.Empty(_presenter.SelectedShapeIds);
    }

    [Fact]
    public void UndoRedo_GoBackAndForward()
    {
        // Arrange
        AddShape(100, 100);
        Assert.True(_view.CanUndo);
        Assert.False(_view.CanRedo);

        // Act & Assert
        _view.Command(DiagramCommand.Undo);
        Assert.Empty(Diagram.Shapes);
        Assert.Empty(_presenter.SelectedShapeIds);
        Assert.True(_view.CanRedo);
        Assert.False(_view.CanUndo);

        _view.Command(DiagramCommand.Redo);
        Assert.Single(Diagram.Shapes);
    }

    [Fact]
    public void Undo_RestoresAMoveAndAConnector()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        _view.Click(420, 120);
        _view.Drag(420, 120, 420, 320);

        // Act & Assert
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(b.Bounds, Diagram.Shapes[1].Bounds);
        Assert.Single(Diagram.Connectors);

        _view.Command(DiagramCommand.Undo);
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void NewChange_AfterUndo_LosesTheRedo()
    {
        // Arrange
        AddShape(100, 100);
        _view.Command(DiagramCommand.Undo);

        // Act
        AddShape(200, 200);

        // Assert
        Assert.False(_view.CanRedo);
    }

    [Fact]
    public void Text_DoubleClickOnAShape_EditsItsText()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.DoubleClick(120, 120);

        // Assert
        Assert.Equal(Box(100, 100, 100, 50), _view.TextBounds);

        // Act
        _view.CommitText("Hello\r\nworld  ");

        // Assert
        Assert.Equal("Hello\nworld", Diagram.Shapes[0].Text);
    }

    [Fact]
    public void Label_Dragged_SlidesAlongItsLine_ToWhereIsNearestTheMouse_InOneStep()
    {
        // Arrange: a level connector from 200 to about 400, at 125, with its label in the middle
        (_, _, _) = AddSelectedConnector();
        _view.EditText("yes");
        ClickEmpty();
        DiagramModel before = Diagram;
        PointF Center() => DiagramRouter.PathOf(Diagram.Connectors[0], Diagram)!.LabelCenter;
        PointF middle = Center();

        // Act: from the label to a point below the line, a quarter of the way along
        _view.Drag((int)middle.X, (int)middle.Y, 250, 170);

        // Assert: on the line, under the mouse; selected; one step to undo
        Assert.Equal(new PointF(250, middle.Y), Center());
        Assert.InRange(Diagram.Connectors[0].LabelPosition!.Value, 0.2f, 0.3f);
        Assert.Equal([Diagram.Connectors[0].Id], _presenter.SelectedConnectorIds);
        _view.Command(DiagramCommand.Undo);
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Label_Clicked_OnlySelectsItsConnector_AndADoubleClickStillEditsIt()
    {
        // Arrange
        (_, _, _) = AddSelectedConnector();
        _view.EditText("yes");
        ClickEmpty();
        DiagramModel before = Diagram;
        PointF middle = DiagramRouter.PathOf(Diagram.Connectors[0], Diagram)!.LabelCenter;

        // Act
        _view.DoubleClick((int)middle.X, (int)middle.Y);

        // Assert
        Assert.Same(before, Diagram);
        Assert.Equal([Diagram.Connectors[0].Id], _presenter.SelectedConnectorIds);
        Assert.Equal("yes", _view.TextStarted!.Text);
    }

    [Fact]
    public void Label_Dragged_PastTheEnd_StaysAtTheEnd()
    {
        // Arrange
        (_, _, _) = AddSelectedConnector();
        _view.EditText("yes");
        ClickEmpty();
        PointF middle = DiagramRouter.PathOf(Diagram.Connectors[0], Diagram)!.LabelCenter;

        // Act: far to the left of the line's start
        _view.Drag((int)middle.X, (int)middle.Y, -500, 125);

        // Assert
        Assert.Equal(0, Diagram.Connectors[0].LabelPosition);
    }

    [Fact]
    public void Text_DoubleClickOnAConnector_EditsItsLabel()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);

        // Act
        _view.DoubleClick(300, 125);
        _view.CommitText("yes");

        // Assert
        Assert.Equal("yes", Diagram.Connectors[0].Label);
    }

    [Fact]
    public void Text_DoubleClickOnNothing_AddsATextOnlyOnceItHasSomethingInIt()
    {
        // Act
        _view.DoubleClick(300, 300);
        _view.CommitText("   ");

        // Assert
        Assert.Empty(Diagram.Shapes);

        // Act
        _view.DoubleClick(300, 300);
        _view.CommitText("Note");

        // Assert
        DiagramShapeModel text = Assert.Single(Diagram.Shapes);
        Assert.Equal((DiagramShapeKind.Text, "Note"), (text.Kind, text.Text));
        Assert.Equal(new Point(300, 300), text.Bounds.Location);
        Assert.Equal([text.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void Text_TheTextTool_ClickStartsATextAndGoesBackToSelect()
    {
        // Act
        _view.Tool(DiagramTool.Text);
        _view.Click(300, 300);
        _view.CommitText("Note");

        // Assert
        Assert.Equal(DiagramShapeKind.Text, Assert.Single(Diagram.Shapes).Kind);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
    }

    [Fact]
    public void Text_EditBox_FollowsTheZoom()
    {
        // Arrange
        AddShape(100, 100);
        _view.Wheel(0, 0, steps: 10, control: true);
        float zoom = _view.Scene!.Viewport.Zoom;

        // Act: where the shape's middle is on the canvas now
        _view.DoubleClick((int)(150 * zoom), (int)(125 * zoom));

        // Assert
        Assert.InRange(_view.TextBounds!.Value.Width, 100 * zoom - 1, 100 * zoom + 1);
        Assert.Equal((int)Math.Round(14 * zoom), _view.TextFontSize);
    }

    [Fact]
    public void Style_AppliesToWhatsSelected_AndToWhatComesNext()
    {
        // Arrange
        AddShape(100, 100);
        DiagramShapeModel other = AddShape(400, 100);
        ClickEmpty();
        _view.Click(120, 120);

        // Act
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);
        _view.SelectColor(DiagramColorTarget.Line, Color.Blue);
        _view.SelectColor(DiagramColorTarget.Text, Color.Green);
        _view.SelectLineWidth(5);
        _view.SelectDashed(true);
        _view.SelectFontSize(24);

        // Assert
        DiagramStyleModel expected = new(
            Color.FromArgb(255, Color.Red),
            Color.FromArgb(255, Color.Blue),
            5,
            true,
            Color.FromArgb(255, Color.Green),
            24);
        Assert.Equal(expected, Diagram.Shapes[0].Style);
        Assert.Equal(expected, _view.ShownStyle);
        Assert.Equal(other.Style, Diagram.Shapes[1].Style);
        Assert.Equal(expected, AddShape(700, 100).Style);
    }

    [Fact]
    public void Style_NoFill_IsEmpty()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.SelectColor(DiagramColorTarget.Fill, Color.Empty);

        // Assert
        Assert.True(Diagram.Shapes[0].Style.Fill.IsEmpty);
    }

    [Fact]
    public void Style_WithNothingSelected_ChangesNothingToUndo()
    {
        // Act
        _view.SelectLineWidth(5);

        // Assert
        Assert.False(_view.CanUndo);
        Assert.Equal(5, AddShape(100, 100).Style.LineWidth);
    }

    [Fact]
    public void Style_SelectingAShape_ShowsItsStyle()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectLineWidth(5);
        ClickEmpty();
        _view.SelectLineWidth(8);

        // Act
        _view.Click(120, 120);

        // Assert
        Assert.Equal(5, _view.ShownStyle!.LineWidth);
    }

    [Fact]
    public void PasteStyle_GivesEverySelectedShapeTheCopiedStyle_AsOneStepToUndo()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);
        _view.SelectLineWidth(5);
        _view.SelectDashed(true);
        _view.SelectFontSize(24);
        DiagramStyleModel copied = Diagram.Shapes[0].Style;
        _view.Command(DiagramCommand.CopyStyle);
        AddShape(400, 100);
        _view.SelectLineWidth(1);
        AddShape(700, 100);
        ClickEmpty();
        _view.Click(420, 120);
        _view.Click(720, 120, shift: true);
        DiagramModel before = Diagram;

        // Act
        _view.Command(DiagramCommand.PasteStyle);

        // Assert
        Assert.All(Diagram.Shapes, shape => Assert.Equal(copied, shape.Style));
        Assert.Equal(copied, _view.ShownStyle);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(before, Diagram);
    }

    [Fact]
    public void PasteStyle_IsWhatComesNext()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectLineWidth(7);
        _view.Command(DiagramCommand.CopyStyle);
        AddShape(400, 100);
        _view.SelectLineWidth(1);

        // Act
        _view.Command(DiagramCommand.PasteStyle);

        // Assert
        Assert.Equal(7, AddShape(700, 100).Style.LineWidth);
    }

    [Fact]
    public void PasteStyle_FromAConnector_LeavesTheShapesFill()
    {
        // Arrange
        DiagramShapeModel from = AddShape(100, 100);
        _view.SelectColor(DiagramColorTarget.Fill, Color.Red);
        DiagramShapeModel to = AddShape(400, 100);
        Connect(from, to);
        ClickEmpty();
        _view.Click(300, 125);
        _view.SelectColor(DiagramColorTarget.Fill, Color.Blue);
        _view.SelectColor(DiagramColorTarget.Line, Color.Green);
        _view.Command(DiagramCommand.CopyStyle);
        _view.Click(120, 120);

        // Act
        _view.Command(DiagramCommand.PasteStyle);

        // Assert
        Assert.Equal(Color.FromArgb(255, Color.Red), Diagram.Shapes[0].Style.Fill);
        Assert.Equal(Color.FromArgb(255, Color.Green), Diagram.Shapes[0].Style.Line);
    }

    [Fact]
    public void PasteStyle_WithNothingCopied_ChangesNothing()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.Command(DiagramCommand.PasteStyle);

        // Assert
        Assert.Equal(before, Diagram);
    }

    [Fact]
    public void CopyStyle_WithNothingSelected_KeepsWhatWasCopied()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectLineWidth(7);
        _view.Command(DiagramCommand.CopyStyle);
        ClickEmpty();
        _view.Command(DiagramCommand.CopyStyle);
        AddShape(400, 100);
        _view.SelectLineWidth(1);

        // Act
        _view.Command(DiagramCommand.PasteStyle);

        // Assert
        Assert.Equal(7, Diagram.Shapes[1].Style.LineWidth);
    }

    [Fact]
    public void TextOutline_NoColor_TurnsTheEdgeOff_KeepingItsColor()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectColor(DiagramColorTarget.TextOutline, Color.Blue);
        _view.SelectTextOutlineWidth(4);

        // Act
        _view.SelectColor(DiagramColorTarget.TextOutline, Color.Empty);

        // Assert
        Assert.Equal(0, Diagram.Shapes[0].Style.TextOutlineWidth);
        Assert.Equal(Color.FromArgb(255, Color.Blue), Diagram.Shapes[0].Style.TextOutlineColor);
    }

    [Fact]
    public void TextOutline_AColor_WithTheEdgeOff_TurnsItOn()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.SelectColor(DiagramColorTarget.TextOutline, Color.Blue);

        // Assert
        Assert.Equal(2, Diagram.Shapes[0].Style.TextOutlineWidth);
        Assert.Equal(Color.FromArgb(255, Color.Blue), Diagram.Shapes[0].Style.TextOutlineColor);
    }

    [Fact]
    public void TextOutline_AColor_KeepsTheWidthOfAnEdgeThatsOn()
    {
        // Arrange
        AddShape(100, 100);
        _view.SelectTextOutlineWidth(6);

        // Act
        _view.SelectColor(DiagramColorTarget.TextOutline, Color.Blue);

        // Assert
        Assert.Equal(6, Diagram.Shapes[0].Style.TextOutlineWidth);
    }

    [Fact]
    public void RightClick_OnAShapeNotSelected_SelectsOnlyIt_AndShowsTheMenu()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);

        // Act
        _view.RightClick(120, 120);

        // Assert
        Assert.Equal(
            (new Point(120, 120), new DiagramContextMenuModel(false, false, false, CanTurn: true)),
            _view.ContextMenu);
        _view.Command(DiagramCommand.Delete);
        Assert.Equal(400, Assert.Single(Diagram.Shapes).Bounds.X);
    }

    [Fact]
    public void RightClick_OnTheSelection_KeepsItAll_AndSaysWhetherItCanBeAligned()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.RightClick(120, 120);

        // Assert: two can be aligned, but it takes three to distribute
        Assert.True(_view.ContextMenu!.Value.Menu.CanAlign);
        Assert.False(_view.ContextMenu.Value.Menu.CanDistribute);
        _view.Command(DiagramCommand.Delete);
        Assert.Empty(Diagram.Shapes);
    }

    // Three shapes of 100 by 50, at (100, 100), (300, 200) and (500, 300)
    private void ThreeShapesSelected()
    {
        AddShape(100, 100);
        AddShape(300, 200);
        AddShape(500, 300);
        _view.Command(DiagramCommand.SelectAll);
    }

    [Theory]
    [InlineData(DiagramCommand.AlignLeft, "100,200 100,300 100,400")]
    [InlineData(DiagramCommand.AlignCenter, "300,200 300,300 300,400")]
    [InlineData(DiagramCommand.AlignRight, "500,200 500,300 500,400")]
    [InlineData(DiagramCommand.AlignTop, "100,100 300,100 500,100")]
    [InlineData(DiagramCommand.AlignMiddle, "100,200 300,200 500,200")]
    [InlineData(DiagramCommand.AlignBottom, "100,300 300,300 500,300")]
    public void Align_LinesUpTheShapes_WithTheBoxAroundThemAll_InOneStep(DiagramCommand command, string expected)
    {
        // Arrange
        ThreeShapesSelected();
        DiagramModel before = Diagram;

        // Act
        _view.Command(command);

        // Assert: the top left corners, for the left, center and right; else their left and top
        string corners = string.Join(' ', Diagram.Shapes.Select(shape => command is DiagramCommand.AlignTop
            or DiagramCommand.AlignMiddle or DiagramCommand.AlignBottom
                ? $"{shape.Bounds.X},{shape.Bounds.Y}"
                : $"{shape.Bounds.X},{shape.Bounds.Y + 100}"));
        Assert.Equal(expected, corners);

        _view.Command(DiagramCommand.Undo);
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Distribute_SpacesTheShapesEvenly_InTheOrderOfTheirMiddles_TheOuterTwoStaying()
    {
        // Arrange: 100, 100 and 150 wide, from 100 to 500
        AddShape(100, 100);
        AddShape(400, 200);
        AddShape(150, 300, width: 150);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.DistributeHorizontally);

        // Assert: 400 - 350 = 50 between them, so 25 each; the middle one by its middle is the widest
        Assert.Equal([100, 400, 225], Diagram.Shapes.Select(shape => shape.Bounds.X));
        Assert.Equal([100, 200, 300], Diagram.Shapes.Select(shape => shape.Bounds.Y));
    }

    [Fact]
    public void Distribute_Vertically_SpacesThemOneAboveTheOther()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(300, 170);
        AddShape(500, 400);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.DistributeVertically);

        // Assert
        Assert.Equal([100, 250, 400], Diagram.Shapes.Select(shape => shape.Bounds.Y));
    }

    [Fact]
    public void Align_AGroup_MovesAsOne()
    {
        // Arrange
        AddShape(300, 100);
        AddShape(400, 200);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        AddShape(100, 400);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.AlignLeft);

        // Assert: the group's left edge, not each of its shapes'
        Assert.Equal([100, 200, 100], Diagram.Shapes.Select(shape => shape.Bounds.X));
    }

    [Fact]
    public void Align_AShapeWithItsXLocked_StaysWhereItIs()
    {
        // Arrange
        AddShape(300, 100);
        _view.ToggleLock(DiagramLock.X, isLocked: true);
        AddShape(100, 300);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.AlignRight);

        // Assert
        Assert.Equal([300, 300], Diagram.Shapes.Select(shape => shape.Bounds.X));
    }

    // A shape at (200, 200), one outside at (600, 200), and a container at (150, 150), 300 by 250, around the first
    private (DiagramShapeModel Inside, DiagramShapeModel Outside, DiagramShapeModel Container) ContainerAroundAShape()
    {
        DiagramShapeModel inside = AddShape(200, 200);
        DiagramShapeModel outside = AddShape(600, 200);

        _view.Tool(DiagramTool.Container);
        _view.Drag(150, 150, 450, 400, alt: true);

        return (inside, outside, Diagram.Shapes.Single(shape => shape.Kind == DiagramShapeKind.Container));
    }

    private DiagramShapeModel ShapeOf(DiagramShapeModel shape) => Diagram.Shapes.Single(s => s.Id == shape.Id);

    [Fact]
    public void Container_DrawnAroundAShape_GoesUnderIt_AndIsSelected()
    {
        // Act
        (DiagramShapeModel inside, _, DiagramShapeModel container) = ContainerAroundAShape();

        // Assert: under the first shape it's around, so it doesn't hide it
        Assert.Equal([container.Id, inside.Id], Diagram.Shapes.Take(2).Select(shape => shape.Id));
        Assert.Equal(Box(150, 150, 300, 250), container.Bounds);
        Assert.Equal([container.Id], _presenter.SelectedShapeIds);
        Assert.Equal("Container", _view.Properties!.Title);
    }

    [Fact]
    public void Container_DraggedByItsTitle_TakesWhatsInIt_NotWhatsOutside()
    {
        // Arrange
        (DiagramShapeModel inside, DiagramShapeModel outside, DiagramShapeModel container) = ContainerAroundAShape();
        _view.Click(800, 800);

        // Act
        _view.Drag(160, 160, 260, 180, alt: true);

        // Assert
        Assert.Equal(Box(250, 170, 300, 250), ShapeOf(container).Bounds);
        Assert.Equal(Box(300, 220, 100, 50), ShapeOf(inside).Bounds);
        Assert.Equal(outside.Bounds, ShapeOf(outside).Bounds);
    }

    [Fact]
    public void Container_APressInsideIt_StartsASelectionBox_OverWhatsInIt()
    {
        // Arrange
        (DiagramShapeModel inside, _, _) = ContainerAroundAShape();
        _view.Click(800, 800);
        DiagramModel before = Diagram;

        // Act
        _view.Drag(180, 190, 330, 270);

        // Assert
        Assert.Same(before, Diagram);
        Assert.Equal([inside.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void Container_Nudged_TakesWhatsInIt_ButScaled_LeavesIt()
    {
        // Arrange
        (DiagramShapeModel inside, _, DiagramShapeModel container) = ContainerAroundAShape();

        // Act / Assert
        _view.Nudge(10, 0);
        Assert.Equal(210, ShapeOf(inside).Bounds.X);

        _view.Drag(460, 275, 560, 275, alt: true);
        Assert.Equal(Box(160, 150, 400, 250), ShapeOf(container).Bounds);
        Assert.Equal(210, ShapeOf(inside).Bounds.X);
    }

    [Fact]
    public void Container_Copied_TakesWhatsInIt()
    {
        // Arrange
        ContainerAroundAShape();

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert: the copy of the container under the copy of what's in it
        Assert.Equal(5, Diagram.Shapes.Count);
        Assert.Equal(
            [DiagramShapeKind.Container, DiagramShapeKind.Rectangle],
            Diagram.Shapes.Skip(3).Select(shape => shape.Kind));
        Assert.Equal(Box(220, 220, 100, 50), Diagram.Shapes[^1].Bounds);
    }

    [Fact]
    public void TextAlignment_GoesToTheSelection_AndToWhatComesNext_AsOneStep()
    {
        // Arrange
        AddShape(100, 100);
        Assert.Equal(DiagramTextAlignment.Center, _view.Properties!.TextAlignment);

        // Act
        _view.SelectTextAlignment(DiagramTextAlignment.Left);
        AddShape(400, 100);

        // Assert
        Assert.All(Diagram.Shapes, shape => Assert.Equal(DiagramTextAlignment.Left, shape.Style.TextAlignment));
        Assert.Equal(DiagramTextAlignment.Left, _view.Properties!.TextAlignment);
        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(DiagramTextAlignment.Center, Assert.Single(Diagram.Shapes).Style.TextAlignment);
    }

    [Fact]
    public void Container_TitleFill_IsItsOwn_AndShowsOnlyForContainers()
    {
        // Arrange
        (DiagramShapeModel inside, _, DiagramShapeModel container) = ContainerAroundAShape();
        Color blue = Color.FromArgb(0, 120, 212);
        Assert.Equal(Color.Empty, _view.Properties!.TitleFill);

        // Act
        _view.SelectColor(DiagramColorTarget.TitleFill, blue);
        _view.RequestMoreColors(DiagramColorTarget.TitleFill);

        // Assert: the fill of its inside stays as it was
        Assert.Equal(blue, ShapeOf(container).Style.TitleFill);
        Assert.Equal(container.Style.Fill, ShapeOf(container).Style.Fill);
        Assert.Equal(blue, _view.Properties!.TitleFill);
        Assert.Equal(blue, _view.AskedColorFrom);

        _view.Click(inside.Bounds.X + 5, inside.Bounds.Y + 5);
        Assert.Null(_view.Properties!.TitleFill);
    }

    [Fact]
    public void Container_TitleFillOfNone_IsKept_AndShowsAsSuch()
    {
        // Arrange
        (_, _, DiagramShapeModel container) = ContainerAroundAShape();

        // Act
        _view.SelectColor(DiagramColorTarget.TitleFill, DiagramStyleModel.NoTitleFill);

        // Assert: not made opaque, as a color picked is
        Assert.Equal(DiagramStyleModel.NoTitleFill, ShapeOf(container).Style.TitleFill);
        Assert.Equal(DiagramStyleModel.NoTitleFill, _view.Properties!.TitleFill);
    }

    [Fact]
    public void Corners_TheTopAndTheBottomOnes_ChangeApart()
    {
        // Arrange
        (_, _, DiagramShapeModel container) = ContainerAroundAShape();
        Assert.Equal((0, 0), (_view.Properties!.CornerRadius, _view.Properties.BottomCornerRadius));

        // Act / Assert
        _view.EditCornerRadius(12);
        Assert.Equal((12, 0), (_view.Properties!.CornerRadius, _view.Properties.BottomCornerRadius));

        _view.EditBottomCornerRadius(30);
        _view.EditCornerRadius(20);
        Assert.Equal((20, 30), (_view.Properties!.CornerRadius, _view.Properties.BottomCornerRadius));
        Assert.Equal((20, 30), (ShapeOf(container).CornerRadius, ShapeOf(container).BottomCornerRadius));

        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal((12, 0), (ShapeOf(container).CornerRadius, ShapeOf(container).BottomCornerRadius));
    }

    [Fact]
    public void Corners_ARoundedRectangleFromBefore_KeepsItsBottomCorners_WhenItsTopOnesChange()
    {
        // Arrange: no radius of its own, so 12 all around
        _view.Tool(DiagramTool.RoundedRectangle);
        _view.Drag(100, 100, 300, 200);

        // Act
        _view.EditCornerRadius(0);

        // Assert
        Assert.Equal((0, 12), (Diagram.Shapes[0].CornerRadius, Diagram.Shapes[0].BottomCornerRadius));
    }

    [Fact]
    public void Container_WithABiggerTitle_TypesItInItsTallerBand()
    {
        // Arrange
        ContainerAroundAShape();
        _view.SelectFontSize(32);

        // Act: below a band of 32, in one of 52
        _view.DoubleClick(300, 190);

        // Assert
        Assert.Equal(Box(150, 150, 300, 52), _view.TextBounds);
    }

    [Fact]
    public void Container_DoubleClickOnItsTitle_TypesItInItsBand()
    {
        // Arrange
        ContainerAroundAShape();

        // Act
        _view.DoubleClick(300, 160);

        // Assert
        Assert.Equal(Box(150, 150, 300, 32), _view.TextBounds);
    }

    [Fact]
    public void Container_AConnector_CanEndAnywhereOnIt()
    {
        // Arrange
        (_, DiagramShapeModel outside, DiagramShapeModel container) = ContainerAroundAShape();

        // Act
        _view.Tool(DiagramTool.Connector);
        _view.Drag(650, 225, 420, 350);

        // Assert
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal((outside.Id, container.Id), (connector.FromShapeId, connector.ToShapeId));
    }

    [Fact]
    public void Container_Aligned_TakesWhatsInIt()
    {
        // Arrange
        (DiagramShapeModel inside, DiagramShapeModel outside, _) = ContainerAroundAShape();
        _view.Click(800, 800);
        _view.Click(300, 160);
        _view.Click(650, 225, shift: true);

        // Act
        _view.Command(DiagramCommand.AlignRight);

        // Assert: the container's right edge goes to the other shape's, 250 further
        Assert.Equal(450, ShapeOf(inside).Bounds.X);
        Assert.Equal(600, ShapeOf(outside).Bounds.X);
    }

    [Theory]
    [InlineData(DiagramCommand.AlignLeft, 1)]
    [InlineData(DiagramCommand.DistributeHorizontally, 2)]
    public void Arrange_WithTooFewSelected_DoesNothing(DiagramCommand command, int count)
    {
        // Arrange
        for (int i = 0; i < count; i++)
        {
            AddShape(100 + i * 200, 100 + i * 100);
        }

        _view.Command(DiagramCommand.SelectAll);
        DiagramModel before = Diagram;

        // Act
        _view.Command(command);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void RightClick_OnAConnector_SelectsIt()
    {
        // Arrange
        DiagramShapeModel from = AddShape(100, 100);
        DiagramShapeModel to = AddShape(400, 100);
        Connect(from, to);
        ClickEmpty();

        // Act
        _view.RightClick(300, 125);

        // Assert
        Assert.NotNull(_view.ContextMenu);
        _view.Command(DiagramCommand.Delete);
        Assert.Empty(Diagram.Connectors);
        Assert.Equal(2, Diagram.Shapes.Count);
    }

    [Fact]
    public void RightClick_OnAnEmptySpot_ShowsNoMenu_AndKeepsTheSelection()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.RightClick(5000, 5000);

        // Assert
        Assert.Null(_view.ContextMenu);
        _view.Command(DiagramCommand.Delete);
        Assert.Empty(Diagram.Shapes);
    }

    [Fact]
    public void RightClick_OnSeveralShapes_CanGroupThem_ButNotUngroup()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.RightClick(120, 120);

        // Assert
        DiagramContextMenuModel menu = _view.ContextMenu!.Value.Menu;
        Assert.True(menu.CanGroup);
        Assert.False(menu.CanUngroup);
    }

    [Fact]
    public void RightClick_OnAGroup_CanUngroupIt_ButNotGroupItAgain()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        ClickEmpty();

        // Act: one shape of the group selects it all
        _view.RightClick(120, 120);

        // Assert
        DiagramContextMenuModel menu = _view.ContextMenu!.Value.Menu;
        Assert.False(menu.CanGroup);
        Assert.True(menu.CanUngroup);
    }

    [Fact]
    public void RightClick_OnAGroupAndAnotherShape_CanGroupThemAll_AndUngroup()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        AddShape(700, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.RightClick(720, 120);

        // Assert
        DiagramContextMenuModel menu = _view.ContextMenu!.Value.Menu;
        Assert.True(menu.CanGroup);
        Assert.True(menu.CanUngroup);
    }

    [Fact]
    public void Group_OfWhatsOneGroupAlready_ChangesNothingToUndo()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        DiagramModel grouped = Diagram;

        // Act
        _view.Command(DiagramCommand.Group);

        // Assert: one undo goes back to before the first group
        Assert.Same(grouped, Diagram);
        _view.Command(DiagramCommand.Undo);
        Assert.All(Diagram.Shapes, shape => Assert.Null(shape.GroupId));
    }

    [Fact]
    public void RightClick_AfterCopyingAStyle_CanPasteIt()
    {
        // Arrange
        AddShape(100, 100);
        _view.Command(DiagramCommand.CopyStyle);
        AddShape(400, 100);

        // Act
        _view.RightClick(120, 120);

        // Assert
        Assert.True(_view.ContextMenu!.Value.Menu.CanPasteStyle);
    }

    [Fact]
    public void MoreColors_UsesWhatThePickerGives_AndCancelKeepsIt()
    {
        // Arrange
        AddShape(100, 100);
        DiagramStyleModel before = Diagram.Shapes[0].Style;

        // Act & Assert
        _view.RequestMoreColors(DiagramColorTarget.Line);
        Assert.Equal(before, Diagram.Shapes[0].Style);

        _view.ColorToPick = Color.Teal;
        _view.RequestMoreColors(DiagramColorTarget.Line);
        Assert.Equal(Color.Teal.ToArgb(), Diagram.Shapes[0].Style.Line.ToArgb());
    }

    [Fact]
    public void Routing_And_Heads_ApplyToTheSelectedConnector_AndToNewOnes()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        ClickEmpty();
        _view.Click(300, 125);

        // Act
        _view.SelectRouting(DiagramRouting.Straight);
        _view.SelectHeads(DiagramArrowHeads.Both);

        // Assert
        Assert.Equal(
            (DiagramRouting.Straight, DiagramArrowHeads.Both),
            (Diagram.Connectors[0].Routing, Diagram.Connectors[0].Heads));
        Assert.Equal((DiagramRouting.Straight, DiagramArrowHeads.Both), (_view.ShownRouting, _view.ShownHeads));

        // Act
        Connect(b, a);

        // Assert
        Assert.Equal(DiagramArrowHeads.Both, Diagram.Connectors[1].Heads);
    }

    [Fact]
    public void CopyPaste_MakesCopiesWithNewIds_AndTheConnectorsBetweenThem()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(4, Diagram.Shapes.Count);
        Assert.Equal(2, Diagram.Connectors.Count);
        Assert.Equal(Diagram.Shapes.Count, Diagram.Shapes.Select(shape => shape.Id).Distinct().Count());
        Assert.Equal(Moved(a.Bounds, 20), Diagram.Shapes[2].Bounds);
        Assert.Equal(
            (Diagram.Shapes[2].Id, Diagram.Shapes[3].Id),
            (Diagram.Connectors[1].FromShapeId, Diagram.Connectors[1].ToShapeId));
        Assert.Equal([Diagram.Shapes[2].Id, Diagram.Shapes[3].Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void CopyPaste_AConnectorWithOnlyOneOfItsShapes_IsLeftOut()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        Connect(a, b);
        ClickEmpty();
        _view.Click(120, 120);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(3, Diagram.Shapes.Count);
        Assert.Single(Diagram.Connectors);
    }

    [Fact]
    public void Paste_Again_LandsFurtherAway()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(Moved(a.Bounds, 40), Diagram.Shapes[2].Bounds);
    }

    private const string Icon =
        """<svg xmlns="http://www.w3.org/2000/svg" width="18" height="18"><rect width="18" height="18"/></svg>""";

    private const string Banner = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 100"/>""";

    [Fact]
    public void InsertImage_AddsEachInARow_OnTheGridWhereTheMouseWas_SelectedAndUndoneAtOnce()
    {
        // Arrange
        _store.Images[@"C:\icons\vm.svg"] = Icon;
        _store.Images[@"C:\icons\banner.svg"] = Banner;
        _view.ImagesToInsert = [@"C:\icons\vm.svg", @"C:\icons\banner.svg"];
        _view.Hover(203, 97);

        // Act
        _view.Command(DiagramCommand.InsertImage);

        // Assert: a small icon is made larger, keeping its proportions
        Assert.All(Diagram.Shapes, shape => Assert.Equal(DiagramShapeKind.Image, shape.Kind));
        Assert.Equal(Box(200, 100, 64, 64), Diagram.Shapes[0].Bounds);
        Assert.Equal(Box(284, 100, 200, 100), Diagram.Shapes[1].Bounds);
        Assert.Equal(DiagramSvgImage.Prepare(Icon), Diagram.Shapes[0].Image);
        Assert.Equal("2 shapes", _view.Properties!.Title);

        _view.Command(DiagramCommand.Undo);
        Assert.Empty(Diagram.Shapes);
    }

    [Fact]
    public void InsertImage_AFileThatIsntAnImage_IsReported_AndTheOthersAreInserted()
    {
        // Arrange
        _store.Images[@"C:\icons\notes.svg"] = "not markup";
        _store.Images[@"C:\icons\vm.svg"] = Icon;
        _view.ImagesToInsert = [@"C:\icons\notes.svg", @"C:\icons\gone.svg", @"C:\icons\vm.svg"];

        // Act
        _view.Command(DiagramCommand.InsertImage);

        // Assert
        Assert.Single(Diagram.Shapes);
        Assert.Contains("notes.svg: This isn't an SVG image.", _view.Error);
        Assert.Contains("gone.svg: It isn't there.", _view.Error);
    }

    [Fact]
    public void InsertImage_Cancelled_AddsNothing()
    {
        // Act
        _view.Command(DiagramCommand.InsertImage);

        // Assert
        Assert.Empty(Diagram.Shapes);
        Assert.False(_view.CanUndo);
        Assert.Null(_view.Error);
    }

    [Fact]
    public void Drop_InsertsTheImagesWhereTheyWereDropped()
    {
        // Arrange
        _store.Images[@"C:\icons\vm.svg"] = Icon;

        // Act
        _view.Drop(398, 51, @"C:\icons\vm.svg");

        // Assert
        Assert.Equal(Box(400, 50, 64, 64), Assert.Single(Diagram.Shapes).Bounds);
    }

    [Fact]
    public void Paste_SvgMarkup_InsertsItAsAnImage()
    {
        // Arrange
        _view.Clipboard = "\n  " + Banner;
        _view.Hover(100, 100);

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        DiagramShapeModel image = Assert.Single(Diagram.Shapes);
        Assert.Equal(DiagramShapeKind.Image, image.Kind);
        Assert.Equal(Box(100, 100, 200, 100), image.Bounds);
    }

    [Fact]
    public void Paste_OtherMarkup_DoesNothing()
    {
        // Arrange
        _view.Clipboard = "<p>Hello</p>";

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Empty(Diagram.Shapes);
        Assert.Null(_view.Error);
    }

    [Fact]
    public void Image_HasNoFillBorderOrCorners_AndCopiesKeepItsImage()
    {
        // Arrange
        _store.Images["a.svg"] = Icon;
        _view.ImagesToInsert = ["a.svg"];
        _view.Command(DiagramCommand.InsertImage);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal("Image", _view.Properties!.Title);
        Assert.Null(_view.Properties.Fill);
        Assert.Null(_view.Properties.Line);
        Assert.Null(_view.Properties.CornerRadius);
        Assert.Equal(Diagram.Shapes[0].Image, Diagram.Shapes[1].Image);
    }

    [Fact]
    public void Image_DoubleClick_TypesItsTextUnderIt()
    {
        // Arrange
        _store.Images["a.svg"] = Icon;
        _view.ImagesToInsert = ["a.svg"];
        _view.Command(DiagramCommand.InsertImage);

        // Act
        _view.DoubleClick(30, 30);

        // Assert: as wide as a name under an icon can be
        Assert.Equal(64, _view.TextBounds!.Value.Top);
        Assert.Equal(160, _view.TextBounds.Value.Width);
        Assert.Equal(32 - 80, _view.TextBounds.Value.Left);
    }

    [Theory]
    [InlineData(200, 150, 300, 175, 100, 100, 200, 100)]
    [InlineData(200, 125, 300, 125, 100, 100, 200, 100)]
    [InlineData(100, 125, 0, 125, 0, 100, 200, 100)]
    [InlineData(150, 150, 150, 200, 100, 100, 200, 100)]
    public void LockProportions_ThenScale_ByACornerOrASide_KeepsThem(
        int fromX,
        int fromY,
        int toX,
        int toY,
        int x,
        int y,
        int width,
        int height)
    {
        // Arrange: 100 by 50
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.AspectRatio, isLocked: true);

        // Act
        _view.Drag(fromX, fromY, toX, toY, alt: true);

        // Assert: a side grows the other side too; a left edge leaves the right one where it was
        Assert.Equal(Box(x, y, width, height), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void LockProportions_ThenTypeTheWidth_ChangesTheHeightToo()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.AspectRatio, isLocked: true);

        // Act
        _view.EditBounds(100, 100, 50, 50);

        // Assert
        Assert.Equal(Box(100, 100, 50, 25), Diagram.Shapes[0].Bounds);
        Assert.Equal(DiagramLock.AspectRatio, _view.Properties!.Locks);
    }

    [Fact]
    public void LockProportions_AndTheWidth_LeavesTheSizeAsItIs()
    {
        // Arrange
        AddShape(100, 100);
        _view.ToggleLock(DiagramLock.AspectRatio, isLocked: true);
        _view.ToggleLock(DiagramLock.Width, isLocked: true);
        DiagramModel before = Diagram;

        // Act
        _view.Drag(150, 150, 150, 200, alt: true);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Image_IsInsertedWithItsProportionsLocked_AndCanBeReset()
    {
        // Arrange
        _store.Images["a.svg"] = Icon;
        _view.ImagesToInsert = ["a.svg"];
        _view.Command(DiagramCommand.InsertImage);
        Assert.Equal(DiagramLock.AspectRatio, Diagram.Shapes[0].Locks);
        Assert.True(_view.Properties!.HasImages);
        _view.ToggleLock(DiagramLock.AspectRatio, isLocked: false);
        _view.Drag(64, 64, 164, 94, alt: true);
        Assert.Equal(Box(0, 0, 164, 94), Diagram.Shapes[0].Bounds);

        // Act
        _view.Command(DiagramCommand.ResetSize);

        // Assert
        Assert.Equal(Box(0, 0, 64, 64), Diagram.Shapes[0].Bounds);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(Box(0, 0, 164, 94), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void ResetSize_OfAShapeThatIsntAnImage_DoesNothing()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.Command(DiagramCommand.ResetSize);

        // Assert
        Assert.Same(before, Diagram);
        Assert.False(_view.Properties!.HasImages);
    }

    private void AddToCatalog(string path, string name, string group) =>
        _catalog.Items.Add(new DiagramCatalogImageModel(path, name, group, DiagramSvgImage.Prepare(Icon)));

    [Fact]
    public void Catalog_AnImageInserted_GoesIntoIt_AndShowsFirst_AsUsedLast()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        _store.Images[@"C:\icons\vm.svg"] = Icon;
        _view.ImagesToInsert = [@"C:\icons\vm.svg"];

        // Act
        _view.Command(DiagramCommand.InsertImage);

        // Assert: as read, not as made ready for the diagram
        Assert.Equal([(Icon, "vm.svg")], _catalog.Added);
        Assert.Equal(["Recent", "Inserted"], _view.Catalog!.Select(image => image.Group));
        Assert.All(_view.Catalog!, image => Assert.Equal("vm.svg", image.Path));
    }

    [Fact]
    public void Catalog_SvgTextPasted_GoesIntoIt()
    {
        // Arrange
        _view.Clipboard = Banner;

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal([(Banner, "pasted.svg")], _catalog.Added);
    }

    [Fact]
    public void Catalog_AFileThatIsntAnImage_DoesntGoIntoIt()
    {
        // Arrange
        _store.Images["notes.svg"] = "not markup";
        _view.ImagesToInsert = ["notes.svg"];

        // Act
        _view.Command(DiagramCommand.InsertImage);

        // Assert
        Assert.Empty(_catalog.Added);
    }

    [Fact]
    public void Catalog_ImagesCopiedIn_ShowWhenTheWindowIsBack_InTheirGroups()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        AddToCatalog("Azure/Compute/vm.svg", "Virtual Machine", "Azure/Compute");
        AddToCatalog("Azure/Web/app.svg", "App Service", "Azure/Web");
        Assert.Empty(_view.Catalog!);
        Assert.StartsWith("Images you insert show here", _view.CatalogEmptyText);

        // Act
        _view.ActivateWindow();
        int shows = _view.CatalogShows;
        _view.ActivateWindow();

        // Assert: not again when nothing changed, so the panel keeps its place
        Assert.Equal(["Azure/Compute", "Azure/Web"], _view.Catalog!.Select(image => image.Group));
        Assert.Equal(shows, _view.CatalogShows);
    }

    [Fact]
    public void Catalog_Choosing_InsertsItWhereTheMouseWas_WithItsProportionsLocked_AndMakesItRecent()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        AddToCatalog("Azure/vm.svg", "Virtual Machine", "Azure");
        _view.ActivateWindow();
        _view.Hover(100, 100);

        // Act
        _view.ChooseCatalogImage("Azure/vm.svg");

        // Assert
        DiagramShapeModel image = Assert.Single(Diagram.Shapes);
        Assert.Equal(Box(100, 100, 64, 64), image.Bounds);
        Assert.Equal(DiagramLock.AspectRatio, image.Locks);
        Assert.Equal(["Azure/vm.svg"], _catalog.RecentPaths);
        Assert.Equal(("Recent", "Azure/vm.svg"), (_view.Catalog![0].Group, _view.Catalog[0].Path));
    }

    [Fact]
    public void Catalog_Dropped_IsInsertedWhereItWasDropped()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        AddToCatalog("vm.svg", "vm", "Inserted");
        _view.ActivateWindow();

        // Act
        _view.DropCatalogImage(302, 199, "vm.svg");

        // Assert
        Assert.Equal(Box(300, 200, 64, 64), Assert.Single(Diagram.Shapes).Bounds);
    }

    [Fact]
    public void Catalog_AnImageNotShown_IsntInserted()
    {
        // Arrange
        AddToCatalog("vm.svg", "vm", "Inserted");

        // Act: the panel hasn't shown it yet
        _view.ChooseCatalogImage("vm.svg");

        // Assert
        Assert.Empty(Diagram.Shapes);
    }

    [Fact]
    public void Catalog_Search_ShowsTheImagesWhoseNameOrGroupHasTheText_WithoutRecent()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        AddToCatalog("Azure/Compute/vm.svg", "Virtual Machine", "Azure/Compute");
        AddToCatalog("Azure/Web/app.svg", "App Service", "Azure/Web");
        AddToCatalog("logo.svg", "logo", "Inserted");
        _catalog.MarkUsed("logo.svg");

        // Act / Assert
        _view.SearchImages(" MACHINE ");
        Assert.Equal(["Azure/Compute/vm.svg"], _view.Catalog!.Select(image => image.Path));

        _view.SearchImages("azure");
        Assert.Equal(2, _view.Catalog!.Count);

        _view.SearchImages("nothing");
        Assert.Empty(_view.Catalog!);
        Assert.Equal("No image has \"nothing\".", _view.CatalogEmptyText);

        _view.SearchImages(string.Empty);
        Assert.Equal("Recent", _view.Catalog![0].Group);
    }

    [Fact]
    public void Catalog_PanelHidden_IsRemembered_AndShowsNothingUntilShownAgain()
    {
        // Arrange
        _view.ToggleImagesPanel(true);
        AddToCatalog("vm.svg", "vm", "Inserted");

        // Act / Assert
        _view.ToggleImagesPanel(false);
        Assert.False(_settings.Saved[^1].IsImagesPanelVisible);

        _view.ActivateWindow();
        Assert.Empty(_view.Catalog!);

        _view.ToggleImagesPanel(true);
        Assert.Single(_view.Catalog!);
    }

    [Fact]
    public void Catalog_Folder_IsOpened()
    {
        // Act
        _view.RequestImagesFolder();

        // Assert
        Assert.Equal(_catalog.Folder, _view.OpenedFolder);
    }

    [Fact]
    public void Paste_SomethingElseOnTheClipboard_DoesNothing()
    {
        // Arrange
        _view.Clipboard = "just some text";

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Empty(Diagram.Shapes);
        Assert.False(_view.CanUndo);
    }

    [Fact]
    public void Cut_CopiesAndRemoves()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Command(DiagramCommand.Cut);

        // Assert
        Assert.Empty(Diagram.Shapes);

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Single(Diagram.Shapes);
    }

    [Fact]
    public void Duplicate_LeavesTheClipboardAlone()
    {
        // Arrange
        AddShape(100, 100);
        _view.Clipboard = "kept";

        // Act
        _view.Command(DiagramCommand.Duplicate);

        // Assert
        Assert.Equal(2, Diagram.Shapes.Count);
        Assert.Equal("kept", _view.Clipboard);
    }

    [Fact]
    public void Duplicate_AddsACopyFurtherAlong_Selected_AndAgainFromTheCopy()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Command(DiagramCommand.Duplicate);
        _view.Command(DiagramCommand.Duplicate);
        _view.Nudge(0, 10);

        // Assert: only the last copy is selected, so only it moved
        Assert.Equal(
            [new Point(100, 100), new Point(120, 120), new Point(140, 150)],
            Diagram.Shapes.Select(shape => shape.Bounds.Location));
    }

    [Fact]
    public void Group_SelectsAndMovesTogether_UntilUngrouped()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.Group);
        ClickEmpty();
        _view.Click(120, 120);

        // Assert
        Assert.Equal([a.Id, b.Id], _presenter.SelectedShapeIds.Order());

        // Act
        _view.Command(DiagramCommand.Ungroup);
        ClickEmpty();
        _view.Click(120, 120);

        // Assert
        Assert.Equal([a.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void Group_OfGroups_NestsThem_AndUngroupGivesThemBackOneLevelAtATime()
    {
        // Arrange: a and b in one group, c and d in another
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(250, 100);
        _view.Click(120, 120, shift: true);
        _view.Command(DiagramCommand.Group);
        DiagramShapeModel c = AddShape(100, 300);
        DiagramShapeModel d = AddShape(250, 300);
        _view.Click(120, 320, shift: true);
        _view.Command(DiagramCommand.Group);

        // Act: both groups in a third
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        ClickEmpty();
        _view.Click(120, 120);

        // Assert: one picks all four
        Assert.Equal([a.Id, b.Id, c.Id, d.Id], _presenter.SelectedShapeIds.Order());

        // Act: ungrouped once, the two groups are back
        _view.Command(DiagramCommand.Ungroup);
        ClickEmpty();
        _view.Click(120, 120);

        // Assert
        Assert.Equal([a.Id, b.Id], _presenter.SelectedShapeIds.Order());

        // Act: and once more, a alone
        _view.Command(DiagramCommand.Ungroup);
        ClickEmpty();
        _view.Click(120, 120);

        // Assert
        Assert.Equal([a.Id], _presenter.SelectedShapeIds);
        Assert.All(Diagram.Shapes.Where(shape => shape.Id is 1 or 2), shape => Assert.Null(shape.InnerGroupIds));
    }

    [Fact]
    public void Paste_OfNestedGroups_KeepsThemNested_AsNewGroups()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(250, 100);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        AddShape(100, 300);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);
        _view.Command(DiagramCommand.Copy);

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert: the copies' groups are none of the originals'
        List<DiagramShapeModel> copies = [.. Diagram.Shapes.Skip(3)];
        HashSet<int> originalGroups =
            [.. Diagram.Shapes.Take(3).SelectMany(shape => (shape.InnerGroupIds ?? []).Append(shape.GroupId!.Value))];
        Assert.Single(copies.Select(shape => shape.GroupId).Distinct());
        Assert.Equal(2, copies.Count(shape => shape.InnerGroupIds is { Count: 1 }));
        Assert.DoesNotContain(copies.SelectMany(shape => (shape.InnerGroupIds ?? []).Append(shape.GroupId!.Value)),
            originalGroups.Contains);

        // And ungrouping a copy gives back its inner group
        _view.Command(DiagramCommand.Ungroup);
        Assert.Equal(2, Diagram.Shapes.Skip(3).Count(shape => shape.GroupId is not null));
    }

    [Fact]
    public void Group_OneShape_DoesNothing()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act
        _view.Command(DiagramCommand.Group);

        // Assert
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void Paste_OfAGroup_IsANewGroup()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);

        // Act
        _view.Command(DiagramCommand.Copy);
        _view.Command(DiagramCommand.Paste);

        // Assert
        Assert.Equal(2, Diagram.Shapes.Select(shape => shape.GroupId).Distinct().Count());
        Assert.Equal(Diagram.Shapes[2].GroupId, Diagram.Shapes[3].GroupId);
    }

    [Fact]
    public void Reorder_BringsToFrontAndSendsToBack()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(100, 100);
        ClickEmpty();

        // The one on top
        _view.Click(120, 120);
        Assert.Equal([b.Id], _presenter.SelectedShapeIds);

        // Act & Assert
        _view.Command(DiagramCommand.SendToBack);
        Assert.Equal([b.Id, a.Id], Diagram.Shapes.Select(shape => shape.Id));

        _view.Command(DiagramCommand.BringToFront);
        Assert.Equal([a.Id, b.Id], Diagram.Shapes.Select(shape => shape.Id));
    }

    [Fact]
    public void AddArrows_ShowAroundTheOneShapeSelected_WhileTheMouseIsNearIt()
    {
        // Arrange: 100 by 50 at 100, 100, selected
        AddShape(100, 100);

        // Act
        _view.Hover(150, 125);
        DiagramAddArrowsModel? near = _view.Scene!.AddArrows;
        _view.Hover(236, 125);
        DiagramAddArrowsModel? onRight = _view.Scene!.AddArrows;
        _view.Hover(600, 600);
        DiagramAddArrowsModel? far = _view.Scene!.AddArrows;

        // Assert: 36 pixels past each edge's middle, the one under the mouse highlighted
        Assert.NotNull(near);
        Assert.Equal(new PointF(236, 125), near.Centers[DiagramSide.Right]);
        Assert.Equal(new PointF(150, 64), near.Centers[DiagramSide.Top]);
        Assert.Null(near.Highlighted);
        Assert.Equal(DiagramSide.Right, onRight!.Highlighted);
        Assert.Null(far);
    }

    [Fact]
    public void AddArrows_NotWithTwoShapesSelected_NorWithNoneSelected()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Hover(150, 125);
        DiagramAddArrowsModel? two = _view.Scene!.AddArrows;
        ClickEmpty();
        _view.Hover(150, 125);

        // Assert
        Assert.Null(two);
        Assert.Null(_view.Scene!.AddArrows);
    }

    [Fact]
    public void ClickOnAnAddArrow_AddsAnEmptyCopy_OneGapAway_Connected_Selected_WithItsTextBeingTyped()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        _view.DoubleClick(150, 125);
        _view.CommitText("Start");
        a = Diagram.Shapes[0];

        // Act
        _view.Hover(236, 125);
        _view.Click(236, 125);
        DiagramRichTextModel? started = _view.TextStarted;
        _view.CommitText("Next");

        // Assert: 60 to the right, lined up, entered from the left, typed into
        DiagramShapeModel copy = Diagram.Shapes[^1];
        Assert.Equal(
            (a.Kind, new Rectangle(260, 100, 100, 50), a.Style, "Next"),
            (copy.Kind, copy.Bounds, copy.Style, copy.Text));
        Assert.Equal(string.Empty, started!.Text);
        DiagramConnectorModel connector = Assert.Single(Diagram.Connectors);
        Assert.Equal(
            (a.Id, copy.Id, DiagramSide.Right, DiagramSide.Left),
            (connector.FromShapeId, connector.ToShapeId, connector.FromSide, connector.ToSide));
        Assert.Equal([copy.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void AddConnected_FromTheKeyboard_GoesOnFromTheNewShape_AndUndoesInSteps()
    {
        // Arrange
        AddShape(100, 100);

        // Act: Ctrl+Alt+Down twice, typing into each
        _view.AddConnected(DiagramSide.Bottom);
        _view.CommitText("Two");
        _view.AddConnected(DiagramSide.Bottom);
        _view.CommitText("Three");

        // Assert: a column, a gap of 60 between each
        Assert.Equal(
            [new Rectangle(100, 100, 100, 50), new Rectangle(100, 210, 100, 50), new Rectangle(100, 320, 100, 50)],
            Diagram.Shapes.Select(shape => shape.Bounds));
        Assert.Equal(2, Diagram.Connectors.Count);
        Assert.All(Diagram.Connectors, connector => Assert.Equal(DiagramSide.Bottom, connector.FromSide));

        // Act / Assert: the text, then the shape and its connector
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(string.Empty, Diagram.Shapes[^1].Text);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(2, Diagram.Shapes.Count);
        Assert.Single(Diagram.Connectors);
    }

    [Fact]
    public void AddConnected_WithNoShapeSelectedAlone_AddsNothing()
    {
        // Arrange
        AddShape(100, 100);
        AddShape(400, 100);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.AddConnected(DiagramSide.Right);
        ClickEmpty();
        _view.AddConnected(DiagramSide.Right);

        // Assert
        Assert.Equal(2, Diagram.Shapes.Count);
        Assert.Empty(Diagram.Connectors);
    }

    [Fact]
    public void AddConnected_AfterAContainer_AddsAPlainBox()
    {
        // Arrange
        _view.Tool(DiagramTool.Container);
        _view.Drag(100, 100, 400, 300);

        // Act
        _view.AddConnected(DiagramSide.Right);

        // Assert: the usual size, its middle on the container's
        DiagramShapeModel added = Diagram.Shapes[^1];
        Assert.Equal(
            (DiagramShapeKind.Rectangle, new Rectangle(460, 170, 120, 60)),
            (added.Kind, added.Bounds));
    }

    [Fact]
    public void Nudge_MovesWhatsSelected()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Nudge(10, -1);

        // Assert
        Assert.Equal(new Point(110, 99), Diagram.Shapes[0].Bounds.Location);
    }

    [Fact]
    public void Zoom_ControlWheel_KeepsThePointUnderTheMouse()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Wheel(150, 125, steps: 3, control: true);
        DiagramViewportModel viewport = _view.Scene!.Viewport;

        // Assert
        Assert.True(viewport.Zoom > 1);
        Assert.Equal(new Point(150, 125), viewport.ToDiagram(new Point(150, 125)));
        Assert.Equal(133, _view.ZoomPercent);
    }

    [Theory]
    [InlineData(100, 400)]
    [InlineData(-100, 25)]
    public void Zoom_StaysInItsRange(float steps, int expectedPercent)
    {
        // Act
        _view.Wheel(0, 0, steps, control: true);

        // Assert
        Assert.Equal(expectedPercent, _view.ZoomPercent);
    }

    [Fact]
    public void Zoom_PointsAreConvertedToTheDiagram()
    {
        // Arrange
        _view.Wheel(0, 0, steps: 100, control: true);

        // Act: at 400%
        _view.Tool(DiagramTool.Rectangle);
        _view.Drag(400, 400, 1200, 800);

        // Assert
        Assert.Equal(Box(100, 100, 200, 100), Diagram.Shapes[0].Bounds);
    }

    [Fact]
    public void ZoomReset_GoesBackTo100()
    {
        // Arrange
        _view.Wheel(0, 0, steps: 5, control: true);

        // Act
        _view.Command(DiagramCommand.ZoomReset);

        // Assert
        Assert.Equal(100, _view.ZoomPercent);
    }

    [Fact]
    public void Pan_DraggingMovesTheView_NotTheShapes()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Drag(120, 120, 220, 170, pan: true);

        // Assert
        Assert.Equal(new Point(100, 50), _view.Scene!.Viewport.Pan);
        Assert.Equal(new Point(100, 100), Diagram.Shapes[0].Bounds.Location);
    }

    [Fact]
    public void Wheel_ScrollsTheView()
    {
        // Act
        _view.Wheel(0, 0, steps: 1);
        Assert.Equal(new Point(0, 40), _view.Scene!.Viewport.Pan);

        _view.Wheel(0, 0, steps: -1, shift: true);

        // Assert
        Assert.Equal(new Point(-40, 40), _view.Scene.Viewport.Pan);
    }

    [Fact]
    public void Cancel_EndsADrag_ThenTheTool_ThenTheSelection()
    {
        // Arrange
        AddShape(100, 100);
        _view.Tool(DiagramTool.Ellipse);
        _view.Press(300, 300);
        _view.Move(400, 400);

        // Act & Assert: the drag
        _view.Command(DiagramCommand.Cancel);
        Assert.Single(_view.Scene!.Diagram.Shapes);
        Assert.Equal(DiagramTool.Ellipse, _view.ShownTool);

        // The tool
        _view.Command(DiagramCommand.Cancel);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
        Assert.NotEmpty(_presenter.SelectedShapeIds);

        // The selection
        _view.Command(DiagramCommand.Cancel);
        Assert.Empty(_presenter.SelectedShapeIds);
    }

    [Fact]
    public void Cursor_ShowsWhatADragWouldDo()
    {
        // Arrange
        AddShape(100, 100);

        // Act & Assert
        _view.Hover(100, 100);
        Assert.Equal(DiagramCursor.SizeTopLeftBottomRight, _view.Cursor);

        _view.Hover(150, 150);
        Assert.Equal(DiagramCursor.SizeVertical, _view.Cursor);

        _view.Hover(150, 125);
        Assert.Equal(DiagramCursor.Move, _view.Cursor);

        _view.Hover(900, 900);
        Assert.Equal(DiagramCursor.Default, _view.Cursor);

        _view.Tool(DiagramTool.Connector);
        _view.Hover(150, 125);
        Assert.Equal(DiagramCursor.Cross, _view.Cursor);
    }

    [Fact]
    public void Save_FirstTime_AsksWhere_ThenSavesThere()
    {
        // Arrange
        AddShape(100, 100);
        Assert.True(_view.HasChanges);
        _view.PathToSave = @"C:\Diagrams\flow.svg";

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Equal(_view.PathToSave, _store.SavedPath);
        Assert.Same(Diagram, _store.Saved);
        Assert.Equal("flow.svg", _view.DocumentName);
        Assert.False(_view.HasChanges);
        Assert.Equal("Diagram.svg", _view.SuggestedName);
    }

    [Fact]
    public void ExportPng_AsksWhereAndHowLarge_ThenExportsTheDiagram()
    {
        // Arrange
        AddShape(100, 100);
        _view.PngToExport = new DiagramPngExportModel(@"C:\out\flow.png", 2);

        // Act
        _view.Command(DiagramCommand.ExportPng);

        // Assert
        Assert.Equal("Diagram.png", _view.SuggestedPngName);
        Assert.Equal((@"C:\out\flow.png", Diagram, 2), _pngExporter.Exported);
        Assert.True(_view.HasChanges);
    }

    [Fact]
    public void ExportPng_ThatFails_SaysWhy()
    {
        // Arrange
        _view.PngToExport = new DiagramPngExportModel(@"C:\out\flow.png", 1);
        _pngExporter.Error = new IOException("The disk is full.");

        // Act
        _view.Command(DiagramCommand.ExportPng);

        // Assert
        Assert.Equal("Could not export flow.png: The disk is full.", _view.Error);
    }

    [Fact]
    public void ExportPdf_AsksWhere_ThenExportsTheDiagram_WhichStaysUnsaved()
    {
        // Arrange
        AddShape(100, 100);
        _view.PathToExport = @"C:\Diagrams\flow.pdf";

        // Act
        _view.Command(DiagramCommand.ExportPdf);

        // Assert
        Assert.Equal("Diagram.pdf", _view.SuggestedPdfName);
        Assert.Equal(@"C:\Diagrams\flow.pdf", _exporter.ExportedPath);
        Assert.Same(Diagram, _exporter.Exported);
        Assert.Null(_store.SavedPath);
        Assert.True(_view.HasChanges);
        Assert.Equal(DiagramEditorPresenter.UntitledName, _view.DocumentName);
    }

    [Fact]
    public void ExportPdf_OfASavedDiagram_SuggestsItsName()
    {
        // Arrange
        _view.PathToSave = @"C:\Diagrams\flow.svg";
        _view.Command(DiagramCommand.Save);

        // Act
        _view.Command(DiagramCommand.ExportPdf);

        // Assert
        Assert.Equal("flow.pdf", _view.SuggestedPdfName);
        Assert.Equal("flow.svg", _view.DocumentName);
    }

    [Fact]
    public void ExportPdf_WhenTheUserCancels_ExportsNothing()
    {
        // Act
        _view.Command(DiagramCommand.ExportPdf);

        // Assert
        Assert.Null(_exporter.ExportedPath);
        Assert.Null(_view.Error);
    }

    [Fact]
    public void ExportPdf_WhenItFails_ShowsWhy()
    {
        // Arrange
        _view.PathToExport = @"C:\Diagrams\flow.pdf";
        _exporter.Error = new UnauthorizedAccessException("Access denied.");

        // Act
        _view.Command(DiagramCommand.ExportPdf);

        // Assert
        Assert.Equal("Could not export flow.pdf: Access denied.", _view.Error);
    }

    [Fact]
    public void Save_Again_DoesntAsk()
    {
        // Arrange
        _view.PathToSave = @"C:\Diagrams\flow.svg";
        _view.Command(DiagramCommand.Save);
        _view.PathToSave = null;
        AddShape(100, 100);

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Equal(@"C:\Diagrams\flow.svg", _store.SavedPath);
        Assert.Same(Diagram, _store.Saved);
    }

    [Fact]
    public void Save_WhenTheUserCancels_KeepsTheChanges()
    {
        // Arrange
        AddShape(100, 100);

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Null(_store.SavedPath);
        Assert.True(_view.HasChanges);
    }

    [Fact]
    public void Save_WhenItFails_ShowsWhy_AndKeepsTheChanges()
    {
        // Arrange
        AddShape(100, 100);
        _view.PathToSave = @"C:\Diagrams\flow.svg";
        _store.SaveError = new IOException("Disk full");

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Contains("Disk full", _view.Error);
        Assert.True(_view.HasChanges);
    }

    /// <summary>Two shapes joined by a connector, the layers panel shown: "Start" at the back, "End" in front.</summary>
    private (DiagramShapeModel Back, DiagramShapeModel Front, DiagramConnectorModel Connector) AddLayers()
    {
        _view.ToggleLayersPanel(true);
        DiagramShapeModel back = AddShape(100, 100);
        _view.DoubleClick(150, 125);
        _view.CommitText("Start");
        DiagramShapeModel front = AddShape(400, 100);
        _view.DoubleClick(450, 125);
        _view.CommitText("End");
        Connect(back, front);

        return (back, front, Diagram.Connectors[0]);
    }

    [Fact]
    public void Palette_IsTheThemesGrid_TheStandardColors_AndNoRecentOnes_WithEveryTheme()
    {
        // Assert: a diagram from before themes is in the default one
        DiagramPaletteModel palette = _view.Palette!;
        Assert.Equal("Office", palette.Theme);
        Assert.Equal(DiagramThemes.All.Select(theme => theme.Name), palette.Themes);
        Assert.Equal(DiagramThemes.Grid(DiagramThemes.Of("Office")), palette.ThemeColors);
        Assert.Equal(DiagramThemes.StandardColors, palette.StandardColors);
        Assert.Empty(palette.RecentColors);
    }

    [Fact]
    public void Theme_ChosenWithThemeColorsInTheDiagram_AsksToApplyThem_AndYesRecolorsIt_InOneStep()
    {
        // Arrange: a shape in the default colors, white inside and text 1 lighter 25% for its border
        AddShape(100, 100);
        DiagramModel before = Diagram;
        _view.ApplyThemeAnswer = true;

        // Act
        _view.SelectTheme("Ocean");

        // Assert
        IReadOnlyList<DiagramSwatchModel> ocean = DiagramThemes.Grid(DiagramThemes.Of("Ocean"));
        Assert.Equal(["Ocean"], _view.ApplyThemeQuestions);
        Assert.Equal("Ocean", Diagram.Theme);
        Assert.Equal(ocean[31].Color, Diagram.Shapes[0].Style.Line);
        Assert.Equal("Ocean", _view.Palette!.Theme);

        // Act / Assert: one step back, with the old theme and colors
        _view.Command(DiagramCommand.Undo);
        Assert.Same(before, Diagram);
        Assert.Equal("Office", _view.Palette!.Theme);
    }

    [Fact]
    public void Theme_AnsweredNo_KeepsTheColors_ButTheDiagramHasIt_AndWhatsDrawnNextGetsItsColors()
    {
        // Arrange
        DiagramShapeModel shape = AddShape(100, 100);
        _view.ApplyThemeAnswer = false;

        // Act
        _view.SelectTheme("Earth");
        ClickEmpty();
        DiagramShapeModel next = AddShape(400, 100);

        // Assert
        Assert.Equal(shape.Style, Diagram.Shapes[0].Style);
        Assert.Equal("Earth", Diagram.Theme);
        IReadOnlyList<DiagramSwatchModel> earth = DiagramThemes.Grid(DiagramThemes.Of("Earth"));
        Assert.Equal(
            (earth[14].Color, earth[44].Color, earth[1].Color),
            (next.Style.Fill, next.Style.Line, next.Style.TextColor));
    }

    [Fact]
    public void Theme_OfADiagramWithoutItsColors_IsntAsked_AndIsKept_ForTheFileAndForNewDiagrams()
    {
        // Act: an empty diagram, then a new one
        _view.SelectTheme("Pastel");

        // Assert
        Assert.Empty(_view.ApplyThemeQuestions);
        Assert.Equal("Pastel", Diagram.Theme);
        Assert.Equal("Pastel", DiagramJson.Read(DiagramJson.Write(Diagram)).Theme);
        Assert.Equal("Pastel", _settings.Saved[^1].Theme);
        (FakeView view, DiagramEditorPresenter presenter) = NewEditor(_settings.Saved[^1]);
        Assert.Equal("Pastel", presenter.Diagram.Theme);
        Assert.Equal("Pastel", view.Palette!.Theme);
    }

    [Fact]
    public void RecentColors_AreColorsTheMenusDontOffer_NewestFirst_TenAtMost_AndKept()
    {
        // Arrange
        AddShape(100, 100);
        Color own = Color.FromArgb(255, 1, 2, 3);

        // Act: a theme color, then eleven of their own, then the first again
        _view.SelectColor(DiagramColorTarget.Fill, DiagramThemes.Grid(DiagramThemes.Of("Office"))[24].Color);
        for (int i = 0; i < 11; i++)
        {
            _view.SelectColor(DiagramColorTarget.Line, Color.FromArgb(255, 10, 20, i));
        }

        _view.SelectColor(DiagramColorTarget.Text, own);

        // Assert
        IReadOnlyList<DiagramSwatchModel> recent = _view.Palette!.RecentColors;
        Assert.Equal(DiagramEditorPresenter.MaxRecentColors, recent.Count);
        Assert.Equal(own, recent[0].Color);
        Assert.Equal(Color.FromArgb(255, 10, 20, 10), recent[1].Color);
        Assert.DoesNotContain(recent, swatch => swatch.Color == Color.FromArgb(255, 10, 20, 0));
        Assert.Equal(recent.Select(swatch => swatch.Color), _settings.Saved[^1].RecentColors!);
    }

    [Fact]
    public void ScreenColor_Picked_IsUsedForWhatItWasFor_AndIsRecent_AndCancelledDoesNothing()
    {
        // Arrange
        AddShape(100, 100);
        DiagramModel before = Diagram;

        // Act / Assert: cancelled
        _view.RequestScreenColor(DiagramColorTarget.Fill);
        Assert.Same(before, Diagram);

        // Act
        _picker.ToPick = Color.FromArgb(255, 200, 40, 40);
        _view.RequestScreenColor(DiagramColorTarget.Fill);

        // Assert
        Assert.Equal(Color.FromArgb(255, 200, 40, 40), Diagram.Shapes[0].Style.Fill);
        Assert.Equal(Color.FromArgb(255, 200, 40, 40), _view.Palette!.RecentColors[0].Color);
    }

    [Fact]
    public void LayerHidden_IsShownInItsRow_CantBeClickedOrSelected_AndIsOneStepToUndo()
    {
        // Arrange: the front one selected
        (DiagramShapeModel back, DiagramShapeModel front, _) = AddLayers();
        _view.SelectLayers(front.Id);

        // Act
        _view.ToggleHidden(front.Id);

        // Assert: no longer selected, nor drawn, nor picked by a click or a row
        Assert.True(Diagram.Shapes.Single(shape => shape.Id == front.Id).IsHidden);
        Assert.True(_view.Layers!.Single(layer => layer.Id == front.Id).IsHidden);
        Assert.Empty(_presenter.SelectedShapeIds);
        Assert.DoesNotContain(Diagram.Visible().Shapes, shape => shape.Id == front.Id);
        Assert.Empty(Diagram.Visible().Connectors);
        _view.Click(450, 125);
        Assert.Empty(_presenter.SelectedShapeIds);
        _view.SelectLayers(front.Id, back.Id);
        Assert.Equal([back.Id], _presenter.SelectedShapeIds);
        _view.Command(DiagramCommand.SelectAll);
        Assert.DoesNotContain(front.Id, _presenter.SelectedShapeIds);

        // Act / Assert: back again
        _view.Command(DiagramCommand.Undo);
        Assert.False(Diagram.Shapes.Single(shape => shape.Id == front.Id).IsHidden);
    }

    [Fact]
    public void LayerLocked_LetsClicksThroughToWhatsBehind_ButItsRowStillSelectsIt()
    {
        // Arrange: a small shape on a large one
        DiagramShapeModel back = AddShape(100, 100, 300, 200);
        DiagramShapeModel front = AddShape(150, 150, 60, 40);
        _view.ToggleLayersPanel(true);

        // Act
        _view.ToggleLocked(front.Id);
        ClickEmpty();
        _view.Click(170, 170);

        // Assert: the click picks the one behind; a selection box and Select all leave it out
        Assert.True(_view.Layers!.Single(layer => layer.Id == front.Id).IsLocked);
        Assert.Equal([back.Id], _presenter.SelectedShapeIds);
        ClickEmpty();
        _view.Drag(50, 50, 500, 500);
        Assert.Equal([back.Id], _presenter.SelectedShapeIds);
        _view.Command(DiagramCommand.SelectAll);
        Assert.Equal([back.Id], _presenter.SelectedShapeIds);

        // Its row selects it, to change it
        _view.SelectLayers(front.Id);
        Assert.Equal([front.Id], _presenter.SelectedShapeIds);
        Assert.Contains(Diagram.Visible().Shapes, shape => shape.Id == front.Id);
    }

    [Fact]
    public void Recent_OpenedAndSavedDiagrams_AreFirst_TenAtMost_AndKept()
    {
        // Act: twelve opened, then one saved as
        for (int i = 1; i <= 12; i++)
        {
            _view.PathToOpen = $@"C:\Work\d{i}.svg";
            _view.Command(DiagramCommand.Open);
        }

        AddShape(100, 100);
        _view.PathToSave = @"C:\Work\saved.svg";
        _view.Command(DiagramCommand.SaveAs);

        // Assert
        IReadOnlyList<string> files = _settings.Saved[^1].RecentFiles!;
        Assert.Equal(DiagramEditorPresenter.MaxRecentFiles, files.Count);
        Assert.Equal([@"C:\Work\saved.svg", @"C:\Work\d12.svg"], files.Take(2));
        Assert.Equal(new DiagramRecentModel(@"saved.svg  —  C:\Work", @"C:\Work\saved.svg", null), _view.Recent[0]);
    }

    [Fact]
    public void Recent_ListsUnsavedChangesFirst_AndChoosingThemRecoversThemHere()
    {
        // Arrange: unsaved changes left from before
        var shape = new DiagramShapeModel(
            1,
            DiagramShapeKind.Rectangle,
            new Rectangle(0, 0, 9, 9),
            "kept",
            new DiagramStyleModel(Color.White, Color.Black, 2, false, Color.Black, 14));
        var left = new DiagramRecoveryModel(
            "old",
            null,
            null,
            new DiagramModel([shape], []),
            new DateTime(2026, 11, 14, 9, 0, 0, DateTimeKind.Utc));
        _recovery.Leave(left);
        _view.ActivateWindow();

        // Act
        DiagramRecentModel item = _view.Recent[0];
        _view.ChooseRecent(item);

        // Assert
        Assert.Equal("old", item.RecoveryId);
        Assert.StartsWith("Unsaved: Untitled, ", item.Text);
        Assert.Equal("kept", Assert.Single(Diagram.Shapes).Text);
        Assert.DoesNotContain(_view.Recent, recent => recent.RecoveryId is not null);
    }

    [Fact]
    public void Recent_AFileThatsGone_SaysSo_AndLeavesTheList()
    {
        // Arrange
        _view.PathToOpen = @"C:\Work\gone.svg";
        _view.Command(DiagramCommand.Open);
        _store.LoadError = new FileNotFoundException("It isn't there.");
        _store.Version = null;

        // Act
        _view.ChooseRecent(_view.Recent[0]);

        // Assert
        Assert.Contains("It isn't there.", _view.Error);
        Assert.Empty(_view.Recent);
        Assert.Empty(_settings.Saved[^1].RecentFiles!);
    }

    [Fact]
    public void Layers_AreShownFrontFirst_TheConnectorsBeforeTheShapes_WithTheirKindAndText()
    {
        // Act
        (DiagramShapeModel back, DiagramShapeModel front, DiagramConnectorModel connector) = AddLayers();

        // Assert
        Assert.True(_settings.Saved[^1].IsLayersPanelVisible);
        Assert.Equal(
            [
                new DiagramLayerModel(connector.Id, "Connector: Start → End", string.Empty, true),
                new DiagramLayerModel(front.Id, "Rectangle: End", string.Empty, false),
                new DiagramLayerModel(back.Id, "Rectangle: Start", string.Empty, false),
            ],
            _view.Layers!);
    }

    [Fact]
    public void Layers_AreToldOnlyOfChanges_NotOfEveryMouseMove()
    {
        // Arrange
        AddLayers();
        int shown = _view.LayersShownCount;

        // Act
        _view.Hover(700, 400);
        _view.Hover(710, 410);

        // Assert
        Assert.Equal(shown, _view.LayersShownCount);
    }

    [Fact]
    public void Layers_HiddenPanel_IsToldNothing()
    {
        // Act
        AddShape(100, 100);

        // Assert
        Assert.Null(_view.Layers);
        Assert.False(_view.LayersPanelShown);
    }

    [Fact]
    public void LayersSelected_SelectsExactlyThose_EvenOneShapeOfAGroup()
    {
        // Arrange
        (DiagramShapeModel back, DiagramShapeModel front, _) = AddLayers();
        _view.Command(DiagramCommand.SelectAll);
        _view.Command(DiagramCommand.Group);

        // Act
        _view.SelectLayers(front.Id);

        // Assert
        Assert.Equal([front.Id], _presenter.SelectedShapeIds);
        Assert.Empty(_presenter.SelectedConnectorIds);

        // Act / Assert: a click on the canvas still takes the whole group, and the panel is told
        ClickEmpty();
        _view.Click(150, 125);
        Assert.Equal([back.Id, front.Id], _view.LayerSelection!.Order());
    }

    [Fact]
    public void Properties_ShowTheNameOfTheOneThingSelected_EmptyForNone_AndNothingForSeveral()
    {
        // Arrange
        (DiagramShapeModel back, _, DiagramConnectorModel connector) = AddLayers();
        _view.RenameLayer(back.Id, "Entry");

        // Act / Assert
        _view.SelectLayers(back.Id);
        Assert.Equal("Entry", _view.Properties!.Name);
        _view.SelectLayers(connector.Id);
        Assert.Equal(string.Empty, _view.Properties!.Name);
        _view.Command(DiagramCommand.SelectAll);
        Assert.Null(_view.Properties!.Name);
    }

    [Fact]
    public void NameEdited_RenamesTheOneThingSelected_AsTheLayersShow_AndEmptyTakesTheNameAway()
    {
        // Arrange
        (_, DiagramShapeModel front, DiagramConnectorModel connector) = AddLayers();
        _view.SelectLayers(connector.Id);

        // Act
        _view.EditName(" Pays ");

        // Assert
        Assert.Equal("Pays", Diagram.Connectors[0].Name);
        Assert.Equal("Pays", _view.Layers![0].Text);
        Assert.Equal("Pays", _view.Properties!.Name);

        // Act / Assert: empty, its kind and text show again; one step to undo each
        _view.EditName(string.Empty);
        Assert.Null(Diagram.Connectors[0].Name);
        _view.Command(DiagramCommand.Undo);
        Assert.Equal("Pays", Diagram.Connectors[0].Name);

        // Act / Assert: with two selected, a name goes to neither
        _view.SelectLayers(connector.Id, front.Id);
        DiagramModel before = Diagram;
        _view.EditName("Both");
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void LayerRenamed_NamesIt_ShownInsteadOfItsText_AndFoundByIt_AndEmptyTakesTheNameAway()
    {
        // Arrange
        (DiagramShapeModel back, _, _) = AddLayers();

        // Act
        _view.RenameLayer(back.Id, "  Entry point ");

        // Assert
        Assert.Equal("Entry point", Diagram.Shapes[0].Name);
        Assert.Equal(new DiagramLayerModel(back.Id, "Entry point", "Entry point", false), _view.Layers![^1]);
        _view.Find("entry");
        Assert.Equal([back.Id], _presenter.SelectedShapeIds);

        // Act / Assert: kept in the file
        Assert.Equal("Entry point", DiagramJson.Read(DiagramJson.Write(Diagram)).Shapes[0].Name);
        _view.RenameLayer(back.Id, " ");
        Assert.Null(Diagram.Shapes[0].Name);
        Assert.Equal("Rectangle: Start", _view.Layers![^1].Text);
    }

    [Fact]
    public void LayersMoved_PutsThemInFrontOfTheRowDroppedOn_AsOneStep()
    {
        // Arrange: a third shape, in front of both
        (DiagramShapeModel back, DiagramShapeModel front, _) = AddLayers();
        DiagramShapeModel top = AddShape(100, 300);

        // Act: the back one dropped above the top one
        _view.MoveLayers(top.Id, back.Id);

        // Assert: drawn last, so in front
        Assert.Equal([front.Id, top.Id, back.Id], Diagram.Shapes.Select(shape => shape.Id));

        // Act / Assert: dropped at the bottom, it's at the back again
        _view.MoveLayers(null, back.Id);
        Assert.Equal([back.Id, front.Id, top.Id], Diagram.Shapes.Select(shape => shape.Id));
        _view.Command(DiagramCommand.Undo);
        Assert.Equal([front.Id, top.Id, back.Id], Diagram.Shapes.Select(shape => shape.Id));
    }

    [Fact]
    public void LayersMoved_AShapeAmongTheConnectors_GoesInFrontOfTheShapes_AndOntoItselfChangesNothing()
    {
        // Arrange
        (DiagramShapeModel back, DiagramShapeModel front, DiagramConnectorModel connector) = AddLayers();
        DiagramModel before = Diagram;

        // Act / Assert: dropped on itself
        _view.MoveLayers(back.Id, back.Id);
        Assert.Same(before, Diagram);

        // Act: above the connector
        _view.MoveLayers(connector.Id, back.Id);

        // Assert
        Assert.Equal([front.Id, back.Id], Diagram.Shapes.Select(shape => shape.Id));
        Assert.Equal([connector.Id], Diagram.Connectors.Select(c => c.Id));
    }

    [Fact]
    public void Autosave_KeepsACopy_OnlyWhileThereAreUnsavedChanges_AndWritesItOnlyWhenTheyChange()
    {
        // Act / Assert: nothing to keep yet
        _view.Tick();
        Assert.Empty(_recovery.Copies);

        // Act: a change
        AddShape(100, 100);
        _view.Tick();
        _view.Tick();

        // Assert: one copy, written once
        DiagramRecoveryModel copy = Assert.Single(_recovery.Copies.Values);
        Assert.Same(Diagram, copy.Diagram);
        Assert.Null(copy.Path);
        Assert.Equal(1, _recovery.Saves);

        // Act: saved, the copy isn't needed
        _view.PathToSave = @"C:\flow.svg";
        _view.Command(DiagramCommand.Save);
        _view.Tick();

        // Assert
        Assert.Empty(_recovery.Copies);

        // Act: another change; the copy knows the file now
        AddShape(400, 100);
        _view.Tick();

        // Assert
        Assert.Equal(@"C:\flow.svg", Assert.Single(_recovery.Copies.Values).Path);
    }

    [Fact]
    public void Autosave_ThatCantWrite_TriesAgainNextTime()
    {
        // Arrange
        AddShape(100, 100);
        _recovery.SaveError = new IOException("disk full");

        // Act
        _view.Tick();
        _recovery.SaveError = null;
        _view.Tick();

        // Assert
        Assert.Single(_recovery.Copies);
    }

    [Theory]
    [InlineData(DiagramSaveChoice.Discard)]
    [InlineData(DiagramSaveChoice.Save)]
    public void Closing_AfterTheUserSaidWhatToDo_DeletesTheCopy(DiagramSaveChoice choice)
    {
        // Arrange
        AddShape(100, 100);
        _view.Tick();
        _view.SaveChoice = choice;
        _view.PathToSave = @"C:\flow.svg";

        // Act
        Assert.False(_view.Close());
        _view.CloseWithSize(800, 600);

        // Assert
        Assert.Empty(_recovery.Copies);
    }

    [Fact]
    public void ClosedWithoutAsking_AsWhenWindowsShutsDown_KeepsAnUpToDateCopy()
    {
        // Arrange: a copy, then another change before the next tick
        AddShape(100, 100);
        _view.Tick();
        AddShape(400, 100);

        // Act: the window doesn't ask, it only closes
        _view.CloseWithSize(800, 600);

        // Assert
        Assert.Equal(2, Assert.Single(_recovery.Copies.Values).Diagram.Shapes.Count);
    }

    [Fact]
    public void Recover_ShowsTheDiagram_WithChangesToSave_ToItsFile_AndKeepsItsCopy()
    {
        // Arrange: a copy left from before, of a file that's still as it was then
        var shape = new DiagramShapeModel(
            1,
            DiagramShapeKind.Rectangle,
            new Rectangle(100, 100, 100, 50),
            "kept",
            new DiagramStyleModel(Color.White, Color.Black, 2, false, Color.Black, 14));
        var left = new DiagramRecoveryModel(
            "old",
            @"C:\flow.svg",
            "1",
            new DiagramModel([shape], []),
            new DateTime(2026, 11, 14, 9, 0, 0, DateTimeKind.Utc));
        _recovery.Leave(left);

        // Act
        _presenter.Recover(left);

        // Assert: it's this window's copy now, and the one it had is gone
        Assert.Equal("kept", Assert.Single(Diagram.Shapes).Text);
        Assert.Equal(("flow.svg", true), (_view.DocumentName, _view.HasChanges));
        Assert.Empty(_recovery.Left());
        Assert.Equal(["old"], _recovery.Copies.Keys);

        // Act: saved to its own file, without asking where
        _view.Command(DiagramCommand.Save);
        _view.Tick();

        // Assert
        Assert.Equal(@"C:\flow.svg", _store.SavedPath);
        Assert.Empty(_recovery.Copies);
    }

    [Fact]
    public void Recover_AFileChangedSinceTheCopy_AsksBeforeReplacingIt()
    {
        // Arrange: the file is at version 2 now
        var left = new DiagramRecoveryModel("old", @"C:\flow.svg", "1", DiagramModel.Empty with { }, DateTime.UtcNow);
        _store.Version = "2";
        _view.OverwriteAnswer = false;
        _presenter.Recover(left);

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Null(_store.SavedPath);
    }

    [Fact]
    public void Open_ReplacesTheDiagram_ClearsUndo_AndShowsItsTopLeft()
    {
        // Arrange
        AddShape(100, 100);
        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Redo);
        _view.SaveChoice = DiagramSaveChoice.Discard;
        _view.PathToOpen = @"C:\Diagrams\other.svg";
        _store.ToLoad = new DiagramModel(
            [new DiagramShapeModel(1, DiagramShapeKind.Ellipse, Box(500, 600, 10, 10), "x", _view.ShownStyle!)],
            []);

        // Act
        _view.Command(DiagramCommand.Open);

        // Assert
        Assert.Same(_store.ToLoad, Diagram);
        Assert.Equal("other.svg", _view.DocumentName);
        Assert.False(_view.HasChanges);
        Assert.False(_view.CanUndo);
        Assert.Empty(_presenter.SelectedShapeIds);
        Assert.Equal(new Point(40, 40), _view.Scene!.Viewport.ToCanvas(new Point(500, 600)));
    }

    [Fact]
    public void Open_AFileThatIsntADiagram_ShowsWhy_AndKeepsTheOne()
    {
        // Arrange
        DiagramShapeModel shape = AddShape(100, 100);
        _view.SaveChoice = DiagramSaveChoice.Discard;
        _view.PathToOpen = @"C:\other.svg";
        _store.LoadError = new InvalidDataException("not a diagram");

        // Act
        _view.Command(DiagramCommand.Open);

        // Assert
        Assert.Contains("not a diagram", _view.Error);
        Assert.Equal(shape.Id, Diagram.Shapes[0].Id);
    }

    [Fact]
    public void Open_AnSvgImageMadeElsewhere_OpensAsANewDiagramHoldingIt()
    {
        // Arrange
        const string icon =
            """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 18 9"><rect width="18" height="9"/></svg>""";
        AddShape(100, 100);
        _view.SaveChoice = DiagramSaveChoice.Discard;
        _view.PathToOpen = @"C:\icons\vm.svg";
        _store.LoadError = new InvalidDataException("wasn't made by the diagram editor");
        _store.Images[@"C:\icons\vm.svg"] = icon;

        // Act
        _view.Command(DiagramCommand.Open);

        // Assert: its own proportions, the shorter side made at least 64
        DiagramShapeModel image = Assert.Single(Diagram.Shapes);
        Assert.Equal(DiagramShapeKind.Image, image.Kind);
        Assert.Equal(new Size(64, 32), image.Bounds.Size);
        Assert.Null(_view.Error);
        Assert.Equal("Untitled", _view.DocumentName);
        Assert.False(_view.HasChanges);
        Assert.Contains((icon, "vm.svg"), _catalog.Added);
    }

    [Fact]
    public void Open_AnSvgImage_KeepsItsOwnSize_UpTo2000()
    {
        // Arrange
        _view.PathToOpen = @"C:\big.svg";
        _store.LoadError = new InvalidDataException("wasn't made by the diagram editor");
        _store.Images[@"C:\big.svg"] =
            """<svg xmlns="http://www.w3.org/2000/svg" width="4000" height="1000"><rect width="9" height="9"/></svg>""";

        // Act
        _view.Command(DiagramCommand.Open);

        // Assert
        Assert.Equal(new Size(2000, 500), Assert.Single(Diagram.Shapes).Bounds.Size);
    }

    [Fact]
    public void CopyPicture_OfTheSelection_OrOfTheWholeDiagram()
    {
        // Arrange
        DiagramShapeModel a = AddShape(100, 100);
        AddShape(400, 100);

        // Act: the second is selected
        _view.Command(DiagramCommand.CopyPicture);
        DiagramModel? selected = _view.Picture;
        ClickEmpty();
        _view.Command(DiagramCommand.CopyPicture);

        // Assert
        Assert.Single(selected!.Shapes);
        Assert.NotEqual(a.Id, selected.Shapes[0].Id);
        Assert.Equal(2, _view.Picture!.Shapes.Count);
        Assert.Null(_view.Clipboard);
    }

    [Fact]
    public void CopyPicture_OfAnEmptyDiagram_DoesNothing()
    {
        // Act
        _view.Command(DiagramCommand.CopyPicture);

        // Assert
        Assert.Null(_view.Picture);
    }

    [Fact]
    public void Status_SaysWhereTheMouseIs_AndWhatsSelected()
    {
        // Arrange
        AddShape(100, 100, 120, 60);

        // Act
        _view.Hover(500, 300);

        // Assert
        Assert.Equal(("500, 300", "1 shape: 120 × 60 at 100, 100"), _view.Status);

        // Act: with a line too, and the mouse off the canvas
        _view.Tool(DiagramTool.Line);
        _view.Drag(300, 400, 400, 400);
        _view.Command(DiagramCommand.SelectAll);
        _view.LeaveCanvas();

        // Assert
        Assert.Equal((string.Empty, "1 shape, 1 line: 300 × 300 at 100, 100"), _view.Status);

        // Act
        ClickEmpty();

        // Assert
        Assert.Equal(string.Empty, _view.Status.Selection);
    }

    [Fact]
    public void Status_WhileDragging_SaysWhereTheSelectionGoes()
    {
        // Arrange
        AddShape(100, 100, 120, 60);

        // Act
        _view.Press(150, 120);
        _view.Move(203, 157, alt: true);

        // Assert
        Assert.Equal("1 shape: 120 × 60 at 153, 137", _view.Status.Selection);
    }

    [Fact]
    public void Find_SelectsWhatHasTheText_InReadingOrder_AndGoesOnFromIt()
    {
        // Arrange: typed in any order, found top to bottom
        DiagramShapeModel lower = AddShape(100, 300);
        _view.DoubleClick(150, 320);
        _view.CommitText("Web server");
        DiagramShapeModel upper = AddShape(100, 100);
        _view.DoubleClick(150, 120);
        _view.CommitText("Database server");
        AddShape(400, 100);

        // Act
        _view.Find("SERVER");

        // Assert
        Assert.Equal([upper.Id], _presenter.SelectedShapeIds);
        Assert.Equal("1 of 2", _view.FindResult);

        // Act / Assert: next, then back to the first after the last
        _view.Find("SERVER", DiagramFindStep.Next);
        Assert.Equal([lower.Id], _presenter.SelectedShapeIds);
        _view.Find("SERVER", DiagramFindStep.Next);
        Assert.Equal([upper.Id], _presenter.SelectedShapeIds);
        _view.Find("SERVER", DiagramFindStep.Previous);
        Assert.Equal([lower.Id], _presenter.SelectedShapeIds);
        Assert.Equal("2 of 2", _view.FindResult);
    }

    [Fact]
    public void Find_NothingWithTheText_SaysSo_AndAnEmptyTextSaysNothing()
    {
        // Arrange
        AddShape(100, 100);

        // Act / Assert
        _view.Find("router");
        Assert.Equal("Not found", _view.FindResult);
        _view.Find(string.Empty);
        Assert.Equal(string.Empty, _view.FindResult);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void BringIntoView_TopLeft_PutsTheDiagramsTopLeftAtTheCanvas_WithTheFilesMargin_AtAnyZoom(float zoom)
    {
        // Arrange: far from the view, and zoomed
        AddShape(3000, 2000);
        AddShape(3300, 2400);
        ClickEmpty();
        _view.Wheel(400, 300, MathF.Log(zoom) / MathF.Log(1.1f), control: true);
        float shown = _view.Scene!.Viewport.Zoom;
        DiagramModel before = Diagram;

        // Act
        _view.BringIntoView(DiagramPlacement.TopLeft);

        // Assert: the first shape's corner 20 diagram pixels from the canvas' corner, the zoom as it was
        DiagramViewportModel viewport = _view.Scene!.Viewport;
        int margin = (int)Math.Round(20 * shown);
        Assert.Equal(shown, viewport.Zoom);
        Point corner = viewport.ToCanvas(new Point(3000, 2000));
        Assert.InRange(corner.X, margin - 1, margin + 1);
        Assert.InRange(corner.Y, margin - 1, margin + 1);
        Assert.Same(before, Diagram);
    }

    [Fact]
    public void BringIntoView_Center_PutsTheDiagramsMiddle_InTheCanvasMiddle()
    {
        // Arrange: from 3000, 2000 to 3400, 2450
        AddShape(3000, 2000);
        AddShape(3300, 2400);
        ClickEmpty();

        // Act: an 800 by 600 canvas
        _view.BringIntoView(DiagramPlacement.Center);

        // Assert
        Assert.Equal(new Point(400, 300), _view.Scene!.Viewport.ToCanvas(new Point(3200, 2225)));
    }

    [Fact]
    public void BringIntoView_WithSomethingSelected_BringsOnlyThat()
    {
        // Arrange: the second shape stays selected
        AddShape(0, 0);
        DiagramShapeModel selected = AddShape(3000, 2000);

        // Act
        _view.BringIntoView(DiagramPlacement.Center);

        // Assert: its middle in the canvas' middle
        Assert.Equal([selected.Id], _presenter.SelectedShapeIds);
        Assert.Equal(new Point(400, 300), _view.Scene!.Viewport.ToCanvas(new Point(3050, 2025)));
    }

    [Fact]
    public void Find_SomethingOutOfView_BringsItIntoTheMiddle()
    {
        // Arrange
        AddShape(3000, 2000);
        _view.DoubleClick(3010, 2010);
        _view.CommitText("far");

        // Act: a canvas 800 by 600
        _view.Find("far");

        // Assert: its middle, (3050, 2025), is the canvas' middle
        Assert.Equal(new Point(400, 300), _view.Scene!.Viewport.ToCanvas(new Point(3050, 2025)));
    }

    [Fact]
    public void Find_AConnectorsLabel()
    {
        // Arrange
        (_, _, _) = AddSelectedConnector();
        _view.EditText("yes");
        ClickEmpty();

        // Act
        _view.Find("YES");

        // Assert
        Assert.Equal([Diagram.Connectors[0].Id], _presenter.SelectedConnectorIds);
        Assert.Empty(_presenter.SelectedShapeIds);
        Assert.Equal("1 of 1", _view.FindResult);
    }

    [Theory]
    [InlineData(DiagramSaveChoice.Cancel, true)]
    [InlineData(DiagramSaveChoice.Discard, false)]
    public void New_WithChanges_Asks(DiagramSaveChoice choice, bool keepsIt)
    {
        // Arrange
        AddShape(100, 100);
        _view.SaveChoice = choice;

        // Act
        _view.Command(DiagramCommand.New);

        // Assert
        Assert.Equal(keepsIt, Diagram.Shapes.Count == 1);
    }

    [Theory]
    [InlineData(DiagramSaveChoice.Cancel, true)]
    [InlineData(DiagramSaveChoice.Discard, false)]
    public void Closing_WithChanges_Asks(DiagramSaveChoice choice, bool expectedCancel)
    {
        // Arrange
        AddShape(100, 100);
        _view.SaveChoice = choice;

        // Act & Assert
        Assert.Equal(expectedCancel, _view.Close());
    }

    [Fact]
    public void Closing_WithChanges_CanSaveFirst_AndStaysOpenIfThatIsCancelled()
    {
        // Arrange
        AddShape(100, 100);
        _view.SaveChoice = DiagramSaveChoice.Save;

        // Act & Assert: no path given, so the save dialog is cancelled
        Assert.True(_view.Close());

        _view.PathToSave = @"C:\Diagrams\flow.svg";
        Assert.False(_view.Close());
        Assert.Equal(_view.PathToSave, _store.SavedPath);
    }

    private void OpenAndChangeADiagram()
    {
        _view.PathToOpen = @"C:\Diagrams\flow.svg";
        _view.Command(DiagramCommand.Open);
        AddShape(100, 100);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Save_AFileChangedElsewhere_AsksFirst(bool overwrite)
    {
        // Arrange: another window saved it
        OpenAndChangeADiagram();
        _store.Version = "2";
        _view.OverwriteAnswer = overwrite;

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Equal(1, _view.OverwriteQuestions);
        Assert.Equal(overwrite ? _view.PathToOpen : null, _store.SavedPath);
        Assert.Equal(!overwrite, _view.HasChanges);
    }

    [Fact]
    public void Save_AFileRemovedElsewhere_AsksFirst()
    {
        // Arrange
        OpenAndChangeADiagram();
        _store.Version = null;

        // Act
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Equal(1, _view.OverwriteQuestions);
    }

    [Fact]
    public void Save_AFileNobodyElseChanged_DoesntAsk_AndNeitherDoesItsOwnSave()
    {
        // Arrange
        OpenAndChangeADiagram();

        // Act: each save changes the file's version, and that's no reason to ask at the next one
        _view.Command(DiagramCommand.Save);
        AddShape(300, 300);
        _view.Command(DiagramCommand.Save);

        // Assert
        Assert.Equal(0, _view.OverwriteQuestions);
        Assert.False(_view.HasChanges);
    }

    [Fact]
    public void SaveAs_AnotherFile_DoesntAskAboutTheOpenOne()
    {
        // Arrange
        OpenAndChangeADiagram();
        _store.Version = "2";
        _view.PathToSave = @"C:\Diagrams\copy.svg";

        // Act
        _view.Command(DiagramCommand.SaveAs);

        // Assert
        Assert.Equal(0, _view.OverwriteQuestions);
        Assert.Equal(_view.PathToSave, _store.SavedPath);
    }

    [Fact]
    public void Closing_ChoosingSave_ThenNotOverwriting_StaysOpen()
    {
        // Arrange
        OpenAndChangeADiagram();
        _store.Version = "2";
        _view.SaveChoice = DiagramSaveChoice.Save;
        _view.OverwriteAnswer = false;

        // Act & Assert
        Assert.True(_view.Close());
    }

    [Fact]
    public void Closing_WithoutChanges_DoesntAsk()
    {
        // Arrange
        _view.SaveChoice = DiagramSaveChoice.Cancel;

        // Act & Assert
        Assert.False(_view.Close());
    }

    [Fact]
    public void Commands_DuringADrag_AreIgnored()
    {
        // Arrange
        _view.Tool(DiagramTool.Rectangle);
        _view.Press(100, 100);
        _view.Move(200, 200);

        // Act
        _view.Command(DiagramCommand.Undo);
        _view.Command(DiagramCommand.Paste);
        _view.Release(200, 200);

        // Assert
        Assert.Single(Diagram.Shapes);
    }

    private static Rectangle Moved(Rectangle box, int offset) =>
        new(box.X + offset, box.Y + offset, box.Width, box.Height);

    private sealed class FakeSettingsStore(
        DiagramEditorSettingsModel? loaded = null,
        DiagramEditorSettingsModel? defaults = null) : IDiagramEditorSettingsStore
    {
        public List<DiagramEditorSettingsModel> Saved { get; } = [];

        public DiagramEditorSettingsModel? Load() => loaded;

        public DiagramEditorSettingsModel? LoadDefaults() => defaults;

        public void Save(DiagramEditorSettingsModel settings) => Saved.Add(settings);
    }

    [Fact]
    public void MermaidTool_AClick_PlacesTheSample_AsLargeAsItsFlowchart_AndAsksForItsText()
    {
        // Arrange: the user writes another flowchart
        _view.MermaidAnswer = _ => "flowchart LR\r\n  X --> Y";

        // Act
        _view.Tool(DiagramTool.Mermaid);
        _view.Click(300, 300);

        // Assert: asked with the sample, which can be drawn; the box drawn keeps its size
        DiagramShapeModel shape = Assert.Single(Diagram.Shapes);
        Size sample = DiagramMermaid.SizeFor(DiagramMermaid.Sample, shape.Style);

        Assert.Equal([(DiagramMermaid.Sample, (string?)null)], _view.MermaidAsked);
        Assert.Equal((DiagramShapeKind.Mermaid, "flowchart LR\n  X --> Y"), (shape.Kind, shape.Text));
        Assert.Equal(sample, shape.Bounds.Size);
        Assert.Equal(
            new Point(300, 300),
            new Point(shape.Bounds.X + (sample.Width / 2), shape.Bounds.Y + (sample.Height / 2)));
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
    }

    [Fact]
    public void MermaidObject_ADoubleClick_EditsItsText_TheBoxGrowingToHoldIt_AndCancelChangesNothing()
    {
        // Arrange
        _view.Tool(DiagramTool.Mermaid);
        _view.Drag(100, 100, 300, 200);
        DiagramShapeModel placed = Diagram.Shapes[0];
        const string Longer = "flowchart TD\n  A --> B --> C --> D --> E";

        // Act: cancelled, then a longer flowchart
        _view.DoubleClick(150, 150);
        DiagramModel afterCancel = Diagram;
        _view.MermaidAnswer = _ => Longer;
        _view.DoubleClick(150, 150);

        // Assert: placed with the size drawn; edited, from where it is, as large as the new flowchart
        Assert.Equal(new Rectangle(100, 100, 200, 100), placed.Bounds);
        Assert.Equal(DiagramMermaid.Sample, afterCancel.Shapes[0].Text);
        Assert.Equal(3, _view.MermaidAsked.Count);
        Assert.Equal(Longer, Diagram.Shapes[0].Text);
        Assert.Equal(
            new Rectangle(new Point(100, 100), DiagramMermaid.SizeFor(Longer, placed.Style)),
            Diagram.Shapes[0].Bounds);
        Assert.Null(_view.TextStarted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MermaidObject_Apply_DrawsTheTextWhileAsked_OkKeepsIt_AsOneStep_CancelPutsItBack(bool isOk)
    {
        // Arrange: a placed object, its first question answered as it was
        _view.MermaidAnswer = text => text;
        _view.Tool(DiagramTool.Mermaid);
        _view.Click(400, 400);
        DiagramShapeModel placed = Diagram.Shapes[0];
        const string First = "flowchart LR\n  A --> B";
        const string Second = "flowchart TD\n  A --> B --> C";
        var shownWhileAsked = new List<(string Text, Size Size, string Kept)>();
        _view.WhileMermaidAsked = apply =>
        {
            foreach (string text in new[] { First, Second })
            {
                apply(text);
                DiagramShapeModel shown = _view.Scene!.Diagram.Shapes[0];
                shownWhileAsked.Add((shown.Text, shown.Bounds.Size, Diagram.Shapes[0].Text));
            }
        };
        _view.MermaidAnswer = _ => isOk ? Second : null;

        // Act
        _view.DoubleClick(placed.Bounds.X + 5, placed.Bounds.Y + 5);

        // Assert: each Apply drawn, sized for it, with nothing kept yet
        Assert.Equal(
            [
                (First, DiagramMermaid.SizeFor(First, placed.Style), DiagramMermaid.Sample),
                (Second, DiagramMermaid.SizeFor(Second, placed.Style), DiagramMermaid.Sample),
            ],
            shownWhileAsked);
        string expected = isOk ? Second : DiagramMermaid.Sample;
        Assert.Equal(expected, Diagram.Shapes[0].Text);
        Assert.Equal(expected, _view.Scene!.Diagram.Shapes[0].Text);

        // And OK is one step: undone, the sample is back
        if (isOk)
        {
            _view.Command(DiagramCommand.Undo);
            Assert.Equal(DiagramMermaid.Sample, Diagram.Shapes[0].Text);
        }
    }

    /// <summary>Places a table with the tool, its cells answered as given, which leaves it selected.</summary>
    private DiagramShapeModel AddTable(Func<DiagramTableModel, DiagramTableModel?>? answer = null)
    {
        _view.TableAnswer = answer ?? (_ => null);
        _view.Tool(DiagramTool.Table);
        _view.Click(300, 300);
        _view.TableAnswer = _ => null;

        return Diagram.Shapes[^1];
    }

    [Fact]
    public void TableTool_AClick_PlacesTheNewTable_AtItsSize_AndAsksForItsCells()
    {
        // Act: the user fills in a cell
        DiagramShapeModel shape = AddTable(table => DiagramTable.WithCell(table, 1, 0, "id"));

        // Assert: asked with the new table, from its first cell; at the left, as data reads
        Assert.Equal([(DiagramTable.Default, ((int, int)?)null)], _view.TablesAsked);
        Assert.Equal(DiagramShapeKind.Table, shape.Kind);
        Assert.Equal("id", shape.Table!.Rows[1][0]);
        Assert.Equal(DiagramTextAlignment.Left, shape.Style.TextAlignment);
        Assert.Equal(DiagramTool.Select, _view.ShownTool);
        Assert.Equal([shape.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void Table_ADoubleClickOnACell_AsksStartingThere_AndCancelChangesNothing()
    {
        // Arrange
        DiagramShapeModel shape = AddTable();
        Rectangle cell = DiagramTable.CellBounds(shape, 1, 2);
        DiagramModel before = Diagram;

        // Act
        _view.DoubleClick(cell.X + (cell.Width / 2), cell.Y + (cell.Height / 2));

        // Assert
        Assert.Equal((1, 2), _view.TablesAsked[^1].Cell);
        Assert.Same(before, Diagram);
        Assert.Null(_view.TextStarted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Table_Apply_DrawsItWhileAsked_OkKeepsIt_AsOneStep_CancelPutsItBack(bool isOk)
    {
        // Arrange
        DiagramShapeModel shape = AddTable();
        DiagramTableModel more = DiagramTable.InsertRow(DiagramTable.Default, 3);
        int? rowsShown = null;
        _view.WhileTableAsked = apply =>
        {
            apply(more);
            rowsShown = DiagramTable.Drawn(_view.Scene!.Diagram).Shapes.Count(s => s.Id < 0) / 3;
        };
        _view.TableAnswer = _ => isOk ? more : null;

        // Act
        _view.DoubleClick(shape.Bounds.X + 5, shape.Bounds.Y + 5);

        // Assert: drawn with its row while asked, and higher for it once kept
        Assert.Equal(4, rowsShown);
        Assert.Equal(isOk ? more : DiagramTable.Default, Diagram.Shapes[0].Table);
        Assert.Equal(isOk, Diagram.Shapes[0].Bounds.Height > shape.Bounds.Height);

        if (isOk)
        {
            _view.Command(DiagramCommand.Undo);
            Assert.Equal(DiagramTable.Default, Diagram.Shapes[0].Table);
        }
    }

    [Fact]
    public void Paste_CellsCopiedFromASpreadsheet_AreATable_Selected()
    {
        // Arrange
        _view.SetClipboardText("Name\tType\r\nid\tint\r\n");

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        DiagramShapeModel shape = Assert.Single(Diagram.Shapes);
        Assert.Equal(DiagramShapeKind.Table, shape.Kind);
        Assert.Equal(["Name", "Type", "id", "int"], shape.Table!.Rows.SelectMany(row => row));
        Assert.Equal(DiagramTable.NaturalSize(shape.Table, shape.Style), shape.Bounds.Size);
        Assert.Equal([shape.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void TableBorder_DraggedOnTheTableSelected_SizesItsColumns_AsOneStep()
    {
        // Arrange
        DiagramShapeModel shape = AddTable();
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = DiagramTable.GridOf(shape);
        int x = (int)Math.Round(xs[1]);
        int y = (int)Math.Round((ys[1] + ys[2]) / 2);

        // Act
        _view.Drag(x, y, x + 30, y);

        // Assert: the first column wider, the second narrower, the table where it was
        IReadOnlyList<int> widths = Diagram.Shapes[0].Table!.ColumnWidths!;
        IReadOnlyList<float> before = DiagramTable.ColumnWidthsOf(shape.Table!, shape.Style.FontSize);
        Assert.InRange(widths[0], before[0] + 28, before[0] + 32);
        Assert.InRange(widths[1], before[1] - 32, before[1] - 28);
        Assert.Equal(shape.Bounds.Location, Diagram.Shapes[0].Bounds.Location);
        _view.Command(DiagramCommand.Undo);
        Assert.Null(Diagram.Shapes[0].Table!.ColumnWidths);
    }

    [Fact]
    public void TableBorder_OfATableNotSelected_IsPartOfIt_ADragMovesIt()
    {
        // Arrange
        DiagramShapeModel shape = AddTable();
        (IReadOnlyList<float> xs, IReadOnlyList<float> ys) = DiagramTable.GridOf(shape);
        int x = (int)Math.Round(xs[1]);
        int y = (int)Math.Round((ys[1] + ys[2]) / 2);
        ClickEmpty();

        // Act
        _view.Drag(x, y, x + 40, y);

        // Assert
        Assert.Null(Diagram.Shapes[0].Table!.ColumnWidths);
        Assert.NotEqual(shape.Bounds.X, Diagram.Shapes[0].Bounds.X);
    }

    [Fact]
    public void TableHeader_FromTheProperties_TurnsItOff_AsOneStep_AndShowsIt()
    {
        // Arrange
        DiagramShapeModel shape = AddTable();
        bool? shownBefore = _view.Properties?.HasHeader;

        // Act
        _view.SelectTableHeader(false);

        // Assert
        Assert.True(shownBefore);
        Assert.False(Diagram.Shapes[0].Table!.HasHeader);
        Assert.False(_view.Properties!.HasHeader);
        Assert.Null(_view.Properties.Text);
        _view.Command(DiagramCommand.Undo);
        Assert.True(Diagram.Shapes[0].Table!.HasHeader);
        Assert.Equal(shape.Id, Diagram.Shapes[0].Id);
    }

    [Fact]
    public void Find_FindsATableByItsCells()
    {
        // Arrange
        DiagramShapeModel shape = AddTable(table => DiagramTable.WithCell(table, 2, 1, "Invoice total"));
        ClickEmpty();

        // Act
        _view.Find("invoice");

        // Assert
        Assert.Equal([shape.Id], _presenter.SelectedShapeIds);
    }

    [Fact]
    public void RotateRight_TurnsTheSelectedShape_AroundItsMiddle_AsOneStep()
    {
        // Arrange
        _view.Tool(DiagramTool.Parallelogram);
        _view.Drag(100, 100, 200, 150);
        DiagramShapeModel shape = Diagram.Shapes[0];

        // Act
        _view.Command(DiagramCommand.RotateRight);

        // Assert: its box stands up, around the same middle
        Assert.Equal((1, new Rectangle(125, 75, 50, 100)), (Diagram.Shapes[0].QuarterTurns, Diagram.Shapes[0].Bounds));
        _view.Command(DiagramCommand.Undo);
        Assert.Equal(shape, Diagram.Shapes[0]);
    }

    [Fact]
    public void RotateAndFlip_LeaveTheShapesThatCantBeTurned()
    {
        // Arrange: a container and a table, which read one way up, with a shape that can be turned
        _view.Tool(DiagramTool.Container);
        _view.Drag(100, 100, 400, 300);
        AddTable();
        DiagramShapeModel shape = AddShape(1000, 1000);
        _view.Command(DiagramCommand.SelectAll);

        // Act
        _view.Command(DiagramCommand.RotateLeft);
        _view.Command(DiagramCommand.FlipVertical);

        // Assert
        Assert.All(
            Diagram.Shapes.Where(s => s.Id != shape.Id),
            s => Assert.Equal((0, false), (s.QuarterTurns, s.IsMirrored)));
        DiagramShapeModel turned = Diagram.Shapes.Single(s => s.Id == shape.Id);
        Assert.True(turned.QuarterTurns != 0 || turned.IsMirrored);
    }

    [Fact]
    public void Rotate_LeavesAShapeWhoseSizeIsLocked_ButAFlipStillMirrorsIt()
    {
        // Arrange
        DiagramShapeModel shape = AddShape(100, 100);
        _view.ToggleLock(DiagramLock.Width, true);

        // Act
        _view.Command(DiagramCommand.RotateRight);
        Rectangle afterRotate = Diagram.Shapes[0].Bounds;
        _view.Command(DiagramCommand.FlipHorizontal);

        // Assert
        Assert.Equal(shape.Bounds, afterRotate);
        Assert.Equal((0, true), (Diagram.Shapes[0].QuarterTurns, Diagram.Shapes[0].IsMirrored));
    }

    [Fact]
    public void RightClick_SaysWhetherTheSelectionCanBeTurned()
    {
        // Arrange
        DiagramShapeModel shape = AddShape(100, 100);
        DiagramShapeModel table = AddTable();

        // Act
        _view.RightClick(shape.Bounds.X + 5, shape.Bounds.Y + 5);
        bool onShape = _view.ContextMenu!.Value.Menu.CanTurn;
        _view.RightClick(table.Bounds.X + 5, table.Bounds.Y + 5);
        bool onTable = _view.ContextMenu!.Value.Menu.CanTurn;

        // Assert
        Assert.True(onShape);
        Assert.False(onTable);
    }

    [Fact]
    public void MermaidObject_ToShapes_IsWhatItShows_Grouped_AndConnectorsToItGo()
    {
        // Arrange: an object with a shape connected to it
        _view.MermaidAnswer = text => text;
        _view.Tool(DiagramTool.Mermaid);
        _view.Click(400, 400);
        DiagramShapeModel mermaid = Diagram.Shapes[0];
        DiagramShapeModel other = AddShape(1000, 1000);
        Connect(other, mermaid);
        _view.Click(mermaid.Bounds.X + 5, mermaid.Bounds.Y + 5);

        // Act
        _view.RightClick(mermaid.Bounds.X + 5, mermaid.Bounds.Y + 5);
        bool offered = _view.ContextMenu!.Value.Menu.HasMermaid;
        _view.Command(DiagramCommand.ConvertMermaid);

        // Assert: the sample's four nodes and four links, where they were drawn, one group, selected
        List<DiagramShapeModel> made = [.. Diagram.Shapes.Where(shape => shape.Id != other.Id)];
        var drawn = DiagramMermaid.ContentOf(mermaid, local => local);

        Assert.True(offered);
        Assert.Equal(
            drawn.Shapes.Select(s => (s.Kind, s.Text, s.Bounds)),
            made.Select(s => (s.Kind, s.Text, s.Bounds)));
        Assert.Single(made.Select(shape => shape.GroupId).Distinct());
        Assert.NotNull(made[0].GroupId);
        Assert.Equal(4, Diagram.Connectors.Count);
        Assert.All(Diagram.Connectors, c => Assert.Contains(made, s => s.Id == c.FromShapeId));
        Assert.Equal(made.Select(s => s.Id).Order(), _presenter.SelectedShapeIds.Order());

        // Act: undone, the object is back
        _view.Command(DiagramCommand.Undo);

        // Assert
        Assert.Contains(Diagram.Shapes, shape => shape.Kind == DiagramShapeKind.Mermaid);
    }

    [Fact]
    public void ImportMermaid_AddsTheFlowchartOfTheFile_AndABrokenOne_SayingWhy()
    {
        // Arrange
        _store.Texts["chart.md"] = "# Notes\n```mermaid\ngraph LR\n  A --> B\n```";
        _store.Texts["broken.mmd"] = "flowchart TD\n  A -->";

        // Act
        _view.MermaidToOpen = "chart.md";
        _view.Command(DiagramCommand.ImportMermaid);
        _view.MermaidToOpen = "broken.mmd";
        _view.Command(DiagramCommand.ImportMermaid);
        _view.MermaidToOpen = "missing.mmd";
        _view.Command(DiagramCommand.ImportMermaid);

        // Assert
        Assert.Equal(["graph LR\n  A --> B", "flowchart TD\n  A -->"], Diagram.Shapes.Select(shape => shape.Text));
        Assert.All(Diagram.Shapes, shape => Assert.Equal(DiagramShapeKind.Mermaid, shape.Kind));
        Assert.StartsWith("Could not open missing.mmd", _view.Error);
    }

    [Fact]
    public void ExportMermaid_AnObjectAlone_IsItsText_ElseTheShapesAreWritten()
    {
        // Arrange
        _view.MermaidAnswer = text => text;
        _view.Tool(DiagramTool.Mermaid);
        _view.Click(1000, 1000);
        DiagramShapeModel a = AddShape(100, 100);
        DiagramShapeModel b = AddShape(100, 300);
        Connect(a, b);
        _view.MermaidToExport = "out.mmd";

        // Act: the object alone, then the two shapes
        _view.Click(1005, 1005);
        _view.Command(DiagramCommand.ExportMermaid);
        string alone = _store.Texts["out.mmd"];
        _view.Click(a.Bounds.X + 5, a.Bounds.Y + 5);
        _view.Click(b.Bounds.X + 5, b.Bounds.Y + 5, shift: true);
        _view.Command(DiagramCommand.ExportMermaid);

        // Assert
        Assert.Equal(DiagramMermaid.Sample + "\n", alone);
        Assert.Equal("Diagram.mmd", _view.SuggestedMermaidName);
        MermaidGraphModel written = MermaidParser.Parse(_store.Texts["out.mmd"]);
        Assert.Equal(2, written.Nodes.Count);
        Assert.Single(written.Edges);
    }

    [Fact]
    public void ExportMermaid_OfNothingAFlowchartCanHold_SaysSo()
    {
        // Arrange
        _view.MermaidToExport = "out.mmd";

        // Act
        _view.Command(DiagramCommand.ExportMermaid);

        // Assert
        Assert.StartsWith("There's nothing to export", _view.Error);
        Assert.Empty(_store.Texts);
    }

    [Fact]
    public void Paste_AMermaidFlowchart_IsAMermaidObject_WhereTheMouseIs()
    {
        // Arrange
        _view.Clipboard = "flowchart TD\r\n  A --> B";
        _view.Hover(200, 200);

        // Act
        _view.Command(DiagramCommand.Paste);

        // Assert
        DiagramShapeModel shape = Assert.Single(Diagram.Shapes);
        Assert.Equal((DiagramShapeKind.Mermaid, "flowchart TD\n  A --> B"), (shape.Kind, shape.Text));
        Assert.Equal(new Point(200, 200), shape.Bounds.Location);
    }

    private sealed class FakeStore : IDiagramFileStore
    {
        public string? SavedPath { get; private set; }

        public DiagramModel? Saved { get; private set; }

        public DiagramModel ToLoad { get; set; } = DiagramModel.Empty;

        public Exception? SaveError { get; set; }

        public Exception? LoadError { get; set; }

        public void Save(string path, DiagramModel diagram)
        {
            if (SaveError is not null)
            {
                throw SaveError;
            }

            (SavedPath, Saved) = (path, diagram);
            Version += " saved";
        }

        public DiagramModel Load(string path) => LoadError is null ? ToLoad : throw LoadError;

        public string? Version { get; set; } = "1";

        public string? VersionOf(string path) => Version;

        public Dictionary<string, string> Images { get; } = [];

        public string ReadImage(string path) =>
            Images.TryGetValue(path, out string? image) ? image : throw new FileNotFoundException("It isn't there.");

        /// <summary>The text files there are, and those written.</summary>
        public Dictionary<string, string> Texts { get; } = [];

        public string ReadText(string path) =>
            Texts.TryGetValue(path, out string? text) ? text : throw new FileNotFoundException("It isn't there.");

        public void WriteText(string path, string text) => Texts[path] = text;
    }

    /// <summary>A catalog in memory: what's added goes in at its top, as used last.</summary>
    private sealed class FakeImageCatalog : IDiagramImageCatalog
    {
        public List<DiagramCatalogImageModel> Items { get; } = [];

        public List<string> RecentPaths { get; } = [];

        public List<(string Markup, string FileName)> Added { get; } = [];

        public string Folder => @"C:\MyTools\config\images";

        public void CreateFolder()
        {
        }

        public IReadOnlyList<DiagramCatalogImageModel> Images() => [.. Items];

        public IReadOnlyList<string> Recent() => [.. RecentPaths];

        public void Add(string markup, string fileName)
        {
            Added.Add((markup, fileName));

            if (Items.All(item => item.Path != fileName))
            {
                Items.Add(new DiagramCatalogImageModel(
                    fileName,
                    Path.GetFileNameWithoutExtension(fileName),
                    FolderDiagramImageCatalog.InsertedGroup,
                    DiagramSvgImage.Prepare(markup)));
            }

            MarkUsed(fileName);
        }

        public void MarkUsed(string path)
        {
            RecentPaths.Remove(path);
            RecentPaths.Insert(0, path);
        }
    }

    /// <summary>Copies in memory; ids from a run before this one are given to it with <see cref="Leave"/>.</summary>
    private sealed class FakeRecoveryStore : IDiagramRecoveryStore
    {
        private readonly HashSet<string> _ours = [];
        private int _next;

        public Dictionary<string, DiagramRecoveryModel> Copies { get; } = [];

        public int Saves { get; private set; }

        public Exception? SaveError { get; set; }

        public string NewId()
        {
            string id = $"window{++_next}";
            _ours.Add(id);

            return id;
        }

        public void Save(DiagramRecoveryModel recovery)
        {
            if (SaveError is not null)
            {
                throw SaveError;
            }

            Saves++;
            Copies[recovery.Id] = recovery;
        }

        public void Delete(string id) => Copies.Remove(id);

        public IReadOnlyList<DiagramRecoveryModel> Left() => [.. Copies.Values.Where(copy => !_ours.Contains(copy.Id))];

        public void Adopt(string id) => _ours.Add(id);

        public void Leave(DiagramRecoveryModel recovery) => Copies[recovery.Id] = recovery;
    }

    private sealed class FakeScreenColorPicker : IScreenColorPicker
    {
        public Color? ToPick { get; set; }

        public Task<PickedColorModel?> PickAsync() => Task.FromResult(
            ToPick is Color color ? new PickedColorModel(color, ColorTextFormat.Hex) : null);
    }

    private sealed class FakePngExporter : IDiagramPngExporter
    {
        public (string Path, DiagramModel Diagram, int Scale)? Exported { get; private set; }

        public Exception? Error { get; set; }

        public void Export(string path, DiagramModel diagram, int scale)
        {
            if (Error is not null)
            {
                throw Error;
            }

            Exported = (path, diagram, scale);
        }
    }

    private sealed class FakeExporter : IDiagramPdfExporter
    {
        public string? ExportedPath { get; private set; }

        public DiagramModel? Exported { get; private set; }

        public Exception? Error { get; set; }

        public void Export(string path, DiagramModel diagram)
        {
            if (Error is not null)
            {
                throw Error;
            }

            (ExportedPath, Exported) = (path, diagram);
        }
    }

    private sealed class FakeView : IDiagramEditorView
    {
        public event EventHandler<DiagramPointerModel>? PointerPressed;

        public event EventHandler<DiagramPointerModel>? PointerMoved;

        public event EventHandler<DiagramPointerModel>? PointerReleased;

        public event EventHandler<DiagramPointerModel>? PointerDoubleClicked;

        public event EventHandler<Point>? PointerRightClicked;

        public event EventHandler? PointerLeft;

        public event EventHandler<DiagramWheelModel>? WheelTurned;

        public event EventHandler<DiagramTool>? ToolSelected;

        public event EventHandler<DiagramCommand>? CommandRequested;

        public event EventHandler<Size>? NudgeRequested;

        public event EventHandler<DiagramAddConnectedModel>? AddConnectedRequested;

        public event EventHandler<DiagramColorChoiceModel>? ColorSelected;

        public event EventHandler<DiagramStylePresetModel>? StylePresetSelected;

        public void ChoosePreset(DiagramStylePresetModel preset) => StylePresetSelected?.Invoke(this, preset);

        public event EventHandler<DiagramColorTarget>? MoreColorsRequested;

        public event EventHandler<DiagramColorTarget>? ScreenColorRequested;

        public event EventHandler<string>? ThemeSelected;

        public bool ApplyThemeAnswer { get; set; }

        public List<string> ApplyThemeQuestions { get; } = [];

        public void SelectTheme(string theme) => ThemeSelected?.Invoke(this, theme);

        public void RequestScreenColor(DiagramColorTarget target) => ScreenColorRequested?.Invoke(this, target);

        public bool AskApplyTheme(string theme)
        {
            ApplyThemeQuestions.Add(theme);

            return ApplyThemeAnswer;
        }

        public event EventHandler<int>? LineWidthSelected;

        public event EventHandler<bool>? DashedSelected;

        public event EventHandler<bool>? TableHeaderSelected;

        public event EventHandler<int>? FontSizeSelected;

        public event EventHandler<string>? FontFamilySelected;

        public event EventHandler<int>? TextOutlineWidthSelected;

        public event EventHandler<DiagramRouting>? RoutingSelected;

        public event EventHandler<DiagramArrowHeads>? ArrowHeadsSelected;

        public event EventHandler<DiagramLineDirection>? LineDirectionSelected;

        public event EventHandler<DiagramTextAlignment>? TextAlignmentSelected;

        public void SelectTextAlignment(DiagramTextAlignment alignment) =>
            TextAlignmentSelected?.Invoke(this, alignment);

        public event EventHandler<DiagramFilesDropModel>? FilesDropped;

        public event EventHandler<Rectangle>? BoundsEdited;

        public event EventHandler<int>? CornerRadiusEdited;

        public event EventHandler<int>? BottomCornerRadiusEdited;

        public event EventHandler<DiagramLockChoiceModel>? LockToggled;

        public event EventHandler<string>? TextEdited;

        public event EventHandler<DiagramRichTextModel>? TextCommitted;

        public event EventHandler<CancelEventArgs>? Closing;

        public event EventHandler<bool>? PropertiesPanelToggled;

        public event EventHandler<bool>? ImagesPanelToggled;

        public event EventHandler<string>? ImageSearchChanged;

        public event EventHandler<string>? CatalogImageChosen;

        public event EventHandler<DiagramCatalogDropModel>? CatalogImageDropped;

        public event EventHandler? ImagesFolderRequested;

        public event EventHandler<DiagramFindModel>? FindRequested;

        public event EventHandler<DiagramBringIntoViewModel>? BringIntoViewRequested;

        public void BringIntoView(DiagramPlacement placement, int width = 800, int height = 600) =>
            BringIntoViewRequested?.Invoke(this, new DiagramBringIntoViewModel(placement, new Size(width, height)));

        public event EventHandler? AutosaveDue;

        public event EventHandler<bool>? LayersPanelToggled;

        public event EventHandler<IReadOnlyList<int>>? LayersSelected;

        public event EventHandler<DiagramLayerRenameModel>? LayerRenamed;

        public event EventHandler<DiagramLayerMoveModel>? LayersMoved;

        public event EventHandler<int>? LayerHiddenToggled;

        public event EventHandler<int>? LayerLockedToggled;

        public event EventHandler<DiagramRecentModel>? RecentChosen;

        public IReadOnlyList<DiagramRecentModel> Recent { get; private set; } = [];

        public void ToggleHidden(int id) => LayerHiddenToggled?.Invoke(this, id);

        public void ToggleLocked(int id) => LayerLockedToggled?.Invoke(this, id);

        public void ChooseRecent(DiagramRecentModel item) => RecentChosen?.Invoke(this, item);

        public void ShowRecent(IReadOnlyList<DiagramRecentModel> items) => Recent = items;

        public bool? LayersPanelShown { get; private set; }

        public IReadOnlyList<DiagramLayerModel>? Layers { get; private set; }

        public int LayersShownCount { get; private set; }

        public IReadOnlySet<int>? LayerSelection { get; private set; }

        public void ToggleLayersPanel(bool isVisible) => LayersPanelToggled?.Invoke(this, isVisible);

        public void SelectLayers(params int[] ids) => LayersSelected?.Invoke(this, ids);

        public void RenameLayer(int id, string name) =>
            LayerRenamed?.Invoke(this, new DiagramLayerRenameModel(id, name));

        public void MoveLayers(int? beforeId, params int[] ids) =>
            LayersMoved?.Invoke(this, new DiagramLayerMoveModel(ids, beforeId));

        public void ShowLayersPanel(bool isVisible) => LayersPanelShown = isVisible;

        public void ShowLayers(IReadOnlyList<DiagramLayerModel> layers)
        {
            Layers = layers;
            LayersShownCount++;
        }

        public void ShowLayerSelection(IReadOnlySet<int> ids) => LayerSelection = ids;

        public void Tick() => AutosaveDue?.Invoke(this, EventArgs.Empty);

        public event EventHandler? WindowActivated;

        public (string Pointer, string Selection) Status { get; private set; }

        public string? FindResult { get; private set; }

        public DiagramModel? Picture { get; private set; }

        public void Find(string text, DiagramFindStep step = DiagramFindStep.First, int width = 800, int height = 600) =>
            FindRequested?.Invoke(this, new DiagramFindModel(text, step, new Size(width, height)));

        public void ShowStatus(string pointer, string selection) => Status = (pointer, selection);

        public void ShowFindResult(string result) => FindResult = result;

        public void SetClipboardPicture(DiagramModel diagram) => Picture = diagram;

        public bool? ImagesPanelShown { get; private set; }

        public IReadOnlyList<DiagramCatalogImageModel>? Catalog { get; private set; }

        public string? CatalogEmptyText { get; private set; }

        public int CatalogShows { get; private set; }

        public string? OpenedFolder { get; private set; }

        public void ShowImagesPanel(bool isVisible) => ImagesPanelShown = isVisible;

        public void ShowCatalog(IReadOnlyList<DiagramCatalogImageModel> images, string emptyText)
        {
            (Catalog, CatalogEmptyText) = (images, emptyText);
            CatalogShows++;
        }

        public void OpenFolder(string folder) => OpenedFolder = folder;

        public void ToggleImagesPanel(bool isVisible) => ImagesPanelToggled?.Invoke(this, isVisible);

        public void SearchImages(string text) => ImageSearchChanged?.Invoke(this, text);

        public void ChooseCatalogImage(string path) => CatalogImageChosen?.Invoke(this, path);

        public void DropCatalogImage(int x, int y, string path) =>
            CatalogImageDropped?.Invoke(this, new DiagramCatalogDropModel(path, new Point(x, y)));

        public void RequestImagesFolder() => ImagesFolderRequested?.Invoke(this, EventArgs.Empty);

        public void ActivateWindow() => WindowActivated?.Invoke(this, EventArgs.Empty);

        public event EventHandler<DiagramWindowSizeModel>? WindowClosed;

        public bool? PanelShown { get; private set; }

        public DiagramWindowSizeModel? WindowShown { get; private set; }

        public void TogglePanel(bool isVisible) => PropertiesPanelToggled?.Invoke(this, isVisible);

        public void CloseWithSize(int width, int height, bool isMaximized = false) =>
            WindowClosed?.Invoke(this, new DiagramWindowSizeModel(new Size(width, height), isMaximized));

        public void ShowPropertiesPanel(bool isVisible) => PanelShown = isVisible;

        public void ShowWindowSize(DiagramWindowSizeModel size) => WindowShown = size;

        public DiagramSceneModel? Scene { get; private set; }

        public DiagramTool ShownTool { get; private set; }

        public DiagramPaletteModel? Palette { get; private set; }

        public int PaletteCount { get; private set; }

        public DiagramStyleModel? ShownStyle { get; private set; }

        public DiagramPropertiesModel? Properties { get; private set; }

        public int PropertiesShowCount { get; private set; }

        public DiagramRouting ShownRouting { get; private set; }

        public DiagramArrowHeads ShownHeads { get; private set; }

        public bool CanUndo { get; private set; }

        /// <summary>Where the last menu was shown, and what it could do.</summary>
        public (Point Location, DiagramContextMenuModel Menu)? ContextMenu { get; private set; }

        public bool CanRedo { get; private set; }

        public string? DocumentName { get; private set; }

        public bool HasChanges { get; private set; }

        public int ZoomPercent { get; private set; }

        public DiagramCursor Cursor { get; private set; }

        public Rectangle? TextBounds { get; private set; }

        public int TextFontSize { get; private set; }

        public string? TextFontFamily { get; private set; }

        public Color? ColorToPick { get; set; }

        public string? PathToSave { get; set; }

        public string? SuggestedName { get; private set; }

        public string? PathToOpen { get; set; }

        public DiagramSaveChoice SaveChoice { get; set; } = DiagramSaveChoice.Cancel;

        public string? Error { get; private set; }

        public string? Clipboard { get; set; }

        public void Press(int x, int y, bool shift = false, bool alt = false, bool pan = false, bool control = false) =>
            PointerPressed?.Invoke(this, new DiagramPointerModel(new Point(x, y), shift, control, alt, pan));

        public void Move(int x, int y, bool shift = false, bool alt = false, bool control = false) =>
            PointerMoved?.Invoke(this, new DiagramPointerModel(new Point(x, y), shift, control, alt));

        public void Hover(int x, int y) => Move(x, y);

        public void LeaveCanvas() => PointerLeft?.Invoke(this, EventArgs.Empty);

        public void Release(int x, int y, bool shift = false, bool alt = false, bool control = false) =>
            PointerReleased?.Invoke(this, new DiagramPointerModel(new Point(x, y), shift, control, alt));

        public void Drag(
            int fromX, int fromY, int toX, int toY, bool shift = false, bool alt = false, bool pan = false, bool control = false)
        {
            Press(fromX, fromY, shift, alt, pan, control);
            Move(toX, toY, shift, alt, control);
            Release(toX, toY, shift, alt, control);
        }

        public void Click(int x, int y, bool shift = false)
        {
            Press(x, y, shift);
            Release(x, y);
        }

        public void DoubleClick(int x, int y)
        {
            Click(x, y);
            Press(x, y);
            PointerDoubleClicked?.Invoke(this, new DiagramPointerModel(new Point(x, y)));
            Release(x, y);
        }

        public void RightClick(int x, int y) => PointerRightClicked?.Invoke(this, new Point(x, y));

        public void Wheel(int x, int y, float steps, bool control = false, bool shift = false) =>
            WheelTurned?.Invoke(this, new DiagramWheelModel(new Point(x, y), steps, control, shift));

        public void Tool(DiagramTool tool) => ToolSelected?.Invoke(this, tool);

        public void Command(DiagramCommand command) => CommandRequested?.Invoke(this, command);

        public void Nudge(int x, int y) => NudgeRequested?.Invoke(this, new Size(x, y));

        public void AddConnected(DiagramSide side, Size? canvasSize = null) =>
            AddConnectedRequested?.Invoke(this, new DiagramAddConnectedModel(side, canvasSize ?? Size.Empty));

        public void SelectColor(DiagramColorTarget target, Color color) =>
            ColorSelected?.Invoke(this, new DiagramColorChoiceModel(target, color));

        public void RequestMoreColors(DiagramColorTarget target) => MoreColorsRequested?.Invoke(this, target);

        public void SelectLineWidth(int width) => LineWidthSelected?.Invoke(this, width);

        public void SelectDashed(bool isDashed) => DashedSelected?.Invoke(this, isDashed);

        public void SelectFontSize(int size) => FontSizeSelected?.Invoke(this, size);

        public void SelectFontFamily(string fontFamily) => FontFamilySelected?.Invoke(this, fontFamily);

        public void SelectTextOutlineWidth(int width) => TextOutlineWidthSelected?.Invoke(this, width);

        public void SelectRouting(DiagramRouting routing) => RoutingSelected?.Invoke(this, routing);

        public void SelectHeads(DiagramArrowHeads heads) => ArrowHeadsSelected?.Invoke(this, heads);

        public void SelectLineDirection(DiagramLineDirection direction) =>
            LineDirectionSelected?.Invoke(this, direction);

        public void CommitText(string text) => TextCommitted?.Invoke(this, DiagramRichTextModel.Plain(text));

        public void CommitText(DiagramRichTextModel text) => TextCommitted?.Invoke(this, text);

        public void EditBounds(int x, int y, int width, int height) =>
            BoundsEdited?.Invoke(this, new Rectangle(x, y, width, height));

        public void EditCornerRadius(int radius) => CornerRadiusEdited?.Invoke(this, radius);

        public void EditBottomCornerRadius(int radius) => BottomCornerRadiusEdited?.Invoke(this, radius);

        public void ToggleLock(DiagramLock which, bool isLocked) =>
            LockToggled?.Invoke(this, new DiagramLockChoiceModel(which, isLocked));

        public void EditText(string text) => TextEdited?.Invoke(this, text);

        public event EventHandler<string>? NameEdited;

        public void EditName(string name) => NameEdited?.Invoke(this, name);

        /// <returns>True when the window stays open.</returns>
        public bool Close()
        {
            var closing = new CancelEventArgs();

            Closing?.Invoke(this, closing);

            return closing.Cancel;
        }

        public void ShowScene(DiagramSceneModel scene) => Scene = scene;

        public void ShowTool(DiagramTool tool) => ShownTool = tool;

        public void ShowPalette(DiagramPaletteModel palette)
        {
            Palette = palette;
            PaletteCount++;
        }

        public void ShowSizes(IReadOnlyList<int> lineWidths, IReadOnlyList<int> fontSizes, IReadOnlyList<int> textOutlineWidths)
        {
        }

        public int StyleShowCount { get; private set; }

        public void ShowStyle(DiagramStyleModel style, DiagramRouting routing, DiagramArrowHeads heads)
        {
            (ShownStyle, ShownRouting, ShownHeads) = (style, routing, heads);
            StyleShowCount++;
        }

        public void ShowProperties(DiagramPropertiesModel properties)
        {
            Properties = properties;
            PropertiesShowCount++;
        }

        public void ShowUndoRedo(bool canUndo, bool canRedo) => (CanUndo, CanRedo) = (canUndo, canRedo);

        public void ShowContextMenu(Point location, DiagramContextMenuModel menu) => ContextMenu = (location, menu);

        public void ShowDocument(string name, bool hasChanges) => (DocumentName, HasChanges) = (name, hasChanges);

        public void ShowZoom(int percent) => ZoomPercent = percent;

        public void ShowCursor(DiagramCursor cursor) => Cursor = cursor;

        public DiagramRichTextModel? TextStarted { get; private set; }

        public void BeginTextEdit(
            Rectangle bounds,
            DiagramRichTextModel text,
            int fontSize,
            string fontFamily,
            Color color) =>
            (TextBounds, TextStarted, TextFontSize, TextFontFamily) = (bounds, text, fontSize, fontFamily);

        public Color? AskedColorFrom { get; private set; }

        public Color? AskColor(Color current)
        {
            AskedColorFrom = current;

            return ColorToPick;
        }

        public string? AskSavePath(string suggestedFileName)
        {
            SuggestedName = suggestedFileName;

            return PathToSave;
        }

        public string? PathToExport { get; set; }

        public string? SuggestedPdfName { get; private set; }

        public DiagramPngExportModel? PngToExport { get; set; }

        public string? SuggestedPngName { get; private set; }

        public DiagramPngExportModel? AskExportPng(string suggestedFileName)
        {
            SuggestedPngName = suggestedFileName;

            return PngToExport;
        }

        public string? AskExportPdfPath(string suggestedFileName)
        {
            SuggestedPdfName = suggestedFileName;

            return PathToExport;
        }

        public string? AskOpenPath() => PathToOpen;

        public IReadOnlyList<string> ImagesToInsert { get; set; } = [];

        public IReadOnlyList<string> AskImagePaths() => ImagesToInsert;

        public string? MermaidToOpen { get; set; }

        public string? AskMermaidOpenPath() => MermaidToOpen;

        /// <summary>What the question before resetting the settings answers; how many times it was asked.</summary>
        public bool ResetAnswer { get; set; }

        public int ResetAsked { get; private set; }

        public bool AskResetSettings()
        {
            ResetAsked++;

            return ResetAnswer;
        }

        public string? MermaidToExport { get; set; }

        public string? SuggestedMermaidName { get; private set; }

        public string? AskMermaidSavePath(string suggestedFileName)
        {
            SuggestedMermaidName = suggestedFileName;

            return MermaidToExport;
        }

        /// <summary>What the Mermaid dialog answers: null for Cancel. Each question's text is kept.</summary>
        public Func<string, string?> MermaidAnswer { get; set; } = _ => null;

        public List<(string Text, string? Problem)> MermaidAsked { get; } = [];

        /// <summary>What the user does while the Mermaid dialog is open, given its Apply; nothing by default.</summary>
        public Action<Action<string>> WhileMermaidAsked { get; set; } = _ => { };

        public string? AskMermaid(string text, Func<string, string?> problemOf, Action<string> preview)
        {
            MermaidAsked.Add((text, problemOf(text)));
            WhileMermaidAsked(preview);

            return MermaidAnswer(text);
        }

        /// <summary>What the table dialog answers, given the table it shows: null for Cancel.</summary>
        public Func<DiagramTableModel, DiagramTableModel?> TableAnswer { get; set; } = _ => null;

        /// <summary>Each table the dialog was shown, with the cell it started in.</summary>
        public List<(DiagramTableModel Table, (int Row, int Column)? Cell)> TablesAsked { get; } = [];

        /// <summary>What the user does while the table dialog is open, given its Apply; nothing by default.</summary>
        public Action<Action<DiagramTableModel>> WhileTableAsked { get; set; } = _ => { };

        public DiagramTableModel? AskTable(
            DiagramTableModel table,
            (int Row, int Column)? cell,
            Action<DiagramTableModel> preview)
        {
            TablesAsked.Add((table, cell));
            WhileTableAsked(preview);

            return TableAnswer(table);
        }

        public void SelectTableHeader(bool hasHeader) => TableHeaderSelected?.Invoke(this, hasHeader);

        public void Drop(int x, int y, params string[] paths) =>
            FilesDropped?.Invoke(this, new DiagramFilesDropModel(paths, new Point(x, y)));

        public DiagramSaveChoice AskSaveChanges(string name) => SaveChoice;

        public bool OverwriteAnswer { get; set; } = true;

        public int OverwriteQuestions { get; private set; }

        public bool AskOverwrite(string name)
        {
            OverwriteQuestions++;

            return OverwriteAnswer;
        }

        public void ShowError(string message) => Error = message;

        public void SetClipboardText(string text) => Clipboard = text;

        public string? GetClipboardText() => Clipboard;
    }
}
