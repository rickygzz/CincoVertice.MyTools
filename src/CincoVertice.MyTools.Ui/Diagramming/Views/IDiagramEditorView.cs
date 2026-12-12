using System.ComponentModel;
using System.Drawing;
using CincoVertice.MyTools.Ui.Diagramming.Models;

namespace CincoVertice.MyTools.Ui.Diagramming.Views;

/// <summary>
///     Shows a diagram on a canvas, with toolbars to pick the tool and the style. Points in the events are canvas
///     pixels; the presenter converts them with the viewport it keeps.
/// </summary>
public interface IDiagramEditorView
{
    /// <summary>Raised when the user presses a mouse button on the canvas.</summary>
    event EventHandler<DiagramPointerModel>? PointerPressed;

    /// <summary>Raised when the mouse moves on the canvas, with or without a button down.</summary>
    event EventHandler<DiagramPointerModel>? PointerMoved;

    /// <summary>Raised when the user releases the button.</summary>
    event EventHandler<DiagramPointerModel>? PointerReleased;

    /// <summary>Raised when the user double-clicks on the canvas, after the press.</summary>
    event EventHandler<DiagramPointerModel>? PointerDoubleClicked;

    /// <summary>Raised when the user right-clicks the canvas, with where, in canvas pixels.</summary>
    event EventHandler<Point>? PointerRightClicked;

    /// <summary>Raised when the mouse leaves the canvas.</summary>
    event EventHandler? PointerLeft;

    event EventHandler<DiagramWheelModel>? WheelTurned;

    event EventHandler<DiagramTool>? ToolSelected;

    event EventHandler<DiagramCommand>? CommandRequested;

    /// <summary>Raised with how far to move the selection, in diagram pixels.</summary>
    event EventHandler<Size>? NudgeRequested;

    /// <summary>Raised by Ctrl+Alt+Arrow: the next shape on that side of the one selected, connected to it.</summary>
    event EventHandler<DiagramAddConnectedModel>? AddConnectedRequested;

    event EventHandler<DiagramColorChoiceModel>? ColorSelected;

    /// <summary>A ready-made look chosen from the quick bar: its fill, line and text colors at once.</summary>
    event EventHandler<DiagramStylePresetModel>? StylePresetSelected;

    /// <summary>Raised when the user wants a color that isn't in the palette.</summary>
    event EventHandler<DiagramColorTarget>? MoreColorsRequested;

    /// <summary>Raised when the user wants to pick a color from the screen, for what it's for.</summary>
    event EventHandler<DiagramColorTarget>? ScreenColorRequested;

    /// <summary>Raised with the name of the theme the user chose for the diagram.</summary>
    event EventHandler<string>? ThemeSelected;

    /// <summary>Raised with what the user chose in the File menu's Recent: a diagram, or unsaved changes.</summary>
    event EventHandler<DiagramRecentModel>? RecentChosen;

    event EventHandler<int>? LineWidthSelected;

    event EventHandler<bool>? DashedSelected;

    /// <summary>Raised with true when the user wants the selected tables' first row drawn as a header.</summary>
    event EventHandler<bool>? TableHeaderSelected;

    event EventHandler<int>? FontSizeSelected;

    /// <summary>Raised with the name of the font the text should have.</summary>
    event EventHandler<string>? FontFamilySelected;

    /// <summary>Raised with how wide the edge around the text's letters should be, in pixels; 0 for none.</summary>
    event EventHandler<int>? TextOutlineWidthSelected;

    /// <summary>Raised with where the lines of the text should go.</summary>
    event EventHandler<DiagramTextAlignment>? TextAlignmentSelected;

    event EventHandler<DiagramRouting>? RoutingSelected;

    event EventHandler<DiagramArrowHeads>? ArrowHeadsSelected;

    /// <summary>Raised when the user chooses which way the selected lines on their own may point.</summary>
    event EventHandler<DiagramLineDirection>? LineDirectionSelected;

    /// <summary>Raised when files are dropped on the canvas.</summary>
    event EventHandler<DiagramFilesDropModel>? FilesDropped;

    /// <summary>Raised when the user types where the selected shapes should be, all of them together.</summary>
    event EventHandler<Rectangle>? BoundsEdited;

    /// <summary>Raised when the user locks or frees the X, Y, width or height of the selected shapes.</summary>
    event EventHandler<DiagramLockChoiceModel>? LockToggled;

    /// <summary>Raised with how round the corners of the selected shapes should be, in pixels.</summary>
    event EventHandler<int>? CornerRadiusEdited;

    /// <summary>Raised with how round the bottom corners of the selected shapes should be, in pixels.</summary>
    event EventHandler<int>? BottomCornerRadiusEdited;

    /// <summary>Raised with the text of the selected shape, or the label of the selected connector.</summary>
    event EventHandler<string>? TextEdited;

    /// <summary>Raised with the name typed for the one shape or connector selected; empty for none.</summary>
    event EventHandler<string>? NameEdited;

    /// <summary>
    ///     Raised with what was typed, and the parts of it in bold or italic, when the user ends a text begun by
    ///     <see cref="BeginTextEdit"/>; not when they cancel it.
    /// </summary>
    event EventHandler<DiagramRichTextModel>? TextCommitted;

    /// <summary>Raised with true when the user shows the properties panel, and false when they hide it.</summary>
    event EventHandler<bool>? PropertiesPanelToggled;

    /// <summary>Raised with true when the user shows the images panel, and false when they hide it.</summary>
    event EventHandler<bool>? ImagesPanelToggled;

    /// <summary>Raised with true when the user shows the layers panel, and false when they hide it.</summary>
    event EventHandler<bool>? LayersPanelToggled;

    /// <summary>Raised with the shapes and connectors whose rows the user selected in the layers panel.</summary>
    event EventHandler<IReadOnlyList<int>>? LayersSelected;

    /// <summary>Raised when the user names a row of the layers panel.</summary>
    event EventHandler<DiagramLayerRenameModel>? LayerRenamed;

    /// <summary>Raised when the user drags rows of the layers panel up or down, in front of or behind others.</summary>
    event EventHandler<DiagramLayerMoveModel>? LayersMoved;

    /// <summary>Raised with the shape or connector whose eye the user clicked in the layers panel.</summary>
    event EventHandler<int>? LayerHiddenToggled;

    /// <summary>Raised with the shape or connector whose lock the user clicked in the layers panel.</summary>
    event EventHandler<int>? LayerLockedToggled;

    /// <summary>Raised with what the images panel should show only the images of; empty for all.</summary>
    event EventHandler<string>? ImageSearchChanged;

    /// <summary>Raised with the path of the image of the catalog to insert where the mouse was last.</summary>
    event EventHandler<string>? CatalogImageChosen;

    /// <summary>Raised when an image of the catalog is dragged onto the canvas.</summary>
    event EventHandler<DiagramCatalogDropModel>? CatalogImageDropped;

    /// <summary>Raised when the user wants to open the catalog's folder.</summary>
    event EventHandler? ImagesFolderRequested;

    /// <summary>Raised when the user looks for a text, as it's typed and to go to the next or previous one.</summary>
    event EventHandler<DiagramFindModel>? FindRequested;

    /// <summary>Raised when the user wants the diagram, or what's selected, at the top left or in the middle.</summary>
    event EventHandler<DiagramBringIntoViewModel>? BringIntoViewRequested;

    /// <summary>Raised every few seconds while the window is open, to keep a copy of unsaved changes.</summary>
    event EventHandler? AutosaveDue;

    /// <summary>Raised when the window gets the focus, e.g. back from copying images into the catalog.</summary>
    event EventHandler? WindowActivated;

    /// <summary>Raised with the window's size as it closes, once closing wasn't cancelled.</summary>
    event EventHandler<DiagramWindowSizeModel>? WindowClosed;

    /// <summary>
    ///     Raised before the user closes the window; cancel to keep it open. Not when Windows shuts down or the app
    ///     exits, which a question could stop: the window then only raises <see cref="WindowClosed"/>.
    /// </summary>
    event EventHandler<CancelEventArgs>? Closing;

    /// <summary>Draws these instead of what was shown before.</summary>
    void ShowScene(DiagramSceneModel scene);

    void ShowTool(DiagramTool tool);

    /// <summary>
    ///     Shows what the color menus offer: the theme's colors, the standard ones and those used lately. Called before
    ///     the first <see cref="ShowStyle"/>, then whenever the theme or the colors used lately change.
    /// </summary>
    void ShowPalette(DiagramPaletteModel palette);

    /// <summary>Shows the choices for line widths, font sizes and text edges, in pixels. Called once.</summary>
    void ShowSizes(IReadOnlyList<int> lineWidths, IReadOnlyList<int> fontSizes, IReadOnlyList<int> textOutlineWidths);

    /// <summary>Shows the style of what's selected, or of what comes next when nothing is.</summary>
    void ShowStyle(DiagramStyleModel style, DiagramRouting routing, DiagramArrowHeads heads);

    /// <summary>Shows or hides the properties panel, as it was saved. Called once, before the window shows.</summary>
    void ShowPropertiesPanel(bool isVisible);

    /// <summary>Shows or hides the images panel.</summary>
    void ShowImagesPanel(bool isVisible);

    /// <summary>
    ///     Shows the images of the catalog, in their groups, in order; a group shows where its first one is.
    /// </summary>
    /// <param name="images">What to show; the same image can be in two groups, e.g. Recent and its own.</param>
    /// <param name="emptyText">What to show when there are none.</param>
    void ShowCatalog(IReadOnlyList<DiagramCatalogImageModel> images, string emptyText);

    /// <summary>Shows or hides the layers panel.</summary>
    void ShowLayersPanel(bool isVisible);

    /// <summary>
    ///     Shows the rows of the layers panel, front first; called only when they changed, so the panel keeps its place.
    /// </summary>
    void ShowLayers(IReadOnlyList<DiagramLayerModel> layers);

    /// <summary>Marks the rows of what's selected; called only when that changed.</summary>
    void ShowLayerSelection(IReadOnlySet<int> ids);

    /// <summary>Opens a folder, e.g. in File Explorer.</summary>
    void OpenFolder(string folder);

    /// <summary>Makes the window this large, as it was saved. Called once at most, before the window shows.</summary>
    void ShowWindowSize(DiagramWindowSizeModel size);

    /// <summary>Shows the properties of the selection, which change while it's dragged too.</summary>
    void ShowProperties(DiagramPropertiesModel properties);

    void ShowUndoRedo(bool canUndo, bool canRedo);

    /// <summary>Shows the menu over what's selected, whose items ask for their <see cref="DiagramCommand"/>.</summary>
    /// <param name="location">Where, in canvas pixels.</param>
    /// <param name="menu">Which of its items can be used.</param>
    void ShowContextMenu(Point location, DiagramContextMenuModel menu);

    /// <summary>Shows the name of the diagram.</summary>
    /// <param name="name">The file's name, or a default.</param>
    /// <param name="hasChanges">True when it has unsaved changes.</param>
    void ShowDocument(string name, bool hasChanges);

    /// <summary>Shows how large the diagram is drawn, in percent.</summary>
    void ShowZoom(int percent);

    void ShowCursor(DiagramCursor cursor);

    /// <summary>Shows where the mouse is and where the selection is, in diagram pixels, under the canvas.</summary>
    /// <param name="pointer">E.g. "120, 340"; empty when the mouse isn't on the canvas.</param>
    /// <param name="selection">E.g. "2 shapes: 120 × 60 at 40, 80"; empty when nothing is selected.</param>
    void ShowStatus(string pointer, string selection);

    /// <summary>Shows how the last search went, e.g. "2 of 5" or "Not found"; empty when there's none.</summary>
    void ShowFindResult(string result);

    /// <summary>
    ///     Lets the user type over a part of the canvas, and make parts of it bold or italic; ends with
    ///     <see cref="TextCommitted"/>.
    /// </summary>
    /// <param name="bounds">Where, in canvas pixels.</param>
    /// <param name="text">The text to start from, with its parts in bold or italic, selected.</param>
    /// <param name="fontSize">In canvas pixels.</param>
    /// <param name="fontFamily">The name of the font.</param>
    /// <param name="color">The color of the text.</param>
    void BeginTextEdit(Rectangle bounds, DiagramRichTextModel text, int fontSize, string fontFamily, Color color);

    /// <summary>Asks whether to give the colors already in the diagram the new theme's colors.</summary>
    /// <param name="theme">The name of the theme chosen.</param>
    bool AskApplyTheme(string theme);

    /// <summary>Shows the File menu's Recent: unsaved changes to get back, then the diagrams opened lately.</summary>
    void ShowRecent(IReadOnlyList<DiagramRecentModel> items);

    /// <summary>Lets the user pick any color.</summary>
    /// <returns>The color; null when the user cancels.</returns>
    Color? AskColor(Color current);

    /// <returns>The file to save to; null when the user cancels.</returns>
    string? AskSavePath(string suggestedFileName);

    /// <returns>The PDF file to export to; null when the user cancels.</returns>
    string? AskExportPdfPath(string suggestedFileName);

    /// <returns>The PNG file to export to, and how large; null when the user cancels.</returns>
    DiagramPngExportModel? AskExportPng(string suggestedFileName);

    /// <returns>The file to open; null when the user cancels.</returns>
    string? AskOpenPath();

    /// <returns>The SVG images to insert; none when the user cancels.</returns>
    IReadOnlyList<string> AskImagePaths();

    /// <summary>Asks whether the editor's settings go back to their defaults, saying what changes and what doesn't.</summary>
    /// <returns>True when the user agrees.</returns>
    bool AskResetSettings();

    /// <returns>The Mermaid file (.mmd, .mermaid or Markdown) to import; null when the user cancels.</returns>
    string? AskMermaidOpenPath();

    /// <returns>The .mmd file to export to; null when the user cancels.</returns>
    string? AskMermaidSavePath(string suggestedFileName);

    /// <summary>
    ///     Shows a Mermaid object's text to change, saying while it's typed why it can't be drawn, if it can't.
    /// </summary>
    /// <param name="problemOf">Why a text can't be drawn; null when it can.</param>
    /// <param name="preview">
    ///     Called with the text when the user chooses Apply, while the question stays open, to draw it on the canvas.
    /// </param>
    /// <returns>The text when the user chose OK; null when they cancel.</returns>
    string? AskMermaid(string text, Func<string, string?> problemOf, Action<string> preview);

    /// <summary>Shows a table's cells to change, in a grid, with the cell given chosen.</summary>
    /// <param name="cell">The cell to start in, as double-clicked; null for the first.</param>
    /// <param name="preview">
    ///     Called with the table when the user chooses Apply, while the question stays open, to draw it on the canvas.
    /// </param>
    /// <returns>The table when the user chose OK; null when they cancel.</returns>
    DiagramTableModel? AskTable(DiagramTableModel table, (int Row, int Column)? cell, Action<DiagramTableModel> preview);

    /// <summary>Asks what to do with the unsaved changes.</summary>
    /// <param name="name">The name of the diagram.</param>
    DiagramSaveChoice AskSaveChanges(string name);

    /// <returns>Whether to replace a file that was changed elsewhere since it was opened or saved here.</returns>
    bool AskOverwrite(string name);

    void ShowError(string message);

    void SetClipboardText(string text);

    /// <summary>
    ///     Puts a picture of the diagram on the clipboard, drawn as the PNG export draws it, for chats, emails and
    ///     documents.
    /// </summary>
    void SetClipboardPicture(DiagramModel diagram);

    /// <returns>The text on the clipboard; null when there's none.</returns>
    string? GetClipboardText();
}
