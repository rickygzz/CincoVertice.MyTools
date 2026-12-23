namespace CincoVertice.MyTools.Ui.Win.Diagramming;

partial class DiagramEditorForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            SelectionMenu.Dispose();

            // On no toolbar, so nothing else disposes it: the properties panel shows its menu
            TitleFillDropDownButton.Dispose();
            _textFont?.Dispose();
            _layerIconFont?.Dispose();
            _boldFont?.Dispose();
            _italicFont?.Dispose();

            foreach (Image image in _images.Concat(_swatches.Values).Concat(_presetImages))
            {
                image.Dispose();
            }
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SelectionMenu = new ContextMenuStrip();
        AlignDropDownButton = new ToolStripDropDownButton();
        AlignContextMenuItem = new ToolStripMenuItem();
        AlignContextSeparator = new ToolStripSeparator();
        AlignLeftMenuItem = new ToolStripMenuItem();
        AlignLeftContextMenuItem = new ToolStripMenuItem();
        AlignCenterMenuItem = new ToolStripMenuItem();
        AlignCenterContextMenuItem = new ToolStripMenuItem();
        AlignRightMenuItem = new ToolStripMenuItem();
        AlignRightContextMenuItem = new ToolStripMenuItem();
        AlignSeparator1 = new ToolStripSeparator();
        AlignContextSeparator2 = new ToolStripSeparator();
        AlignTopMenuItem = new ToolStripMenuItem();
        AlignTopContextMenuItem = new ToolStripMenuItem();
        AlignMiddleMenuItem = new ToolStripMenuItem();
        AlignMiddleContextMenuItem = new ToolStripMenuItem();
        AlignBottomMenuItem = new ToolStripMenuItem();
        AlignBottomContextMenuItem = new ToolStripMenuItem();
        AlignSeparator3 = new ToolStripSeparator();
        AlignContextSeparator4 = new ToolStripSeparator();
        DistributeHorizontallyMenuItem = new ToolStripMenuItem();
        DistributeHorizontallyContextMenuItem = new ToolStripMenuItem();
        DistributeVerticallyMenuItem = new ToolStripMenuItem();
        DistributeVerticallyContextMenuItem = new ToolStripMenuItem();
        DuplicateContextMenuItem = new ToolStripMenuItem();
        CopyStyleContextMenuItem = new ToolStripMenuItem();
        PasteStyleContextMenuItem = new ToolStripMenuItem();
        GroupContextSeparator = new ToolStripSeparator();
        GroupContextMenuItem = new ToolStripMenuItem();
        UngroupContextMenuItem = new ToolStripMenuItem();
        ToolsStrip = new ToolStrip();
        SelectButton = new ToolStripButton();
        ConnectorButton = new ToolStripButton();
        LineButton = new ToolStripButton();
        ToolsSeparator = new ToolStripSeparator();
        RectangleButton = new ToolStripButton();
        RoundedRectangleButton = new ToolStripButton();
        EllipseButton = new ToolStripButton();
        DiamondButton = new ToolStripButton();
        ParallelogramButton = new ToolStripButton();
        HexagonButton = new ToolStripButton();
        CylinderButton = new ToolStripButton();
        DocumentButton = new ToolStripButton();
        ContainerButton = new ToolStripButton();
        TextButton = new ToolStripButton();
        MermaidButton = new ToolStripButton();
        TableButton = new ToolStripButton();
        StyleStrip = new ToolStrip();
        FileDropDownButton = new ToolStripDropDownButton();
        NewMenuItem = new ToolStripMenuItem();
        OpenMenuItem = new ToolStripMenuItem();
        RecentMenuItem = new ToolStripMenuItem();
        SaveMenuItem = new ToolStripMenuItem();
        SaveAsMenuItem = new ToolStripMenuItem();
        ExportPdfMenuItem = new ToolStripMenuItem();
        ExportPngMenuItem = new ToolStripMenuItem();
        MermaidFileSeparator = new ToolStripSeparator();
        ImportMermaidMenuItem = new ToolStripMenuItem();
        ExportMermaidMenuItem = new ToolStripMenuItem();
        ExitSeparator = new ToolStripSeparator();
        ExitMenuItem = new ToolStripMenuItem();
        FileSeparator = new ToolStripSeparator();
        EditDropDownButton = new ToolStripDropDownButton();
        GroupSeparator = new ToolStripSeparator();
        UndoMenuItem = new ToolStripMenuItem();
        RedoMenuItem = new ToolStripMenuItem();
        HistorySeparator = new ToolStripSeparator();
        FillDropDownButton = new ToolStripDropDownButton();
        FillPalette = new ThemeColorPaletteControl();
        FillPaletteHost = new ToolStripControlHost(FillPalette);
        NoFillMenuItem = new ToolStripMenuItem();
        MoreFillColorsMenuItem = new ToolStripMenuItem();
        TitleFillDropDownButton = new ToolStripDropDownButton();
        TitleFillPalette = new ThemeColorPaletteControl();
        TitleFillPaletteHost = new ToolStripControlHost(TitleFillPalette);
        SameAsFillMenuItem = new ToolStripMenuItem();
        NoTitleFillMenuItem = new ToolStripMenuItem();
        MoreTitleFillColorsMenuItem = new ToolStripMenuItem();
        TitleFillLabel = new Label();
        TitleFillColorButton = new Button();
        LineDropDownButton = new ToolStripDropDownButton();
        LinePalette = new ThemeColorPaletteControl();
        LinePaletteHost = new ToolStripControlHost(LinePalette);
        MoreLineColorsMenuItem = new ToolStripMenuItem();
        LineWidthComboBox = new ToolStripComboBox();
        DashedButton = new ToolStripButton();
        TextColorDropDownButton = new ToolStripDropDownButton();
        TextPalette = new ThemeColorPaletteControl();
        TextPaletteHost = new ToolStripControlHost(TextPalette);
        MoreTextColorsMenuItem = new ToolStripMenuItem();
        FontSizeComboBox = new ToolStripComboBox();
        TextOutlineDropDownButton = new ToolStripDropDownButton();
        TextOutlinePalette = new ThemeColorPaletteControl();
        TextOutlinePaletteHost = new ToolStripControlHost(TextOutlinePalette);
        NoTextOutlineMenuItem = new ToolStripMenuItem();
        MoreTextOutlineColorsMenuItem = new ToolStripMenuItem();
        TextOutlineWidthComboBox = new ToolStripComboBox();
        DuplicateMenuItem = new ToolStripMenuItem();
        CopyStyleMenuItem = new ToolStripMenuItem();
        PasteStyleMenuItem = new ToolStripMenuItem();
        StyleSeparator = new ToolStripSeparator();
        RoutingComboBox = new ToolStripComboBox();
        ArrowHeadsComboBox = new ToolStripComboBox();
        ResetRouteButton = new ToolStripButton();
        ConnectorsSeparator = new ToolStripSeparator();
        GroupMenuItem = new ToolStripMenuItem();
        UngroupMenuItem = new ToolStripMenuItem();
        TurnSeparator = new ToolStripSeparator();
        RotateRightMenuItem = new ToolStripMenuItem();
        RotateLeftMenuItem = new ToolStripMenuItem();
        FlipHorizontalMenuItem = new ToolStripMenuItem();
        FlipVerticalMenuItem = new ToolStripMenuItem();
        TurnContextSeparator = new ToolStripSeparator();
        TurnContextMenuItem = new ToolStripMenuItem();
        RotateRightContextMenuItem = new ToolStripMenuItem();
        RotateLeftContextMenuItem = new ToolStripMenuItem();
        FlipHorizontalContextMenuItem = new ToolStripMenuItem();
        FlipVerticalContextMenuItem = new ToolStripMenuItem();
        ImageSeparator = new ToolStripSeparator();
        InsertImageMenuItem = new ToolStripMenuItem();
        FrontButton = new ToolStripButton();
        BackButton = new ToolStripButton();
        PanelsButton = new ToolStripButton();
        LayersPanel = new Panel();
        LayersListView = new BufferedListView();
        LayersHintLabel = new Label();
        ZoomLabel = new ToolStripLabel();
        ViewDropDownButton = new ToolStripDropDownButton();
        TopLeftMenuItem = new ToolStripMenuItem();
        CenterMenuItem = new ToolStripMenuItem();
        ZoomResetMenuItem = new ToolStripMenuItem();
        ResetSettingsSeparator = new ToolStripSeparator();
        ResetSettingsMenuItem = new ToolStripMenuItem();
        Canvas = new DiagramCanvasControl();
        TextInputBox = new RichTextBox();
        QuickBar = new ToolStrip();
        QuickStylesButton = new ToolStripDropDownButton();
        QuickFillButton = new ToolStripButton();
        QuickLineButton = new ToolStripButton();
        QuickTextColorButton = new ToolStripButton();
        QuickFontComboBox = new ToolStripComboBox();
        QuickFontSizeComboBox = new ToolStripComboBox();
        QuickLineWidthComboBox = new ToolStripComboBox();
        QuickBoldButton = new ToolStripButton();
        QuickItalicButton = new ToolStripButton();
        QuickAlignLeftButton = new ToolStripButton();
        QuickAlignCenterButton = new ToolStripButton();
        QuickAlignRightButton = new ToolStripButton();
        QuickRoutingComboBox = new ToolStripComboBox();
        QuickArrowsComboBox = new ToolStripComboBox();
        PropertiesPanel = new Panel();
        SidePanelTabs = new TabControl();
        ImagesTab = new TabPage();
        LayersTab = new TabPage();
        PropertiesTab = new TabPage();
        ImagesPanel = new Panel();
        ImagesListView = new BufferedListView();
        ImagesEmptyLabel = new Label();
        ImageSearchBox = new TextBox();
        ImagesFolderButton = new Button();
        OfficialIconsLinkLabel = new LinkLabel();
        PropertiesTable = new TableLayoutPanel();
        PropertiesTitleLabel = new Label();
        NameLabel = new Label();
        NamePropertyBox = new TextBox();
        TextLabel = new Label();
        TextPropertyBox = new TextBox();
        XLabel = new Label();
        XBox = new NumericUpDown();
        YLabel = new Label();
        YBox = new NumericUpDown();
        WidthLabel = new Label();
        WidthBox = new NumericUpDown();
        HeightLabel = new Label();
        HeightBox = new NumericUpDown();
        XLockCheckBox = new CheckBox();
        YLockCheckBox = new CheckBox();
        WidthLockCheckBox = new CheckBox();
        HeightLockCheckBox = new CheckBox();
        PropertiesToolTip = new ToolTip(components);
        AutosaveTimer = new System.Windows.Forms.Timer(components);
        CornerRadiusLabel = new Label();
        CornerRadiusBox = new NumericUpDown();
        BottomCornerRadiusLabel = new Label();
        BottomCornerRadiusBox = new NumericUpDown();
        FillLabel = new Label();
        FillColorButton = new Button();
        LineLabel = new Label();
        LineColorButton = new Button();
        LineWidthLabel = new Label();
        LineWidthBox = new NumericUpDown();
        DashedCheckBox = new CheckBox();
        HeaderCheckBox = new CheckBox();
        TextColorLabel = new Label();
        TextColorButton = new Button();
        FontFamilyLabel = new Label();
        FontFamilyBox = new ComboBox();
        FontSizeLabel = new Label();
        FontSizeBox = new NumericUpDown();
        TextAlignLabel = new Label();
        TextAlignPropertyBox = new ComboBox();
        TextOutlineLabel = new Label();
        TextOutlineColorButton = new Button();
        TextOutlineWidthLabel = new Label();
        TextOutlineWidthBox = new NumericUpDown();
        RoutingLabel = new Label();
        RoutingPropertyBox = new ComboBox();
        ArrowsLabel = new Label();
        ArrowsPropertyBox = new ComboBox();
        DirectionLabel = new Label();
        DirectionPropertyBox = new ComboBox();
        ProportionsCheckBox = new CheckBox();
        ResetSizeButton = new Button();
        ResetSizeMenuItem = new ToolStripMenuItem();
        MermaidEditSeparator = new ToolStripSeparator();
        EditMermaidMenuItem = new ToolStripMenuItem();
        ConvertMermaidMenuItem = new ToolStripMenuItem();
        MermaidContextSeparator = new ToolStripSeparator();
        EditMermaidContextMenuItem = new ToolStripMenuItem();
        ConvertMermaidContextMenuItem = new ToolStripMenuItem();
        CopyPictureMenuItem = new ToolStripMenuItem();
        BoldMenuItem = new ToolStripMenuItem();
        ItalicMenuItem = new ToolStripMenuItem();
        TextFormatSeparator = new ToolStripSeparator();
        CenterContextMenuItem = new ToolStripMenuItem();
        CenterContextSeparator = new ToolStripSeparator();
        CopyPictureContextMenuItem = new ToolStripMenuItem();
        CopyPictureContextSeparator = new ToolStripSeparator();
        StatusBar = new StatusStrip();
        PointerStatusLabel = new ToolStripStatusLabel();
        SelectionStatusLabel = new ToolStripStatusLabel();
        FindResultLabel = new ToolStripStatusLabel();
        FindBox = new ToolStripTextBox();
        ToolsStrip.SuspendLayout();
        StatusBar.SuspendLayout();
        StyleStrip.SuspendLayout();
        Canvas.SuspendLayout();
        QuickBar.SuspendLayout();
        PropertiesPanel.SuspendLayout();
        SidePanelTabs.SuspendLayout();
        ImagesTab.SuspendLayout();
        LayersTab.SuspendLayout();
        PropertiesTab.SuspendLayout();
        ImagesPanel.SuspendLayout();
        LayersPanel.SuspendLayout();
        PropertiesTable.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)XBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)YBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)WidthBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)HeightBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)CornerRadiusBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)BottomCornerRadiusBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)LineWidthBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)FontSizeBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)TextOutlineWidthBox).BeginInit();
        SuspendLayout();
        //
        // ToolsStrip
        //
        ToolsStrip.Dock = DockStyle.Left;
        ToolsStrip.GripStyle = ToolStripGripStyle.Hidden;
        ToolsStrip.Items.AddRange(new ToolStripItem[] { SelectButton, ConnectorButton, LineButton, ToolsSeparator, RectangleButton, RoundedRectangleButton, EllipseButton, DiamondButton, ParallelogramButton, HexagonButton, CylinderButton, DocumentButton, ContainerButton, TextButton, MermaidButton, TableButton });
        ToolsStrip.LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow;
        ToolsStrip.Name = "ToolsStrip";
        ToolsStrip.TabIndex = 2;
        //
        // SelectButton
        //
        SelectButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        SelectButton.Name = "SelectButton";
        SelectButton.Tag = "Select";
        SelectButton.Text = "Select";
        SelectButton.ToolTipText = "Select, move and scale (V). Space or the middle button drags the view";
        SelectButton.Click += ToolButton_Click;
        //
        // ConnectorButton
        //
        ConnectorButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ConnectorButton.Name = "ConnectorButton";
        ConnectorButton.Tag = "Connector";
        ConnectorButton.Text = "Connector";
        ConnectorButton.ToolTipText = "Connector (C): drag from one shape to another. Double-click it for a label";
        ConnectorButton.Click += ToolButton_Click;
        //
        // LineButton
        //
        LineButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        LineButton.Name = "LineButton";
        LineButton.Tag = "Line";
        LineButton.Text = "Line";
        LineButton.ToolTipText = "Line (L): drag from one point to another. Shift keeps it level, upright or diagonal";
        LineButton.Click += ToolButton_Click;
        //
        // ToolsSeparator
        //
        ToolsSeparator.Name = "ToolsSeparator";
        //
        // RectangleButton
        //
        RectangleButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        RectangleButton.Name = "RectangleButton";
        RectangleButton.Tag = "Rectangle";
        RectangleButton.Text = "Rectangle";
        RectangleButton.ToolTipText = "Rectangle, or process (R)";
        RectangleButton.Click += ToolButton_Click;
        //
        // RoundedRectangleButton
        //
        RoundedRectangleButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        RoundedRectangleButton.Name = "RoundedRectangleButton";
        RoundedRectangleButton.Tag = "RoundedRectangle";
        RoundedRectangleButton.Text = "Rounded rectangle";
        RoundedRectangleButton.ToolTipText = "Rounded rectangle, or start and end (U)";
        RoundedRectangleButton.Click += ToolButton_Click;
        //
        // EllipseButton
        //
        EllipseButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        EllipseButton.Name = "EllipseButton";
        EllipseButton.Tag = "Ellipse";
        EllipseButton.Text = "Ellipse";
        EllipseButton.ToolTipText = "Ellipse (O)";
        EllipseButton.Click += ToolButton_Click;
        //
        // DiamondButton
        //
        DiamondButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        DiamondButton.Name = "DiamondButton";
        DiamondButton.Tag = "Diamond";
        DiamondButton.Text = "Diamond";
        DiamondButton.ToolTipText = "Diamond, or decision (D)";
        DiamondButton.Click += ToolButton_Click;
        //
        // ParallelogramButton
        //
        ParallelogramButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ParallelogramButton.Name = "ParallelogramButton";
        ParallelogramButton.Tag = "Parallelogram";
        ParallelogramButton.Text = "Parallelogram";
        ParallelogramButton.ToolTipText = "Parallelogram, or input and output (P)";
        ParallelogramButton.Click += ToolButton_Click;
        //
        // HexagonButton
        //
        HexagonButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        HexagonButton.Name = "HexagonButton";
        HexagonButton.Tag = "Hexagon";
        HexagonButton.Text = "Hexagon";
        HexagonButton.ToolTipText = "Hexagon, or preparation (H)";
        HexagonButton.Click += ToolButton_Click;
        //
        // CylinderButton
        //
        CylinderButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        CylinderButton.Name = "CylinderButton";
        CylinderButton.Tag = "Cylinder";
        CylinderButton.Text = "Cylinder";
        CylinderButton.ToolTipText = "Cylinder, or database (Y)";
        CylinderButton.Click += ToolButton_Click;
        //
        // DocumentButton
        //
        DocumentButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        DocumentButton.Name = "DocumentButton";
        DocumentButton.Tag = "Document";
        DocumentButton.Text = "Document";
        DocumentButton.ToolTipText = "Document (M)";
        DocumentButton.Click += ToolButton_Click;
        //
        // ContainerButton
        //
        ContainerButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ContainerButton.Name = "ContainerButton";
        ContainerButton.Tag = "Container";
        ContainerButton.Text = "Container";
        ContainerButton.ToolTipText = "Container (B): a box with a title; what's inside goes along when it's moved";
        ContainerButton.Click += ToolButton_Click;
        //
        // TextButton
        //
        TextButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        TextButton.Name = "TextButton";
        TextButton.Tag = "Text";
        TextButton.Text = "Text";
        TextButton.ToolTipText = "Text (T): click where it goes, Enter to end, Shift+Enter for a new line";
        TextButton.Click += ToolButton_Click;
        //
        // MermaidButton
        //
        MermaidButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        MermaidButton.Name = "MermaidButton";
        MermaidButton.Tag = "Mermaid";
        MermaidButton.Text = "Mermaid";
        MermaidButton.ToolTipText = "Mermaid (G): a flowchart written as text, laid out by itself; double-click it";
        MermaidButton.Click += ToolButton_Click;
        //
        // TableButton
        //
        TableButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        TableButton.Name = "TableButton";
        TableButton.Tag = "Table";
        TableButton.Text = "Table";
        TableButton.ToolTipText = "Table (A): rows and columns of text; double-click it to edit its cells";
        TableButton.Click += ToolButton_Click;
        //
        // StyleStrip
        //
        StyleStrip.GripStyle = ToolStripGripStyle.Hidden;
        StyleStrip.Items.AddRange(new ToolStripItem[] { FileDropDownButton, EditDropDownButton, FileSeparator, FillDropDownButton, LineDropDownButton, LineWidthComboBox, DashedButton, TextColorDropDownButton, FontSizeComboBox, TextOutlineDropDownButton, TextOutlineWidthComboBox, StyleSeparator, RoutingComboBox, ArrowHeadsComboBox, ResetRouteButton, ConnectorsSeparator, FrontButton, BackButton, AlignDropDownButton, ZoomLabel, ViewDropDownButton, PanelsButton });
        StyleStrip.Name = "StyleStrip";
        StyleStrip.Padding = new Padding(4, 2, 4, 2);
        StyleStrip.TabIndex = 1;
        //
        // EditDropDownButton
        //
        EditDropDownButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        EditDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { UndoMenuItem, RedoMenuItem, HistorySeparator, CopyPictureMenuItem, DuplicateMenuItem, CopyStyleMenuItem, PasteStyleMenuItem, TextFormatSeparator, BoldMenuItem, ItalicMenuItem, GroupSeparator, GroupMenuItem, UngroupMenuItem, TurnSeparator, RotateRightMenuItem, RotateLeftMenuItem, FlipHorizontalMenuItem, FlipVerticalMenuItem, ImageSeparator, InsertImageMenuItem, ResetSizeMenuItem, MermaidEditSeparator, EditMermaidMenuItem, ConvertMermaidMenuItem });
        EditDropDownButton.Name = "EditDropDownButton";
        EditDropDownButton.Text = "Edit";
        EditDropDownButton.ToolTipText = "Undo, redo, copy and paste a style, group";
        //
        // GroupSeparator
        //
        GroupSeparator.Name = "GroupSeparator";
        //
        // AlignDropDownButton
        //
        AlignDropDownButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        AlignDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { AlignLeftMenuItem, AlignCenterMenuItem, AlignRightMenuItem, AlignSeparator1, AlignTopMenuItem, AlignMiddleMenuItem, AlignBottomMenuItem, AlignSeparator3, DistributeHorizontallyMenuItem, DistributeVerticallyMenuItem });
        AlignDropDownButton.Name = "AlignDropDownButton";
        AlignDropDownButton.Text = "Align";
        AlignDropDownButton.ToolTipText = "Line up the selected shapes, or space them evenly";
        //
        // AlignContextMenuItem
        //
        AlignContextMenuItem.DropDownItems.AddRange(new ToolStripItem[] { AlignLeftContextMenuItem, AlignCenterContextMenuItem, AlignRightContextMenuItem, AlignContextSeparator2, AlignTopContextMenuItem, AlignMiddleContextMenuItem, AlignBottomContextMenuItem, AlignContextSeparator4, DistributeHorizontallyContextMenuItem, DistributeVerticallyContextMenuItem });
        AlignContextMenuItem.Name = "AlignContextMenuItem";
        AlignContextMenuItem.Text = "Align";
        //
        // AlignContextSeparator
        //
        AlignContextSeparator.Name = "AlignContextSeparator";
        //
        // AlignLeftMenuItem
        //
        AlignLeftMenuItem.Name = "AlignLeftMenuItem";
        AlignLeftMenuItem.Tag = "AlignLeft";
        AlignLeftMenuItem.Text = "Align left";
        AlignLeftMenuItem.ToolTipText = "Line up the left edges with the leftmost";
        AlignLeftMenuItem.Click += CommandButton_Click;
        //
        // AlignLeftContextMenuItem
        //
        AlignLeftContextMenuItem.Name = "AlignLeftContextMenuItem";
        AlignLeftContextMenuItem.Tag = "AlignLeft";
        AlignLeftContextMenuItem.Text = "Align left";
        AlignLeftContextMenuItem.ToolTipText = "Line up the left edges with the leftmost";
        AlignLeftContextMenuItem.Click += CommandButton_Click;
        //
        // AlignCenterMenuItem
        //
        AlignCenterMenuItem.Name = "AlignCenterMenuItem";
        AlignCenterMenuItem.Tag = "AlignCenter";
        AlignCenterMenuItem.Text = "Align centers";
        AlignCenterMenuItem.ToolTipText = "Line up the middles, left to right";
        AlignCenterMenuItem.Click += CommandButton_Click;
        //
        // AlignCenterContextMenuItem
        //
        AlignCenterContextMenuItem.Name = "AlignCenterContextMenuItem";
        AlignCenterContextMenuItem.Tag = "AlignCenter";
        AlignCenterContextMenuItem.Text = "Align centers";
        AlignCenterContextMenuItem.ToolTipText = "Line up the middles, left to right";
        AlignCenterContextMenuItem.Click += CommandButton_Click;
        //
        // AlignRightMenuItem
        //
        AlignRightMenuItem.Name = "AlignRightMenuItem";
        AlignRightMenuItem.Tag = "AlignRight";
        AlignRightMenuItem.Text = "Align right";
        AlignRightMenuItem.ToolTipText = "Line up the right edges with the rightmost";
        AlignRightMenuItem.Click += CommandButton_Click;
        //
        // AlignRightContextMenuItem
        //
        AlignRightContextMenuItem.Name = "AlignRightContextMenuItem";
        AlignRightContextMenuItem.Tag = "AlignRight";
        AlignRightContextMenuItem.Text = "Align right";
        AlignRightContextMenuItem.ToolTipText = "Line up the right edges with the rightmost";
        AlignRightContextMenuItem.Click += CommandButton_Click;
        //
        // AlignTopMenuItem
        //
        AlignTopMenuItem.Name = "AlignTopMenuItem";
        AlignTopMenuItem.Tag = "AlignTop";
        AlignTopMenuItem.Text = "Align tops";
        AlignTopMenuItem.ToolTipText = "Line up the top edges with the highest";
        AlignTopMenuItem.Click += CommandButton_Click;
        //
        // AlignTopContextMenuItem
        //
        AlignTopContextMenuItem.Name = "AlignTopContextMenuItem";
        AlignTopContextMenuItem.Tag = "AlignTop";
        AlignTopContextMenuItem.Text = "Align tops";
        AlignTopContextMenuItem.ToolTipText = "Line up the top edges with the highest";
        AlignTopContextMenuItem.Click += CommandButton_Click;
        //
        // AlignMiddleMenuItem
        //
        AlignMiddleMenuItem.Name = "AlignMiddleMenuItem";
        AlignMiddleMenuItem.Tag = "AlignMiddle";
        AlignMiddleMenuItem.Text = "Align middles";
        AlignMiddleMenuItem.ToolTipText = "Line up the middles, top to bottom";
        AlignMiddleMenuItem.Click += CommandButton_Click;
        //
        // AlignMiddleContextMenuItem
        //
        AlignMiddleContextMenuItem.Name = "AlignMiddleContextMenuItem";
        AlignMiddleContextMenuItem.Tag = "AlignMiddle";
        AlignMiddleContextMenuItem.Text = "Align middles";
        AlignMiddleContextMenuItem.ToolTipText = "Line up the middles, top to bottom";
        AlignMiddleContextMenuItem.Click += CommandButton_Click;
        //
        // AlignBottomMenuItem
        //
        AlignBottomMenuItem.Name = "AlignBottomMenuItem";
        AlignBottomMenuItem.Tag = "AlignBottom";
        AlignBottomMenuItem.Text = "Align bottoms";
        AlignBottomMenuItem.ToolTipText = "Line up the bottom edges with the lowest";
        AlignBottomMenuItem.Click += CommandButton_Click;
        //
        // AlignBottomContextMenuItem
        //
        AlignBottomContextMenuItem.Name = "AlignBottomContextMenuItem";
        AlignBottomContextMenuItem.Tag = "AlignBottom";
        AlignBottomContextMenuItem.Text = "Align bottoms";
        AlignBottomContextMenuItem.ToolTipText = "Line up the bottom edges with the lowest";
        AlignBottomContextMenuItem.Click += CommandButton_Click;
        //
        // DistributeHorizontallyMenuItem
        //
        DistributeHorizontallyMenuItem.Name = "DistributeHorizontallyMenuItem";
        DistributeHorizontallyMenuItem.Tag = "DistributeHorizontally";
        DistributeHorizontallyMenuItem.Text = "Distribute horizontally";
        DistributeHorizontallyMenuItem.ToolTipText = "The same space between each two, side by side";
        DistributeHorizontallyMenuItem.Click += CommandButton_Click;
        //
        // DistributeHorizontallyContextMenuItem
        //
        DistributeHorizontallyContextMenuItem.Name = "DistributeHorizontallyContextMenuItem";
        DistributeHorizontallyContextMenuItem.Tag = "DistributeHorizontally";
        DistributeHorizontallyContextMenuItem.Text = "Distribute horizontally";
        DistributeHorizontallyContextMenuItem.ToolTipText = "The same space between each two, side by side";
        DistributeHorizontallyContextMenuItem.Click += CommandButton_Click;
        //
        // DistributeVerticallyMenuItem
        //
        DistributeVerticallyMenuItem.Name = "DistributeVerticallyMenuItem";
        DistributeVerticallyMenuItem.Tag = "DistributeVertically";
        DistributeVerticallyMenuItem.Text = "Distribute vertically";
        DistributeVerticallyMenuItem.ToolTipText = "The same space between each two, one above the other";
        DistributeVerticallyMenuItem.Click += CommandButton_Click;
        //
        // DistributeVerticallyContextMenuItem
        //
        DistributeVerticallyContextMenuItem.Name = "DistributeVerticallyContextMenuItem";
        DistributeVerticallyContextMenuItem.Tag = "DistributeVertically";
        DistributeVerticallyContextMenuItem.Text = "Distribute vertically";
        DistributeVerticallyContextMenuItem.ToolTipText = "The same space between each two, one above the other";
        DistributeVerticallyContextMenuItem.Click += CommandButton_Click;
        //
        // SelectionMenu
        //
        SelectionMenu.Items.AddRange(new ToolStripItem[] { CenterContextMenuItem, CenterContextSeparator, CopyPictureContextMenuItem, DuplicateContextMenuItem, CopyPictureContextSeparator, CopyStyleContextMenuItem, PasteStyleContextMenuItem, GroupContextSeparator, GroupContextMenuItem, UngroupContextMenuItem, TurnContextSeparator, TurnContextMenuItem, AlignContextSeparator, AlignContextMenuItem, MermaidContextSeparator, EditMermaidContextMenuItem, ConvertMermaidContextMenuItem });
        SelectionMenu.Name = "SelectionMenu";
        //
        // DuplicateContextMenuItem
        //
        DuplicateContextMenuItem.Name = "DuplicateContextMenuItem";
        DuplicateContextMenuItem.ShortcutKeyDisplayString = "Ctrl+D";
        DuplicateContextMenuItem.Tag = "Duplicate";
        DuplicateContextMenuItem.Text = "Duplicate";
        DuplicateContextMenuItem.Click += CommandButton_Click;
        //
        // CopyStyleContextMenuItem
        //
        CopyStyleContextMenuItem.Name = "CopyStyleContextMenuItem";
        CopyStyleContextMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+C";
        CopyStyleContextMenuItem.Tag = "CopyStyle";
        CopyStyleContextMenuItem.Text = "Copy style";
        CopyStyleContextMenuItem.Click += CommandButton_Click;
        //
        // PasteStyleContextMenuItem
        //
        PasteStyleContextMenuItem.Name = "PasteStyleContextMenuItem";
        PasteStyleContextMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+V";
        PasteStyleContextMenuItem.Tag = "PasteStyle";
        PasteStyleContextMenuItem.Text = "Paste style";
        PasteStyleContextMenuItem.Click += CommandButton_Click;
        //
        // GroupContextSeparator
        //
        GroupContextSeparator.Name = "GroupContextSeparator";
        //
        // GroupContextMenuItem
        //
        GroupContextMenuItem.Name = "GroupContextMenuItem";
        GroupContextMenuItem.ShortcutKeyDisplayString = "Ctrl+G";
        GroupContextMenuItem.Tag = "Group";
        GroupContextMenuItem.Text = "Group";
        GroupContextMenuItem.Click += CommandButton_Click;
        //
        // UngroupContextMenuItem
        //
        UngroupContextMenuItem.Name = "UngroupContextMenuItem";
        UngroupContextMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+G";
        UngroupContextMenuItem.Tag = "Ungroup";
        UngroupContextMenuItem.Text = "Ungroup";
        UngroupContextMenuItem.Click += CommandButton_Click;
        //
        // TurnContextSeparator
        //
        TurnContextSeparator.Name = "TurnContextSeparator";
        //
        // TurnContextMenuItem
        //
        TurnContextMenuItem.DropDownItems.AddRange(new ToolStripItem[] { RotateRightContextMenuItem, RotateLeftContextMenuItem, FlipHorizontalContextMenuItem, FlipVerticalContextMenuItem });
        TurnContextMenuItem.Name = "TurnContextMenuItem";
        TurnContextMenuItem.Text = "Rotate or flip";
        //
        // RotateRightContextMenuItem
        //
        RotateRightContextMenuItem.Name = "RotateRightContextMenuItem";
        RotateRightContextMenuItem.ShortcutKeyDisplayString = "Ctrl+R";
        RotateRightContextMenuItem.Tag = "RotateRight";
        RotateRightContextMenuItem.Text = "Rotate right 90°";
        RotateRightContextMenuItem.Click += CommandButton_Click;
        //
        // RotateLeftContextMenuItem
        //
        RotateLeftContextMenuItem.Name = "RotateLeftContextMenuItem";
        RotateLeftContextMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+R";
        RotateLeftContextMenuItem.Tag = "RotateLeft";
        RotateLeftContextMenuItem.Text = "Rotate left 90°";
        RotateLeftContextMenuItem.Click += CommandButton_Click;
        //
        // FlipHorizontalContextMenuItem
        //
        FlipHorizontalContextMenuItem.Name = "FlipHorizontalContextMenuItem";
        FlipHorizontalContextMenuItem.Tag = "FlipHorizontal";
        FlipHorizontalContextMenuItem.Text = "Flip horizontally";
        FlipHorizontalContextMenuItem.Click += CommandButton_Click;
        //
        // FlipVerticalContextMenuItem
        //
        FlipVerticalContextMenuItem.Name = "FlipVerticalContextMenuItem";
        FlipVerticalContextMenuItem.Tag = "FlipVertical";
        FlipVerticalContextMenuItem.Text = "Flip vertically";
        FlipVerticalContextMenuItem.Click += CommandButton_Click;
        //
        // FileDropDownButton
        //
        FileDropDownButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        FileDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { NewMenuItem, OpenMenuItem, RecentMenuItem, SaveMenuItem, SaveAsMenuItem, ExportPdfMenuItem, ExportPngMenuItem, MermaidFileSeparator, ImportMermaidMenuItem, ExportMermaidMenuItem, ExitSeparator, ExitMenuItem });
        FileDropDownButton.Name = "FileDropDownButton";
        FileDropDownButton.Text = "File";
        FileDropDownButton.ToolTipText = "New, open, save, export and close";
        //
        // NewMenuItem
        //
        NewMenuItem.Name = "NewMenuItem";
        NewMenuItem.ShortcutKeyDisplayString = "Ctrl+N";
        NewMenuItem.Tag = "New";
        NewMenuItem.Text = "New";
        NewMenuItem.ToolTipText = "Start an empty diagram";
        NewMenuItem.Click += CommandButton_Click;
        //
        // RecentMenuItem
        //
        RecentMenuItem.Name = "RecentMenuItem";
        RecentMenuItem.Text = "Recent";
        RecentMenuItem.ToolTipText = "Diagrams opened or saved lately, and unsaved changes to get back";
        //
        // OpenMenuItem
        //
        OpenMenuItem.Name = "OpenMenuItem";
        OpenMenuItem.ShortcutKeyDisplayString = "Ctrl+O";
        OpenMenuItem.Tag = "Open";
        OpenMenuItem.Text = "Open...";
        OpenMenuItem.ToolTipText = "Open a diagram saved here";
        OpenMenuItem.Click += CommandButton_Click;
        //
        // SaveMenuItem
        //
        SaveMenuItem.Name = "SaveMenuItem";
        SaveMenuItem.ShortcutKeyDisplayString = "Ctrl+S";
        SaveMenuItem.Tag = "Save";
        SaveMenuItem.Text = "Save";
        SaveMenuItem.ToolTipText = "Save as an SVG image that opens here again";
        SaveMenuItem.Click += CommandButton_Click;
        //
        // SaveAsMenuItem
        //
        SaveAsMenuItem.Name = "SaveAsMenuItem";
        SaveAsMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+S";
        SaveAsMenuItem.Tag = "SaveAs";
        SaveAsMenuItem.Text = "Save as...";
        SaveAsMenuItem.ToolTipText = "Save under another name";
        SaveAsMenuItem.Click += CommandButton_Click;
        //
        // ExportPdfMenuItem
        //
        ExportPdfMenuItem.Name = "ExportPdfMenuItem";
        ExportPdfMenuItem.ShortcutKeyDisplayString = "Ctrl+E";
        ExportPdfMenuItem.Tag = "ExportPdf";
        ExportPdfMenuItem.Text = "Export as PDF...";
        ExportPdfMenuItem.ToolTipText = "Save a copy as a PDF file, to share or print";
        ExportPdfMenuItem.Click += CommandButton_Click;
        //
        // ExportPngMenuItem
        //
        ExportPngMenuItem.Name = "ExportPngMenuItem";
        ExportPngMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+E";
        ExportPngMenuItem.Tag = "ExportPng";
        ExportPngMenuItem.Text = "Export as PNG...";
        ExportPngMenuItem.ToolTipText = "Save a copy as a PNG picture, for chats and emails";
        ExportPngMenuItem.Click += CommandButton_Click;
        //
        // MermaidFileSeparator
        //
        MermaidFileSeparator.Name = "MermaidFileSeparator";
        //
        // ImportMermaidMenuItem
        //
        ImportMermaidMenuItem.Name = "ImportMermaidMenuItem";
        ImportMermaidMenuItem.Tag = "ImportMermaid";
        ImportMermaidMenuItem.Text = "Import Mermaid...";
        ImportMermaidMenuItem.ToolTipText = "Add a Mermaid flowchart from a .mmd file, or a Markdown file's";
        ImportMermaidMenuItem.Click += CommandButton_Click;
        //
        // ExportMermaidMenuItem
        //
        ExportMermaidMenuItem.Name = "ExportMermaidMenuItem";
        ExportMermaidMenuItem.Tag = "ExportMermaid";
        ExportMermaidMenuItem.Text = "Export as Mermaid...";
        ExportMermaidMenuItem.ToolTipText = "Save what's selected, or the whole diagram, as a Mermaid flowchart (.mmd)";
        ExportMermaidMenuItem.Click += CommandButton_Click;
        //
        // ExitSeparator
        //
        ExitSeparator.Name = "ExitSeparator";
        //
        // ExitMenuItem
        //
        ExitMenuItem.Name = "ExitMenuItem";
        ExitMenuItem.ShortcutKeyDisplayString = "Alt+F4";
        ExitMenuItem.Text = "Exit";
        ExitMenuItem.ToolTipText = "Close this window";
        ExitMenuItem.Click += ExitMenuItem_Click;
        //
        // DuplicateMenuItem
        //
        DuplicateMenuItem.Name = "DuplicateMenuItem";
        DuplicateMenuItem.Tag = "Duplicate";
        DuplicateMenuItem.Text = "Duplicate";
        DuplicateMenuItem.ShortcutKeyDisplayString = "Ctrl+D";
        DuplicateMenuItem.ToolTipText = "Copy what's selected a little further along, without the clipboard";
        DuplicateMenuItem.Click += CommandButton_Click;
        //
        // CopyStyleMenuItem
        //
        CopyStyleMenuItem.Name = "CopyStyleMenuItem";
        CopyStyleMenuItem.Tag = "CopyStyle";
        CopyStyleMenuItem.Text = "Copy style";
        CopyStyleMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+C";
        CopyStyleMenuItem.ToolTipText = "Copy the style of what's selected";
        CopyStyleMenuItem.Click += CommandButton_Click;
        //
        // CopyPictureMenuItem
        //
        CopyPictureMenuItem.Name = "CopyPictureMenuItem";
        CopyPictureMenuItem.Tag = "CopyPicture";
        CopyPictureMenuItem.Text = "Copy as picture";
        CopyPictureMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+P";
        CopyPictureMenuItem.ToolTipText = "Copy a picture of what's selected, or of the whole diagram, to paste in a chat, an email or a document";
        CopyPictureMenuItem.Click += CommandButton_Click;
        //
        // BoldMenuItem
        //
        BoldMenuItem.Name = "BoldMenuItem";
        BoldMenuItem.Tag = "Bold";
        BoldMenuItem.Text = "Bold";
        BoldMenuItem.ShortcutKeyDisplayString = "Ctrl+B";
        BoldMenuItem.ToolTipText = "Make the whole text of what's selected bold, or no longer bold. While typing, Ctrl+B does it for what's selected in the text";
        BoldMenuItem.Click += CommandButton_Click;
        //
        // ItalicMenuItem
        //
        ItalicMenuItem.Name = "ItalicMenuItem";
        ItalicMenuItem.Tag = "Italic";
        ItalicMenuItem.Text = "Italic";
        ItalicMenuItem.ToolTipText = "Make the whole text of what's selected italic, or no longer italic. While typing, Ctrl+I does it for what's selected in the text";
        ItalicMenuItem.Click += CommandButton_Click;
        //
        // TextFormatSeparator
        //
        TextFormatSeparator.Name = "TextFormatSeparator";
        //
        // CenterContextMenuItem
        //
        CenterContextMenuItem.Name = "CenterContextMenuItem";
        CenterContextMenuItem.ShortcutKeyDisplayString = "Shift+Home";
        CenterContextMenuItem.Text = "Center in view";
        CenterContextMenuItem.ToolTipText = "Put what's selected in the middle of the window";
        CenterContextMenuItem.Click += CenterMenuItem_Click;
        //
        // CenterContextSeparator
        //
        CenterContextSeparator.Name = "CenterContextSeparator";
        //
        // CopyPictureContextMenuItem
        //
        CopyPictureContextMenuItem.Name = "CopyPictureContextMenuItem";
        CopyPictureContextMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+P";
        CopyPictureContextMenuItem.Tag = "CopyPicture";
        CopyPictureContextMenuItem.Text = "Copy as picture";
        CopyPictureContextMenuItem.Click += CommandButton_Click;
        //
        // CopyPictureContextSeparator
        //
        CopyPictureContextSeparator.Name = "CopyPictureContextSeparator";
        //
        // StatusBar
        //
        StatusBar.Items.AddRange(new ToolStripItem[] { PointerStatusLabel, SelectionStatusLabel, FindResultLabel, FindBox });
        StatusBar.Name = "StatusBar";
        StatusBar.ShowItemToolTips = true;
        StatusBar.SizingGrip = false;
        StatusBar.TabIndex = 4;
        //
        // PointerStatusLabel
        //
        PointerStatusLabel.AutoSize = false;
        PointerStatusLabel.Name = "PointerStatusLabel";
        PointerStatusLabel.Size = new Size(100, 17);
        PointerStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        PointerStatusLabel.ToolTipText = "Where the mouse is on the diagram";
        //
        // SelectionStatusLabel
        //
        SelectionStatusLabel.Name = "SelectionStatusLabel";
        SelectionStatusLabel.Spring = true;
        SelectionStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
        SelectionStatusLabel.ToolTipText = "What's selected: its width × height, at its left and top";
        //
        // FindResultLabel
        //
        FindResultLabel.Name = "FindResultLabel";
        //
        // FindBox
        //
        FindBox.AutoSize = false;
        FindBox.Name = "FindBox";
        FindBox.Size = new Size(180, 23);
        FindBox.ToolTipText = "Find a shape by its text (Ctrl+F). Enter or F3 for the next one, Shift for the one before";
        FindBox.KeyDown += FindBox_KeyDown;
        FindBox.TextChanged += FindBox_TextChanged;
        //
        // PasteStyleMenuItem
        //
        PasteStyleMenuItem.Name = "PasteStyleMenuItem";
        PasteStyleMenuItem.Tag = "PasteStyle";
        PasteStyleMenuItem.Text = "Paste style";
        PasteStyleMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+V";
        PasteStyleMenuItem.ToolTipText = "Give what's selected, and what you draw next, the copied style";
        PasteStyleMenuItem.Click += CommandButton_Click;
        //
        // FileSeparator
        //
        FileSeparator.Name = "FileSeparator";
        //
        // UndoMenuItem
        //
        UndoMenuItem.Name = "UndoMenuItem";
        UndoMenuItem.Tag = "Undo";
        UndoMenuItem.Text = "Undo";
        UndoMenuItem.ShortcutKeyDisplayString = "Ctrl+Z";
        UndoMenuItem.ToolTipText = "Undo the last change";
        UndoMenuItem.Click += CommandButton_Click;
        //
        // RedoMenuItem
        //
        RedoMenuItem.Name = "RedoMenuItem";
        RedoMenuItem.Tag = "Redo";
        RedoMenuItem.Text = "Redo";
        RedoMenuItem.ShortcutKeyDisplayString = "Ctrl+Y";
        RedoMenuItem.ToolTipText = "Redo what was undone";
        RedoMenuItem.Click += CommandButton_Click;
        //
        // HistorySeparator
        //
        HistorySeparator.Name = "HistorySeparator";
        //
        // FillDropDownButton
        //
        FillDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { FillPaletteHost, NoFillMenuItem, MoreFillColorsMenuItem });
        FillDropDownButton.Name = "FillDropDownButton";
        FillDropDownButton.Text = "Fill";
        FillDropDownButton.ToolTipText = "Fill color";
        //
        // FillPalette
        //
        FillPalette.Name = "FillPalette";
        FillPalette.ColorPicked += FillPalette_ColorPicked;
        //
        // FillPaletteHost
        //
        FillPaletteHost.AutoSize = true;
        FillPaletteHost.Name = "FillPaletteHost";
        //
        // NoFillMenuItem
        //
        NoFillMenuItem.Name = "NoFillMenuItem";
        NoFillMenuItem.Text = "No fill";
        NoFillMenuItem.Click += NoFillMenuItem_Click;
        //
        // MoreFillColorsMenuItem
        //
        MoreFillColorsMenuItem.Name = "MoreFillColorsMenuItem";
        MoreFillColorsMenuItem.Text = "More colors...";
        MoreFillColorsMenuItem.Click += MoreFillColorsMenuItem_Click;
        //
        // TitleFillDropDownButton
        //
        TitleFillDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { TitleFillPaletteHost, SameAsFillMenuItem, NoTitleFillMenuItem, MoreTitleFillColorsMenuItem });
        TitleFillDropDownButton.Name = "TitleFillDropDownButton";
        TitleFillDropDownButton.Text = "Title fill";
        //
        // TitleFillPalette
        //
        TitleFillPalette.Name = "TitleFillPalette";
        TitleFillPalette.ColorPicked += TitleFillPalette_ColorPicked;
        //
        // TitleFillPaletteHost
        //
        TitleFillPaletteHost.AutoSize = true;
        TitleFillPaletteHost.Name = "TitleFillPaletteHost";
        //
        // SameAsFillMenuItem
        //
        SameAsFillMenuItem.Name = "SameAsFillMenuItem";
        SameAsFillMenuItem.Text = "Same as fill";
        SameAsFillMenuItem.Click += SameAsFillMenuItem_Click;
        //
        // NoTitleFillMenuItem
        //
        NoTitleFillMenuItem.Name = "NoTitleFillMenuItem";
        NoTitleFillMenuItem.Text = "No title fill";
        NoTitleFillMenuItem.Click += NoTitleFillMenuItem_Click;
        //
        // MoreTitleFillColorsMenuItem
        //
        MoreTitleFillColorsMenuItem.Name = "MoreTitleFillColorsMenuItem";
        MoreTitleFillColorsMenuItem.Text = "More colors...";
        MoreTitleFillColorsMenuItem.Click += MoreTitleFillColorsMenuItem_Click;
        //
        // LineDropDownButton
        //
        LineDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { LinePaletteHost, MoreLineColorsMenuItem });
        LineDropDownButton.Name = "LineDropDownButton";
        LineDropDownButton.Text = "Line";
        LineDropDownButton.ToolTipText = "Line color";
        //
        // LinePalette
        //
        LinePalette.Name = "LinePalette";
        LinePalette.ColorPicked += LinePalette_ColorPicked;
        //
        // LinePaletteHost
        //
        LinePaletteHost.AutoSize = true;
        LinePaletteHost.Name = "LinePaletteHost";
        //
        // MoreLineColorsMenuItem
        //
        MoreLineColorsMenuItem.Name = "MoreLineColorsMenuItem";
        MoreLineColorsMenuItem.Text = "More colors...";
        MoreLineColorsMenuItem.Click += MoreLineColorsMenuItem_Click;
        //
        // LineWidthComboBox
        //
        LineWidthComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        LineWidthComboBox.FlatStyle = FlatStyle.System;
        LineWidthComboBox.Name = "LineWidthComboBox";
        LineWidthComboBox.Size = new Size(60, 23);
        LineWidthComboBox.ToolTipText = "Line width";
        LineWidthComboBox.SelectedIndexChanged += LineWidthComboBox_SelectedIndexChanged;
        //
        // DashedButton
        //
        DashedButton.Name = "DashedButton";
        DashedButton.Text = "Dashed";
        DashedButton.ToolTipText = "Dashed line";
        DashedButton.Click += DashedButton_Click;
        //
        // TextColorDropDownButton
        //
        TextColorDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { TextPaletteHost, MoreTextColorsMenuItem });
        TextColorDropDownButton.Name = "TextColorDropDownButton";
        TextColorDropDownButton.Text = "Text";
        TextColorDropDownButton.ToolTipText = "Text color";
        //
        // TextPalette
        //
        TextPalette.Name = "TextPalette";
        TextPalette.ColorPicked += TextPalette_ColorPicked;
        //
        // TextPaletteHost
        //
        TextPaletteHost.AutoSize = true;
        TextPaletteHost.Name = "TextPaletteHost";
        //
        // MoreTextColorsMenuItem
        //
        MoreTextColorsMenuItem.Name = "MoreTextColorsMenuItem";
        MoreTextColorsMenuItem.Text = "More colors...";
        MoreTextColorsMenuItem.Click += MoreTextColorsMenuItem_Click;
        //
        // FontSizeComboBox
        //
        FontSizeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        FontSizeComboBox.FlatStyle = FlatStyle.System;
        FontSizeComboBox.Name = "FontSizeComboBox";
        FontSizeComboBox.Size = new Size(60, 23);
        FontSizeComboBox.ToolTipText = "Text size";
        FontSizeComboBox.SelectedIndexChanged += FontSizeComboBox_SelectedIndexChanged;
        //
        // TextOutlineDropDownButton
        //
        TextOutlineDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { TextOutlinePaletteHost, NoTextOutlineMenuItem, MoreTextOutlineColorsMenuItem });
        TextOutlineDropDownButton.Name = "TextOutlineDropDownButton";
        TextOutlineDropDownButton.Text = "Edge";
        TextOutlineDropDownButton.ToolTipText = "Color of the edge around the text's letters";
        //
        // TextOutlinePalette
        //
        TextOutlinePalette.Name = "TextOutlinePalette";
        TextOutlinePalette.ColorPicked += TextOutlinePalette_ColorPicked;
        //
        // TextOutlinePaletteHost
        //
        TextOutlinePaletteHost.AutoSize = true;
        TextOutlinePaletteHost.Name = "TextOutlinePaletteHost";
        //
        // NoTextOutlineMenuItem
        //
        NoTextOutlineMenuItem.Name = "NoTextOutlineMenuItem";
        NoTextOutlineMenuItem.Text = "No edge";
        NoTextOutlineMenuItem.Click += NoTextOutlineMenuItem_Click;
        //
        // MoreTextOutlineColorsMenuItem
        //
        MoreTextOutlineColorsMenuItem.Name = "MoreTextOutlineColorsMenuItem";
        MoreTextOutlineColorsMenuItem.Text = "More colors...";
        MoreTextOutlineColorsMenuItem.Click += MoreTextOutlineColorsMenuItem_Click;
        //
        // TextOutlineWidthComboBox
        //
        TextOutlineWidthComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        TextOutlineWidthComboBox.FlatStyle = FlatStyle.System;
        TextOutlineWidthComboBox.Name = "TextOutlineWidthComboBox";
        TextOutlineWidthComboBox.Size = new Size(70, 23);
        TextOutlineWidthComboBox.ToolTipText = "Width of the edge around the text's letters";
        TextOutlineWidthComboBox.SelectedIndexChanged += TextOutlineWidthComboBox_SelectedIndexChanged;
        //
        // StyleSeparator
        //
        StyleSeparator.Name = "StyleSeparator";
        //
        // RoutingComboBox
        //
        RoutingComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        RoutingComboBox.FlatStyle = FlatStyle.System;
        RoutingComboBox.Name = "RoutingComboBox";
        RoutingComboBox.Size = new Size(70, 23);
        RoutingComboBox.ToolTipText = "How connectors go between shapes";
        RoutingComboBox.SelectedIndexChanged += RoutingComboBox_SelectedIndexChanged;
        //
        // ArrowHeadsComboBox
        //
        ArrowHeadsComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        ArrowHeadsComboBox.FlatStyle = FlatStyle.System;
        ArrowHeadsComboBox.Name = "ArrowHeadsComboBox";
        ArrowHeadsComboBox.Size = new Size(105, 23);
        ArrowHeadsComboBox.ToolTipText = "Which ends of a connector have an arrow";
        ArrowHeadsComboBox.SelectedIndexChanged += ArrowHeadsComboBox_SelectedIndexChanged;
        //
        // ResetRouteButton
        //
        ResetRouteButton.Name = "ResetRouteButton";
        ResetRouteButton.Tag = "ResetRoute";
        ResetRouteButton.Text = "Reset line";
        ResetRouteButton.ToolTipText = "Let the selected connectors work out their own path again";
        ResetRouteButton.Click += CommandButton_Click;
        //
        // ConnectorsSeparator
        //
        ConnectorsSeparator.Name = "ConnectorsSeparator";
        //
        // GroupMenuItem
        //
        GroupMenuItem.Name = "GroupMenuItem";
        GroupMenuItem.Tag = "Group";
        GroupMenuItem.Text = "Group";
        GroupMenuItem.ShortcutKeyDisplayString = "Ctrl+G";
        GroupMenuItem.ToolTipText = "Group the selected shapes";
        GroupMenuItem.Click += CommandButton_Click;
        //
        // UngroupMenuItem
        //
        UngroupMenuItem.Name = "UngroupMenuItem";
        UngroupMenuItem.Tag = "Ungroup";
        UngroupMenuItem.Text = "Ungroup";
        UngroupMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+G";
        UngroupMenuItem.ToolTipText = "Ungroup the selected groups";
        UngroupMenuItem.Click += CommandButton_Click;
        //
        // TurnSeparator
        //
        TurnSeparator.Name = "TurnSeparator";
        //
        // RotateRightMenuItem
        //
        RotateRightMenuItem.Name = "RotateRightMenuItem";
        RotateRightMenuItem.Tag = "RotateRight";
        RotateRightMenuItem.Text = "Rotate right 90°";
        RotateRightMenuItem.ShortcutKeyDisplayString = "Ctrl+R";
        RotateRightMenuItem.ToolTipText = "Turn the selected shapes and images a quarter clockwise; their text stays level";
        RotateRightMenuItem.Click += CommandButton_Click;
        //
        // RotateLeftMenuItem
        //
        RotateLeftMenuItem.Name = "RotateLeftMenuItem";
        RotateLeftMenuItem.Tag = "RotateLeft";
        RotateLeftMenuItem.Text = "Rotate left 90°";
        RotateLeftMenuItem.ShortcutKeyDisplayString = "Ctrl+Shift+R";
        RotateLeftMenuItem.ToolTipText = "Turn the selected shapes and images a quarter counterclockwise";
        RotateLeftMenuItem.Click += CommandButton_Click;
        //
        // FlipHorizontalMenuItem
        //
        FlipHorizontalMenuItem.Name = "FlipHorizontalMenuItem";
        FlipHorizontalMenuItem.Tag = "FlipHorizontal";
        FlipHorizontalMenuItem.Text = "Flip horizontally";
        FlipHorizontalMenuItem.ToolTipText = "Mirror the selected shapes and images left to right";
        FlipHorizontalMenuItem.Click += CommandButton_Click;
        //
        // FlipVerticalMenuItem
        //
        FlipVerticalMenuItem.Name = "FlipVerticalMenuItem";
        FlipVerticalMenuItem.Tag = "FlipVertical";
        FlipVerticalMenuItem.Text = "Flip vertically";
        FlipVerticalMenuItem.ToolTipText = "Mirror the selected shapes and images top to bottom";
        FlipVerticalMenuItem.Click += CommandButton_Click;
        //
        // ImageSeparator
        //
        ImageSeparator.Name = "ImageSeparator";
        //
        // InsertImageMenuItem
        //
        InsertImageMenuItem.Name = "InsertImageMenuItem";
        InsertImageMenuItem.Tag = "InsertImage";
        InsertImageMenuItem.Text = "Insert image...";
        InsertImageMenuItem.ShortcutKeyDisplayString = "Ctrl+I";
        InsertImageMenuItem.ToolTipText = "Add SVG images, such as icons; you can also drop them on the canvas";
        InsertImageMenuItem.Click += CommandButton_Click;
        //
        // ResetSizeMenuItem
        //
        ResetSizeMenuItem.Name = "ResetSizeMenuItem";
        ResetSizeMenuItem.Tag = "ResetSize";
        ResetSizeMenuItem.Text = "Reset image size";
        ResetSizeMenuItem.ToolTipText = "Give the selected images the size they were inserted at";
        ResetSizeMenuItem.Click += CommandButton_Click;
        //
        // MermaidEditSeparator
        //
        MermaidEditSeparator.Name = "MermaidEditSeparator";
        //
        // EditMermaidMenuItem
        //
        EditMermaidMenuItem.Name = "EditMermaidMenuItem";
        EditMermaidMenuItem.Tag = "EditMermaid";
        EditMermaidMenuItem.Text = "Edit Mermaid...";
        EditMermaidMenuItem.ToolTipText = "Change the text of the selected Mermaid object (or double-click it)";
        EditMermaidMenuItem.Click += CommandButton_Click;
        //
        // ConvertMermaidMenuItem
        //
        ConvertMermaidMenuItem.Name = "ConvertMermaidMenuItem";
        ConvertMermaidMenuItem.Tag = "ConvertMermaid";
        ConvertMermaidMenuItem.Text = "Mermaid to shapes";
        ConvertMermaidMenuItem.ToolTipText = "Make the selected Mermaid objects the shapes and connectors they show";
        ConvertMermaidMenuItem.Click += CommandButton_Click;
        //
        // MermaidContextSeparator
        //
        MermaidContextSeparator.Name = "MermaidContextSeparator";
        //
        // EditMermaidContextMenuItem
        //
        EditMermaidContextMenuItem.Name = "EditMermaidContextMenuItem";
        EditMermaidContextMenuItem.Tag = "EditMermaid";
        EditMermaidContextMenuItem.Text = "Edit Mermaid...";
        EditMermaidContextMenuItem.Click += CommandButton_Click;
        //
        // ConvertMermaidContextMenuItem
        //
        ConvertMermaidContextMenuItem.Name = "ConvertMermaidContextMenuItem";
        ConvertMermaidContextMenuItem.Tag = "ConvertMermaid";
        ConvertMermaidContextMenuItem.Text = "Mermaid to shapes";
        ConvertMermaidContextMenuItem.Click += CommandButton_Click;
        //
        // FrontButton
        //
        FrontButton.Name = "FrontButton";
        FrontButton.Tag = "BringToFront";
        FrontButton.Text = "Front";
        FrontButton.ToolTipText = "Bring to front (Ctrl+])";
        FrontButton.Click += CommandButton_Click;
        //
        // BackButton
        //
        BackButton.Name = "BackButton";
        BackButton.Tag = "SendToBack";
        BackButton.Text = "Back";
        BackButton.ToolTipText = "Send to back (Ctrl+[)";
        BackButton.Click += CommandButton_Click;
        //
        // PanelsButton
        //
        PanelsButton.Alignment = ToolStripItemAlignment.Right;
        PanelsButton.Name = "PanelsButton";
        PanelsButton.Overflow = ToolStripItemOverflow.Never;
        PanelsButton.Text = "Panels";
        PanelsButton.ToolTipText = "Show or hide the side panel: images, layers and properties (F4)";
        PanelsButton.Click += PanelsButton_Click;
        //
        // SidePanelTabs
        //
        SidePanelTabs.Controls.Add(ImagesTab);
        SidePanelTabs.Controls.Add(LayersTab);
        SidePanelTabs.Controls.Add(PropertiesTab);
        SidePanelTabs.Dock = DockStyle.Right;
        SidePanelTabs.Name = "SidePanelTabs";
        SidePanelTabs.SelectedIndex = 0;
        SidePanelTabs.Size = new Size(260, 700);
        SidePanelTabs.TabIndex = 3;
        SidePanelTabs.Visible = false;
        SidePanelTabs.Deselected += SidePanelTabs_Deselected;
        SidePanelTabs.Selected += SidePanelTabs_Selected;
        //
        // PropertiesTab
        //
        PropertiesTab.Controls.Add(PropertiesPanel);
        PropertiesTab.Name = "PropertiesTab";
        PropertiesTab.Text = "Properties";
        PropertiesTab.UseVisualStyleBackColor = true;
        //
        // LayersTab
        //
        LayersTab.Controls.Add(LayersPanel);
        LayersTab.Name = "LayersTab";
        LayersTab.Text = "Layers";
        LayersTab.UseVisualStyleBackColor = true;
        //
        // ImagesTab
        //
        ImagesTab.Controls.Add(ImagesPanel);
        ImagesTab.Name = "ImagesTab";
        ImagesTab.Text = "Images";
        ImagesTab.UseVisualStyleBackColor = true;
        //
        // LayersPanel
        //
        LayersPanel.Controls.Add(LayersListView);
        LayersPanel.Controls.Add(LayersHintLabel);
        LayersPanel.Dock = DockStyle.Fill;
        LayersPanel.Name = "LayersPanel";
        LayersPanel.Padding = new Padding(4);
        LayersPanel.TabIndex = 5;
        //
        // LayersListView
        //
        LayersListView.BorderStyle = BorderStyle.None;
        LayersListView.Dock = DockStyle.Fill;
        LayersListView.HideSelection = false;
        LayersListView.LabelEdit = true;
        LayersListView.OwnerDraw = true;
        LayersListView.Name = "LayersListView";
        LayersListView.ShowItemToolTips = true;
        LayersListView.TabIndex = 0;
        LayersListView.View = View.Tile;
        LayersListView.AfterLabelEdit += LayersListView_AfterLabelEdit;
        LayersListView.BeforeLabelEdit += LayersListView_BeforeLabelEdit;
        LayersListView.DoubleClick += LayersListView_DoubleClick;
        LayersListView.DragDrop += LayersListView_DragDrop;
        LayersListView.DragLeave += LayersListView_DragLeave;
        LayersListView.DragOver += LayersListView_DragOver;
        LayersListView.DrawItem += LayersListView_DrawItem;
        LayersListView.ItemDrag += LayersListView_ItemDrag;
        LayersListView.KeyDown += LayersListView_KeyDown;
        LayersListView.MouseUp += LayersListView_MouseUp;
        LayersListView.SelectedIndexChanged += LayersListView_SelectedIndexChanged;
        LayersListView.Enter += LayersListView_FocusChanged;
        LayersListView.Leave += LayersListView_FocusChanged;
        LayersListView.Resize += LayersListView_Resize;
        //
        // LayersHintLabel
        //
        LayersHintLabel.Dock = DockStyle.Bottom;
        LayersHintLabel.ForeColor = SystemColors.GrayText;
        LayersHintLabel.Name = "LayersHintLabel";
        LayersHintLabel.Size = new Size(200, 64);
        LayersHintLabel.Text = "Front first. Drag to put in front or behind. Double-click or F2 to rename. The eye hides, the lock lets clicks through.";
        //
        // ImagesPanel
        //
        ImagesPanel.Controls.Add(ImagesListView);
        ImagesPanel.Controls.Add(ImagesEmptyLabel);
        ImagesPanel.Controls.Add(ImageSearchBox);
        ImagesPanel.Controls.Add(ImagesFolderButton);
        ImagesPanel.Controls.Add(OfficialIconsLinkLabel);
        ImagesPanel.Dock = DockStyle.Fill;
        ImagesPanel.Name = "ImagesPanel";
        ImagesPanel.Padding = new Padding(4);
        ImagesPanel.TabIndex = 4;
        //
        // ImagesListView
        //
        ImagesListView.BorderStyle = BorderStyle.None;
        ImagesListView.Dock = DockStyle.Fill;
        ImagesListView.MultiSelect = false;
        ImagesListView.Name = "ImagesListView";
        ImagesListView.OwnerDraw = true;
        ImagesListView.ShowItemToolTips = true;
        ImagesListView.TabIndex = 1;
        ImagesListView.View = View.LargeIcon;
        ImagesListView.DrawItem += ImagesListView_DrawItem;
        ImagesListView.ItemActivate += ImagesListView_ItemActivate;
        ImagesListView.ItemDrag += ImagesListView_ItemDrag;
        //
        // ImagesEmptyLabel
        //
        ImagesEmptyLabel.Dock = DockStyle.Fill;
        ImagesEmptyLabel.ForeColor = SystemColors.GrayText;
        ImagesEmptyLabel.Name = "ImagesEmptyLabel";
        ImagesEmptyLabel.Padding = new Padding(4, 8, 4, 0);
        ImagesEmptyLabel.Visible = false;
        //
        // ImageSearchBox
        //
        ImageSearchBox.Dock = DockStyle.Top;
        ImageSearchBox.Name = "ImageSearchBox";
        ImageSearchBox.PlaceholderText = "Search images";
        ImageSearchBox.TabIndex = 0;
        ImageSearchBox.TextChanged += ImageSearchBox_TextChanged;
        //
        // ImagesFolderButton
        //
        ImagesFolderButton.AutoSize = true;
        ImagesFolderButton.Dock = DockStyle.Bottom;
        ImagesFolderButton.Name = "ImagesFolderButton";
        ImagesFolderButton.TabIndex = 2;
        ImagesFolderButton.Text = "Open the images folder";
        ImagesFolderButton.UseVisualStyleBackColor = true;
        ImagesFolderButton.Click += ImagesFolderButton_Click;
        //
        // OfficialIconsLinkLabel
        //
        OfficialIconsLinkLabel.Dock = DockStyle.Bottom;
        OfficialIconsLinkLabel.Name = "OfficialIconsLinkLabel";
        OfficialIconsLinkLabel.Padding = new Padding(0, 4, 0, 0);
        OfficialIconsLinkLabel.Size = new Size(220, 40);
        OfficialIconsLinkLabel.TabIndex = 3;
        OfficialIconsLinkLabel.TabStop = true;
        OfficialIconsLinkLabel.Text = "Official icons to download, then copy into the folder: Azure, AWS";
        OfficialIconsLinkLabel.LinkClicked += OfficialIconsLinkLabel_LinkClicked;
        //
        // PropertiesPanel
        //
        PropertiesPanel.AutoScroll = true;
        PropertiesPanel.Controls.Add(PropertiesTable);
        PropertiesPanel.Dock = DockStyle.Fill;
        PropertiesPanel.Name = "PropertiesPanel";
        PropertiesPanel.TabIndex = 3;
        //
        // PropertiesTable
        //
        PropertiesTable.AutoSize = true;
        PropertiesTable.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        PropertiesTable.ColumnCount = 3;
        PropertiesTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
        PropertiesTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        PropertiesTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30F));
        PropertiesTable.Controls.Add(PropertiesTitleLabel, 0, 0);

        PropertiesTable.SetColumnSpan(PropertiesTitleLabel, 3);
        PropertiesTable.Controls.Add(NameLabel, 0, 1);
        PropertiesTable.Controls.Add(NamePropertyBox, 1, 1);
        PropertiesTable.SetColumnSpan(NamePropertyBox, 2);
        PropertiesTable.Controls.Add(TextLabel, 0, 2);

        PropertiesTable.Controls.Add(TextPropertyBox, 1, 2);

        PropertiesTable.SetColumnSpan(TextPropertyBox, 2);
        PropertiesTable.Controls.Add(XLabel, 0, 3);

        PropertiesTable.Controls.Add(XBox, 1, 3);

        PropertiesTable.Controls.Add(XLockCheckBox, 2, 3);

        PropertiesTable.Controls.Add(YLabel, 0, 4);

        PropertiesTable.Controls.Add(YBox, 1, 4);

        PropertiesTable.Controls.Add(YLockCheckBox, 2, 4);

        PropertiesTable.Controls.Add(WidthLabel, 0, 5);

        PropertiesTable.Controls.Add(WidthBox, 1, 5);

        PropertiesTable.Controls.Add(WidthLockCheckBox, 2, 5);

        PropertiesTable.Controls.Add(HeightLabel, 0, 6);

        PropertiesTable.Controls.Add(HeightBox, 1, 6);

        PropertiesTable.Controls.Add(HeightLockCheckBox, 2, 6);
        PropertiesTable.Controls.Add(ProportionsCheckBox, 1, 7);
        PropertiesTable.SetColumnSpan(ProportionsCheckBox, 2);
        PropertiesTable.Controls.Add(ResetSizeButton, 1, 8);
        PropertiesTable.SetColumnSpan(ResetSizeButton, 2);

        PropertiesTable.Controls.Add(CornerRadiusLabel, 0, 9);
        PropertiesTable.Controls.Add(CornerRadiusBox, 1, 9);
        PropertiesTable.SetColumnSpan(CornerRadiusBox, 2);
        PropertiesTable.Controls.Add(BottomCornerRadiusLabel, 0, 10);
        PropertiesTable.Controls.Add(BottomCornerRadiusBox, 1, 10);
        PropertiesTable.SetColumnSpan(BottomCornerRadiusBox, 2);
        PropertiesTable.Controls.Add(FillLabel, 0, 11);
        PropertiesTable.Controls.Add(FillColorButton, 1, 11);
        PropertiesTable.SetColumnSpan(FillColorButton, 2);
        PropertiesTable.Controls.Add(TitleFillLabel, 0, 12);
        PropertiesTable.Controls.Add(TitleFillColorButton, 1, 12);
        PropertiesTable.SetColumnSpan(TitleFillColorButton, 2);
        PropertiesTable.Controls.Add(LineLabel, 0, 13);
        PropertiesTable.Controls.Add(LineColorButton, 1, 13);
        PropertiesTable.SetColumnSpan(LineColorButton, 2);
        PropertiesTable.Controls.Add(LineWidthLabel, 0, 14);
        PropertiesTable.Controls.Add(LineWidthBox, 1, 14);
        PropertiesTable.SetColumnSpan(LineWidthBox, 2);
        PropertiesTable.Controls.Add(DashedCheckBox, 1, 15);
        PropertiesTable.SetColumnSpan(DashedCheckBox, 2);
        PropertiesTable.Controls.Add(TextColorLabel, 0, 16);
        PropertiesTable.Controls.Add(TextColorButton, 1, 16);
        PropertiesTable.SetColumnSpan(TextColorButton, 2);
        PropertiesTable.Controls.Add(FontFamilyLabel, 0, 17);
        PropertiesTable.Controls.Add(FontFamilyBox, 1, 17);
        PropertiesTable.SetColumnSpan(FontFamilyBox, 2);
        PropertiesTable.Controls.Add(FontSizeLabel, 0, 18);
        PropertiesTable.Controls.Add(FontSizeBox, 1, 18);
        PropertiesTable.Controls.Add(TextAlignLabel, 0, 19);
        PropertiesTable.Controls.Add(TextAlignPropertyBox, 1, 19);
        PropertiesTable.SetColumnSpan(TextAlignPropertyBox, 2);
        PropertiesTable.SetColumnSpan(FontSizeBox, 2);
        PropertiesTable.Controls.Add(TextOutlineLabel, 0, 20);
        PropertiesTable.Controls.Add(TextOutlineColorButton, 1, 20);
        PropertiesTable.SetColumnSpan(TextOutlineColorButton, 2);
        PropertiesTable.Controls.Add(TextOutlineWidthLabel, 0, 21);
        PropertiesTable.Controls.Add(TextOutlineWidthBox, 1, 21);
        PropertiesTable.SetColumnSpan(TextOutlineWidthBox, 2);
        PropertiesTable.Controls.Add(RoutingLabel, 0, 22);
        PropertiesTable.Controls.Add(RoutingPropertyBox, 1, 22);
        PropertiesTable.SetColumnSpan(RoutingPropertyBox, 2);
        PropertiesTable.Controls.Add(ArrowsLabel, 0, 23);
        PropertiesTable.Controls.Add(ArrowsPropertyBox, 1, 23);
        PropertiesTable.SetColumnSpan(ArrowsPropertyBox, 2);
        PropertiesTable.Controls.Add(DirectionLabel, 0, 24);
        PropertiesTable.Controls.Add(DirectionPropertyBox, 1, 24);
        PropertiesTable.SetColumnSpan(DirectionPropertyBox, 2);
        PropertiesTable.Controls.Add(HeaderCheckBox, 1, 25);
        PropertiesTable.SetColumnSpan(HeaderCheckBox, 2);
        PropertiesTable.Dock = DockStyle.Top;
        PropertiesTable.Name = "PropertiesTable";
        PropertiesTable.Padding = new Padding(6);
        PropertiesTable.RowCount = 26;
        PropertiesTable.TabIndex = 0;
        //
        // PropertiesTitleLabel
        //
        PropertiesTitleLabel.AutoSize = true;
        PropertiesTitleLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        PropertiesTitleLabel.Margin = new Padding(3, 3, 3, 9);
        PropertiesTitleLabel.Name = "PropertiesTitleLabel";
        //
        // NameLabel
        //
        NameLabel.Anchor = AnchorStyles.Left;
        NameLabel.AutoSize = true;
        NameLabel.Name = "NameLabel";
        NameLabel.Text = "Name";
        //
        // NamePropertyBox
        //
        NamePropertyBox.Dock = DockStyle.Fill;
        NamePropertyBox.Name = "NamePropertyBox";
        NamePropertyBox.PlaceholderText = "Shown in the layers";
        NamePropertyBox.TabIndex = 0;
        NamePropertyBox.KeyDown += NamePropertyBox_KeyDown;
        NamePropertyBox.Leave += NamePropertyBox_Leave;
        //
        // TextLabel
        //
        TextLabel.Anchor = AnchorStyles.Left;
        TextLabel.AutoSize = true;
        TextLabel.Name = "TextLabel";
        TextLabel.Text = "Text";
        //
        // TextPropertyBox
        //
        TextPropertyBox.AcceptsReturn = true;
        TextPropertyBox.Dock = DockStyle.Fill;
        TextPropertyBox.Multiline = true;
        TextPropertyBox.Name = "TextPropertyBox";
        TextPropertyBox.Size = new Size(120, 60);
        TextPropertyBox.TabIndex = 0;
        TextPropertyBox.KeyDown += TextPropertyBox_KeyDown;
        TextPropertyBox.Leave += TextPropertyBox_Leave;
        //
        // XLabel
        //
        XLabel.Anchor = AnchorStyles.Left;
        XLabel.AutoSize = true;
        XLabel.Name = "XLabel";
        XLabel.Text = "X";
        //
        // XBox
        //
        XBox.Dock = DockStyle.Fill;
        XBox.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
        XBox.Minimum = new decimal(new int[] { 100000, 0, 0, int.MinValue });
        XBox.Name = "XBox";
        XBox.TabIndex = 1;
        XBox.ValueChanged += BoundsBox_ValueChanged;
        //
        // YLabel
        //
        YLabel.Anchor = AnchorStyles.Left;
        YLabel.AutoSize = true;
        YLabel.Name = "YLabel";
        YLabel.Text = "Y";
        //
        // YBox
        //
        YBox.Dock = DockStyle.Fill;
        YBox.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
        YBox.Minimum = new decimal(new int[] { 100000, 0, 0, int.MinValue });
        YBox.Name = "YBox";
        YBox.TabIndex = 2;
        YBox.ValueChanged += BoundsBox_ValueChanged;
        //
        // WidthLabel
        //
        WidthLabel.Anchor = AnchorStyles.Left;
        WidthLabel.AutoSize = true;
        WidthLabel.Name = "WidthLabel";
        WidthLabel.Text = "Width";
        //
        // WidthBox
        //
        WidthBox.Dock = DockStyle.Fill;
        WidthBox.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
        WidthBox.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        WidthBox.Name = "WidthBox";
        WidthBox.TabIndex = 3;
        WidthBox.Value = new decimal(new int[] { 10, 0, 0, 0 });
        WidthBox.ValueChanged += BoundsBox_ValueChanged;
        //
        // HeightLabel
        //
        HeightLabel.Anchor = AnchorStyles.Left;
        HeightLabel.AutoSize = true;
        HeightLabel.Name = "HeightLabel";
        HeightLabel.Text = "Height";
        //
        // HeightBox
        //
        HeightBox.Dock = DockStyle.Fill;
        HeightBox.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
        HeightBox.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        HeightBox.Name = "HeightBox";
        HeightBox.TabIndex = 4;
        HeightBox.Value = new decimal(new int[] { 10, 0, 0, 0 });
        HeightBox.ValueChanged += BoundsBox_ValueChanged;
        //
        // XLockCheckBox
        //
        XLockCheckBox.Appearance = Appearance.Button;
        XLockCheckBox.Dock = DockStyle.Fill;
        XLockCheckBox.Font = new Font("Segoe UI Symbol", 9F);
        XLockCheckBox.Margin = new Padding(0, 3, 0, 3);
        XLockCheckBox.Name = "XLockCheckBox";
        XLockCheckBox.Tag = "X";
        XLockCheckBox.Text = "\U0001F513";
        XLockCheckBox.TextAlign = ContentAlignment.MiddleCenter;
        PropertiesToolTip.SetToolTip(XLockCheckBox, "Lock X: moving the shape leaves its X as it is");
        XLockCheckBox.CheckedChanged += LockCheckBox_CheckedChanged;
        //
        // YLockCheckBox
        //
        YLockCheckBox.Appearance = Appearance.Button;
        YLockCheckBox.Dock = DockStyle.Fill;
        YLockCheckBox.Font = new Font("Segoe UI Symbol", 9F);
        YLockCheckBox.Margin = new Padding(0, 3, 0, 3);
        YLockCheckBox.Name = "YLockCheckBox";
        YLockCheckBox.Tag = "Y";
        YLockCheckBox.Text = "\U0001F513";
        YLockCheckBox.TextAlign = ContentAlignment.MiddleCenter;
        PropertiesToolTip.SetToolTip(YLockCheckBox, "Lock Y: moving the shape leaves its Y as it is");
        YLockCheckBox.CheckedChanged += LockCheckBox_CheckedChanged;
        //
        // WidthLockCheckBox
        //
        WidthLockCheckBox.Appearance = Appearance.Button;
        WidthLockCheckBox.Dock = DockStyle.Fill;
        WidthLockCheckBox.Font = new Font("Segoe UI Symbol", 9F);
        WidthLockCheckBox.Margin = new Padding(0, 3, 0, 3);
        WidthLockCheckBox.Name = "WidthLockCheckBox";
        WidthLockCheckBox.Tag = "Width";
        WidthLockCheckBox.Text = "\U0001F513";
        WidthLockCheckBox.TextAlign = ContentAlignment.MiddleCenter;
        PropertiesToolTip.SetToolTip(WidthLockCheckBox, "Lock the width: scaling the shape leaves its width as it is");
        WidthLockCheckBox.CheckedChanged += LockCheckBox_CheckedChanged;
        //
        // HeightLockCheckBox
        //
        HeightLockCheckBox.Appearance = Appearance.Button;
        HeightLockCheckBox.Dock = DockStyle.Fill;
        HeightLockCheckBox.Font = new Font("Segoe UI Symbol", 9F);
        HeightLockCheckBox.Margin = new Padding(0, 3, 0, 3);
        HeightLockCheckBox.Name = "HeightLockCheckBox";
        HeightLockCheckBox.Tag = "Height";
        HeightLockCheckBox.Text = "\U0001F513";
        HeightLockCheckBox.TextAlign = ContentAlignment.MiddleCenter;
        PropertiesToolTip.SetToolTip(HeightLockCheckBox, "Lock the height: scaling the shape leaves its height as it is");
        HeightLockCheckBox.CheckedChanged += LockCheckBox_CheckedChanged;
        //
        // CornerRadiusLabel
        //
        CornerRadiusLabel.Anchor = AnchorStyles.Left;
        CornerRadiusLabel.AutoSize = true;
        CornerRadiusLabel.Name = "CornerRadiusLabel";
        CornerRadiusLabel.Text = "Top corners";
        //
        // CornerRadiusBox
        //
        CornerRadiusBox.Dock = DockStyle.Fill;
        CornerRadiusBox.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
        CornerRadiusBox.Name = "CornerRadiusBox";
        CornerRadiusBox.TabIndex = 5;
        CornerRadiusBox.ValueChanged += CornerRadiusBox_ValueChanged;
        PropertiesToolTip.SetToolTip(CornerRadiusBox, "How round the top corners are, the title band's too");
        //
        // BottomCornerRadiusLabel
        //
        BottomCornerRadiusLabel.Anchor = AnchorStyles.Left;
        BottomCornerRadiusLabel.AutoSize = true;
        BottomCornerRadiusLabel.Name = "BottomCornerRadiusLabel";
        BottomCornerRadiusLabel.Text = "Bottom corners";
        //
        // BottomCornerRadiusBox
        //
        BottomCornerRadiusBox.Dock = DockStyle.Fill;
        BottomCornerRadiusBox.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
        BottomCornerRadiusBox.Name = "BottomCornerRadiusBox";
        BottomCornerRadiusBox.TabIndex = 22;
        BottomCornerRadiusBox.ValueChanged += BottomCornerRadiusBox_ValueChanged;
        //
        // FillLabel
        //
        FillLabel.Anchor = AnchorStyles.Left;
        FillLabel.AutoSize = true;
        FillLabel.Name = "FillLabel";
        FillLabel.Text = "Fill";
        //
        // FillColorButton
        //
        FillColorButton.Dock = DockStyle.Fill;
        FillColorButton.FlatStyle = FlatStyle.Flat;
        FillColorButton.Name = "FillColorButton";
        FillColorButton.TabIndex = 6;
        FillColorButton.Click += FillColorButton_Click;
        //
        // TitleFillLabel
        //
        TitleFillLabel.Anchor = AnchorStyles.Left;
        TitleFillLabel.AutoSize = true;
        TitleFillLabel.Name = "TitleFillLabel";
        TitleFillLabel.Text = "Title fill";
        //
        // TitleFillColorButton
        //
        TitleFillColorButton.Dock = DockStyle.Fill;
        TitleFillColorButton.FlatStyle = FlatStyle.Flat;
        TitleFillColorButton.Name = "TitleFillColorButton";
        TitleFillColorButton.TabIndex = 21;
        TitleFillColorButton.Click += TitleFillColorButton_Click;
        //
        // LineLabel
        //
        LineLabel.Anchor = AnchorStyles.Left;
        LineLabel.AutoSize = true;
        LineLabel.Name = "LineLabel";
        LineLabel.Text = "Border";
        //
        // LineColorButton
        //
        LineColorButton.Dock = DockStyle.Fill;
        LineColorButton.FlatStyle = FlatStyle.Flat;
        LineColorButton.Name = "LineColorButton";
        LineColorButton.TabIndex = 7;
        LineColorButton.Click += LineColorButton_Click;
        //
        // LineWidthLabel
        //
        LineWidthLabel.Anchor = AnchorStyles.Left;
        LineWidthLabel.AutoSize = true;
        LineWidthLabel.Name = "LineWidthLabel";
        LineWidthLabel.Text = "Border width";
        //
        // LineWidthBox
        //
        LineWidthBox.Dock = DockStyle.Fill;
        LineWidthBox.Name = "LineWidthBox";
        LineWidthBox.TabIndex = 8;
        LineWidthBox.ValueChanged += LineWidthBox_ValueChanged;
        //
        // ProportionsCheckBox
        //
        ProportionsCheckBox.AutoSize = true;
        ProportionsCheckBox.Name = "ProportionsCheckBox";
        ProportionsCheckBox.TabIndex = 18;
        ProportionsCheckBox.Tag = "AspectRatio";
        ProportionsCheckBox.Text = "Keep proportions";
        PropertiesToolTip.SetToolTip(ProportionsCheckBox, "Scaling the shape keeps its width and height in proportion");
        ProportionsCheckBox.CheckedChanged += ProportionsCheckBox_CheckedChanged;
        //
        // ResetSizeButton
        //
        ResetSizeButton.AutoSize = true;
        ResetSizeButton.Name = "ResetSizeButton";
        ResetSizeButton.TabIndex = 19;
        ResetSizeButton.Text = "Reset size";
        ResetSizeButton.UseVisualStyleBackColor = true;
        PropertiesToolTip.SetToolTip(ResetSizeButton, "Give the selected images the size they were inserted at");
        ResetSizeButton.Click += ResetSizeButton_Click;
        //
        // DashedCheckBox
        //
        DashedCheckBox.AutoSize = true;
        DashedCheckBox.Name = "DashedCheckBox";
        DashedCheckBox.TabIndex = 9;
        DashedCheckBox.Text = "Dashed";
        DashedCheckBox.CheckedChanged += DashedCheckBox_CheckedChanged;
        //
        // HeaderCheckBox
        //
        HeaderCheckBox.AutoSize = true;
        HeaderCheckBox.Name = "HeaderCheckBox";
        HeaderCheckBox.TabIndex = 31;
        HeaderCheckBox.Text = "Header row";
        PropertiesToolTip.SetToolTip(HeaderCheckBox, "The table's first row in bold, on the header fill");
        HeaderCheckBox.CheckedChanged += HeaderCheckBox_CheckedChanged;
        //
        // TextColorLabel
        //
        TextColorLabel.Anchor = AnchorStyles.Left;
        TextColorLabel.AutoSize = true;
        TextColorLabel.Name = "TextColorLabel";
        TextColorLabel.Text = "Text color";
        //
        // TextColorButton
        //
        TextColorButton.Dock = DockStyle.Fill;
        TextColorButton.FlatStyle = FlatStyle.Flat;
        TextColorButton.Name = "TextColorButton";
        TextColorButton.TabIndex = 10;
        TextColorButton.Click += TextColorButton_Click;
        //
        // FontFamilyLabel
        //
        FontFamilyLabel.Anchor = AnchorStyles.Left;
        FontFamilyLabel.AutoSize = true;
        FontFamilyLabel.Name = "FontFamilyLabel";
        FontFamilyLabel.Text = "Font";
        //
        // FontFamilyBox
        //
        FontFamilyBox.Dock = DockStyle.Fill;
        FontFamilyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        FontFamilyBox.DropDownWidth = 220;
        FontFamilyBox.Name = "FontFamilyBox";
        FontFamilyBox.TabIndex = 14;
        FontFamilyBox.SelectedIndexChanged += FontFamilyBox_SelectedIndexChanged;
        //
        // FontSizeLabel
        //
        FontSizeLabel.Anchor = AnchorStyles.Left;
        FontSizeLabel.AutoSize = true;
        FontSizeLabel.Name = "FontSizeLabel";
        FontSizeLabel.Text = "Text size";
        //
        // FontSizeBox
        //
        FontSizeBox.Dock = DockStyle.Fill;
        FontSizeBox.Maximum = new decimal(new int[] { 400, 0, 0, 0 });
        FontSizeBox.Minimum = new decimal(new int[] { 6, 0, 0, 0 });
        FontSizeBox.Name = "FontSizeBox";
        FontSizeBox.TabIndex = 11;
        FontSizeBox.Value = new decimal(new int[] { 6, 0, 0, 0 });
        FontSizeBox.ValueChanged += FontSizeBox_ValueChanged;
        //
        // TextAlignLabel
        //
        TextAlignLabel.Anchor = AnchorStyles.Left;
        TextAlignLabel.AutoSize = true;
        TextAlignLabel.Name = "TextAlignLabel";
        TextAlignLabel.Text = "Text align";
        //
        // TextAlignPropertyBox
        //
        TextAlignPropertyBox.Dock = DockStyle.Fill;
        TextAlignPropertyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        TextAlignPropertyBox.Name = "TextAlignPropertyBox";
        TextAlignPropertyBox.TabIndex = 20;
        TextAlignPropertyBox.SelectedIndexChanged += TextAlignPropertyBox_SelectedIndexChanged;
        //
        // TextOutlineLabel
        //
        TextOutlineLabel.Anchor = AnchorStyles.Left;
        TextOutlineLabel.AutoSize = true;
        TextOutlineLabel.Name = "TextOutlineLabel";
        TextOutlineLabel.Text = "Text edge";
        //
        // TextOutlineColorButton
        //
        TextOutlineColorButton.Dock = DockStyle.Fill;
        TextOutlineColorButton.FlatStyle = FlatStyle.Flat;
        TextOutlineColorButton.Name = "TextOutlineColorButton";
        TextOutlineColorButton.TabIndex = 15;
        TextOutlineColorButton.Click += TextOutlineColorButton_Click;
        //
        // TextOutlineWidthLabel
        //
        TextOutlineWidthLabel.Anchor = AnchorStyles.Left;
        TextOutlineWidthLabel.AutoSize = true;
        TextOutlineWidthLabel.Name = "TextOutlineWidthLabel";
        TextOutlineWidthLabel.Text = "Edge width";
        //
        // TextOutlineWidthBox
        //
        TextOutlineWidthBox.Dock = DockStyle.Fill;
        TextOutlineWidthBox.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
        TextOutlineWidthBox.Name = "TextOutlineWidthBox";
        TextOutlineWidthBox.TabIndex = 16;
        TextOutlineWidthBox.ValueChanged += TextOutlineWidthBox_ValueChanged;
        //
        // RoutingLabel
        //
        RoutingLabel.Anchor = AnchorStyles.Left;
        RoutingLabel.AutoSize = true;
        RoutingLabel.Name = "RoutingLabel";
        RoutingLabel.Text = "Route";
        //
        // RoutingPropertyBox
        //
        RoutingPropertyBox.Dock = DockStyle.Fill;
        RoutingPropertyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        RoutingPropertyBox.Name = "RoutingPropertyBox";
        RoutingPropertyBox.TabIndex = 12;
        RoutingPropertyBox.SelectedIndexChanged += RoutingPropertyBox_SelectedIndexChanged;
        //
        // ArrowsLabel
        //
        ArrowsLabel.Anchor = AnchorStyles.Left;
        ArrowsLabel.AutoSize = true;
        ArrowsLabel.Name = "ArrowsLabel";
        ArrowsLabel.Text = "Arrows";
        //
        // ArrowsPropertyBox
        //
        ArrowsPropertyBox.Dock = DockStyle.Fill;
        ArrowsPropertyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        ArrowsPropertyBox.Name = "ArrowsPropertyBox";
        ArrowsPropertyBox.TabIndex = 13;
        ArrowsPropertyBox.SelectedIndexChanged += ArrowsPropertyBox_SelectedIndexChanged;
        //
        // DirectionLabel
        //
        DirectionLabel.Anchor = AnchorStyles.Left;
        DirectionLabel.AutoSize = true;
        DirectionLabel.Name = "DirectionLabel";
        DirectionLabel.Text = "Direction";
        //
        // DirectionPropertyBox
        //
        DirectionPropertyBox.Dock = DockStyle.Fill;
        DirectionPropertyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        DirectionPropertyBox.Name = "DirectionPropertyBox";
        DirectionPropertyBox.TabIndex = 17;
        DirectionPropertyBox.SelectedIndexChanged += DirectionPropertyBox_SelectedIndexChanged;
        //
        // ViewDropDownButton
        //
        ViewDropDownButton.Alignment = ToolStripItemAlignment.Right;
        ViewDropDownButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ViewDropDownButton.DropDownItems.AddRange(new ToolStripItem[] { TopLeftMenuItem, CenterMenuItem, ZoomResetMenuItem, ResetSettingsSeparator, ResetSettingsMenuItem });
        ViewDropDownButton.Name = "ViewDropDownButton";
        ViewDropDownButton.Overflow = ToolStripItemOverflow.Never;
        ViewDropDownButton.Text = "View";
        ViewDropDownButton.ToolTipText = "Bring the diagram, or what's selected, into the window";
        //
        // TopLeftMenuItem
        //
        TopLeftMenuItem.Name = "TopLeftMenuItem";
        TopLeftMenuItem.ShortcutKeyDisplayString = "Home";
        TopLeftMenuItem.Text = "Go to the top left";
        TopLeftMenuItem.ToolTipText = "Put the top left corner of what's selected, or of the whole diagram, at the window's";
        TopLeftMenuItem.Click += TopLeftMenuItem_Click;
        //
        // CenterMenuItem
        //
        CenterMenuItem.Name = "CenterMenuItem";
        CenterMenuItem.ShortcutKeyDisplayString = "Shift+Home";
        CenterMenuItem.Text = "Center";
        CenterMenuItem.ToolTipText = "Put what's selected, or the whole diagram, in the middle of the window";
        CenterMenuItem.Click += CenterMenuItem_Click;
        //
        // ZoomResetMenuItem
        //
        ZoomResetMenuItem.Name = "ZoomResetMenuItem";
        ZoomResetMenuItem.ShortcutKeyDisplayString = "Ctrl+0";
        ZoomResetMenuItem.Tag = "ZoomReset";
        ZoomResetMenuItem.Text = "Zoom to 100%";
        ZoomResetMenuItem.Click += CommandButton_Click;
        //
        // ResetSettingsSeparator
        //
        ResetSettingsSeparator.Name = "ResetSettingsSeparator";
        //
        // ResetSettingsMenuItem
        //
        ResetSettingsMenuItem.Name = "ResetSettingsMenuItem";
        ResetSettingsMenuItem.Tag = "ResetSettings";
        ResetSettingsMenuItem.Text = "Reset settings to default...";
        ResetSettingsMenuItem.ToolTipText = "The style of new shapes, the theme, routing, arrow heads and the side panel as they were at first";
        ResetSettingsMenuItem.Click += CommandButton_Click;
        //
        // ZoomLabel
        //
        ZoomLabel.Alignment = ToolStripItemAlignment.Right;
        ZoomLabel.IsLink = true;
        ZoomLabel.LinkBehavior = LinkBehavior.HoverUnderline;
        ZoomLabel.LinkColor = SystemColors.ControlText;
        ZoomLabel.Name = "ZoomLabel";
        ZoomLabel.Overflow = ToolStripItemOverflow.Never;
        ZoomLabel.ToolTipText = "Ctrl+wheel to zoom. Click, or Ctrl+0, for 100%";
        ZoomLabel.Click += ZoomLabel_Click;
        //
        // Canvas
        //
        Canvas.Controls.Add(TextInputBox);
        Canvas.Controls.Add(QuickBar);
        Canvas.Dock = DockStyle.Fill;
        Canvas.Name = "Canvas";
        Canvas.TabIndex = 0;
        Canvas.Paint += Canvas_Paint;
        Canvas.MouseDown += Canvas_MouseDown;
        Canvas.MouseMove += Canvas_MouseMove;
        Canvas.MouseUp += Canvas_MouseUp;
        Canvas.MouseDoubleClick += Canvas_MouseDoubleClick;
        Canvas.MouseLeave += Canvas_MouseLeave;
        Canvas.MouseWheel += Canvas_MouseWheel;
        Canvas.DragEnter += Canvas_DragEnter;
        Canvas.DragDrop += Canvas_DragDrop;
        //
        // QuickBar
        //
        QuickBar.CanOverflow = false;
        QuickBar.Dock = DockStyle.None;
        QuickBar.GripStyle = ToolStripGripStyle.Hidden;
        QuickBar.Items.AddRange(new ToolStripItem[] { QuickStylesButton, QuickFillButton, QuickLineButton, QuickLineWidthComboBox, QuickTextColorButton, QuickFontComboBox, QuickFontSizeComboBox, QuickBoldButton, QuickItalicButton, QuickAlignLeftButton, QuickAlignCenterButton, QuickAlignRightButton, QuickRoutingComboBox, QuickArrowsComboBox });
        QuickBar.Name = "QuickBar";
        QuickBar.Padding = new Padding(2);
        QuickBar.TabIndex = 1;
        QuickBar.Visible = false;
        //
        // QuickStylesButton
        //
        QuickStylesButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        QuickStylesButton.Name = "QuickStylesButton";
        QuickStylesButton.Text = "Styles";
        QuickStylesButton.ToolTipText = "Ready-made looks from the diagram's theme: fill, border and text colors at once";
        //
        // QuickFillButton
        //
        QuickFillButton.Name = "QuickFillButton";
        QuickFillButton.Text = "Fill";
        QuickFillButton.ToolTipText = "Fill color";
        QuickFillButton.Click += QuickFillButton_Click;
        //
        // QuickLineButton
        //
        QuickLineButton.Name = "QuickLineButton";
        QuickLineButton.Text = "Line";
        QuickLineButton.ToolTipText = "Line or border color";
        QuickLineButton.Click += QuickLineButton_Click;
        //
        // QuickTextColorButton
        //
        QuickTextColorButton.Name = "QuickTextColorButton";
        QuickTextColorButton.Text = "Text";
        QuickTextColorButton.ToolTipText = "Text color";
        QuickTextColorButton.Click += QuickTextColorButton_Click;
        //
        // QuickFontComboBox
        //
        QuickFontComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QuickFontComboBox.FlatStyle = FlatStyle.System;
        QuickFontComboBox.Name = "QuickFontComboBox";
        QuickFontComboBox.Size = new Size(140, 23);
        QuickFontComboBox.ToolTipText = "Font";
        QuickFontComboBox.SelectedIndexChanged += QuickFontComboBox_SelectedIndexChanged;
        QuickFontComboBox.DropDownClosed += QuickComboBox_DropDownClosed;
        //
        // QuickFontSizeComboBox
        //
        QuickFontSizeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QuickFontSizeComboBox.FlatStyle = FlatStyle.System;
        QuickFontSizeComboBox.Name = "QuickFontSizeComboBox";
        QuickFontSizeComboBox.Size = new Size(60, 23);
        QuickFontSizeComboBox.ToolTipText = "Text size";
        QuickFontSizeComboBox.SelectedIndexChanged += QuickFontSizeComboBox_SelectedIndexChanged;
        QuickFontSizeComboBox.DropDownClosed += QuickComboBox_DropDownClosed;
        //
        // QuickLineWidthComboBox
        //
        QuickLineWidthComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QuickLineWidthComboBox.FlatStyle = FlatStyle.System;
        QuickLineWidthComboBox.Name = "QuickLineWidthComboBox";
        QuickLineWidthComboBox.Size = new Size(60, 23);
        QuickLineWidthComboBox.ToolTipText = "Line width";
        QuickLineWidthComboBox.SelectedIndexChanged += QuickLineWidthComboBox_SelectedIndexChanged;
        QuickLineWidthComboBox.DropDownClosed += QuickComboBox_DropDownClosed;
        //
        // QuickBoldButton
        //
        QuickBoldButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        QuickBoldButton.Name = "QuickBoldButton";
        QuickBoldButton.Text = "B";
        QuickBoldButton.ToolTipText = "Bold (Ctrl+B)";
        QuickBoldButton.Click += QuickBoldButton_Click;
        //
        // QuickItalicButton
        //
        QuickItalicButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        QuickItalicButton.Name = "QuickItalicButton";
        QuickItalicButton.Text = "I";
        QuickItalicButton.ToolTipText = "Italic";
        QuickItalicButton.Click += QuickItalicButton_Click;
        //
        // QuickAlignLeftButton
        //
        QuickAlignLeftButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        QuickAlignLeftButton.Name = "QuickAlignLeftButton";
        QuickAlignLeftButton.ToolTipText = "Align the text left";
        QuickAlignLeftButton.Click += QuickAlignButton_Click;
        //
        // QuickAlignCenterButton
        //
        QuickAlignCenterButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        QuickAlignCenterButton.Name = "QuickAlignCenterButton";
        QuickAlignCenterButton.ToolTipText = "Center the text";
        QuickAlignCenterButton.Click += QuickAlignButton_Click;
        //
        // QuickAlignRightButton
        //
        QuickAlignRightButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        QuickAlignRightButton.Name = "QuickAlignRightButton";
        QuickAlignRightButton.ToolTipText = "Align the text right";
        QuickAlignRightButton.Click += QuickAlignButton_Click;
        //
        // QuickRoutingComboBox
        //
        QuickRoutingComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QuickRoutingComboBox.FlatStyle = FlatStyle.System;
        QuickRoutingComboBox.Name = "QuickRoutingComboBox";
        QuickRoutingComboBox.Size = new Size(80, 23);
        QuickRoutingComboBox.ToolTipText = "How connectors go between shapes";
        QuickRoutingComboBox.SelectedIndexChanged += QuickRoutingComboBox_SelectedIndexChanged;
        QuickRoutingComboBox.DropDownClosed += QuickComboBox_DropDownClosed;
        //
        // QuickArrowsComboBox
        //
        QuickArrowsComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        QuickArrowsComboBox.FlatStyle = FlatStyle.System;
        QuickArrowsComboBox.Name = "QuickArrowsComboBox";
        QuickArrowsComboBox.Size = new Size(110, 23);
        QuickArrowsComboBox.ToolTipText = "Arrows";
        QuickArrowsComboBox.SelectedIndexChanged += QuickArrowsComboBox_SelectedIndexChanged;
        QuickArrowsComboBox.DropDownClosed += QuickComboBox_DropDownClosed;
        //
        // TextInputBox
        //
        TextInputBox.BorderStyle = BorderStyle.FixedSingle;
        TextInputBox.DetectUrls = false;
        TextInputBox.Name = "TextInputBox";
        TextInputBox.TabIndex = 0;
        TextInputBox.ScrollBars = RichTextBoxScrollBars.None;
        TextInputBox.Visible = false;
        TextInputBox.KeyDown += TextInputBox_KeyDown;
        TextInputBox.Leave += TextInputBox_Leave;
        //
        // AutosaveTimer
        //
        AutosaveTimer.Enabled = true;
        AutosaveTimer.Interval = 10000;
        AutosaveTimer.Tick += AutosaveTimer_Tick;
        //
        // DiagramEditorForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1280, 760);
        Controls.Add(Canvas);
        Controls.Add(SidePanelTabs);
        Controls.Add(ToolsStrip);
        Controls.Add(StyleStrip);
        Controls.Add(StatusBar);
        KeyPreview = true;
        MinimumSize = new Size(640, 360);
        Name = "DiagramEditorForm";
        StartPosition = FormStartPosition.Manual;
        Text = "Diagram editor";
        FormClosing += DiagramEditorForm_FormClosing;
        KeyDown += DiagramEditorForm_KeyDown;
        Activated += DiagramEditorForm_Activated;
        Deactivate += DiagramEditorForm_Deactivate;
        KeyUp += DiagramEditorForm_KeyUp;
        ToolsStrip.ResumeLayout(false);
        ToolsStrip.PerformLayout();
        StatusBar.ResumeLayout(false);
        StatusBar.PerformLayout();
        StyleStrip.ResumeLayout(false);
        StyleStrip.PerformLayout();
        QuickBar.ResumeLayout(false);
        QuickBar.PerformLayout();
        Canvas.ResumeLayout(false);
        Canvas.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)XBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)YBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)WidthBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)HeightBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)CornerRadiusBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)BottomCornerRadiusBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)LineWidthBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)FontSizeBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)TextOutlineWidthBox).EndInit();
        PropertiesTable.ResumeLayout(false);
        PropertiesTable.PerformLayout();
        PropertiesPanel.ResumeLayout(false);
        PropertiesPanel.PerformLayout();
        ImagesPanel.ResumeLayout(false);
        ImagesPanel.PerformLayout();
        LayersPanel.ResumeLayout(false);
        ImagesTab.ResumeLayout(false);
        LayersTab.ResumeLayout(false);
        PropertiesTab.ResumeLayout(false);
        SidePanelTabs.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ContextMenuStrip SelectionMenu;
    private ToolStripDropDownButton AlignDropDownButton;
    private ToolStripMenuItem AlignContextMenuItem;
    private ToolStripSeparator AlignContextSeparator;
    private ToolStripMenuItem AlignLeftMenuItem;
    private ToolStripMenuItem AlignLeftContextMenuItem;
    private ToolStripMenuItem AlignCenterMenuItem;
    private ToolStripMenuItem AlignCenterContextMenuItem;
    private ToolStripMenuItem AlignRightMenuItem;
    private ToolStripMenuItem AlignRightContextMenuItem;
    private ToolStripSeparator AlignSeparator1;
    private ToolStripSeparator AlignContextSeparator2;
    private ToolStripMenuItem AlignTopMenuItem;
    private ToolStripMenuItem AlignTopContextMenuItem;
    private ToolStripMenuItem AlignMiddleMenuItem;
    private ToolStripMenuItem AlignMiddleContextMenuItem;
    private ToolStripMenuItem AlignBottomMenuItem;
    private ToolStripMenuItem AlignBottomContextMenuItem;
    private ToolStripSeparator AlignSeparator3;
    private ToolStripSeparator AlignContextSeparator4;
    private ToolStripMenuItem DistributeHorizontallyMenuItem;
    private ToolStripMenuItem DistributeHorizontallyContextMenuItem;
    private ToolStripMenuItem DistributeVerticallyMenuItem;
    private ToolStripMenuItem DistributeVerticallyContextMenuItem;
    private ToolStripMenuItem DuplicateContextMenuItem;
    private ToolStripMenuItem CopyStyleContextMenuItem;
    private ToolStripMenuItem PasteStyleContextMenuItem;
    private ToolStripSeparator GroupContextSeparator;
    private ToolStripMenuItem GroupContextMenuItem;
    private ToolStripMenuItem UngroupContextMenuItem;
    private ToolStrip ToolsStrip;
    private ToolStripButton SelectButton;
    private ToolStripButton ConnectorButton;
    private ToolStripButton LineButton;
    private ToolStripSeparator ToolsSeparator;
    private ToolStripButton RectangleButton;
    private ToolStripButton RoundedRectangleButton;
    private ToolStripButton EllipseButton;
    private ToolStripButton DiamondButton;
    private ToolStripButton ParallelogramButton;
    private ToolStripButton HexagonButton;
    private ToolStripButton CylinderButton;
    private ToolStripButton DocumentButton;
    private ToolStripButton ContainerButton;
    private ToolStripButton TextButton;
    private ToolStripButton MermaidButton;
    private ToolStripButton TableButton;
    private ToolStrip StyleStrip;
    private ToolStripDropDownButton FileDropDownButton;
    private ToolStripMenuItem NewMenuItem;
    private ToolStripMenuItem OpenMenuItem;
    private ToolStripMenuItem RecentMenuItem;
    private ToolStripMenuItem SaveMenuItem;
    private ToolStripMenuItem SaveAsMenuItem;
    private ToolStripMenuItem ExportPdfMenuItem;
    private ToolStripMenuItem ExportPngMenuItem;
    private ToolStripSeparator MermaidFileSeparator;
    private ToolStripMenuItem ImportMermaidMenuItem;
    private ToolStripMenuItem ExportMermaidMenuItem;
    private ToolStripSeparator ExitSeparator;
    private ToolStripMenuItem ExitMenuItem;
    private ToolStripSeparator FileSeparator;
    private ToolStripDropDownButton EditDropDownButton;
    private ToolStripSeparator GroupSeparator;
    private ToolStripMenuItem UndoMenuItem;
    private ToolStripMenuItem RedoMenuItem;
    private ToolStripSeparator HistorySeparator;
    private ToolStripDropDownButton FillDropDownButton;
    private ThemeColorPaletteControl FillPalette;
    private ToolStripControlHost FillPaletteHost;
    private ToolStripMenuItem NoFillMenuItem;
    private ToolStripMenuItem MoreFillColorsMenuItem;
    private ToolStripDropDownButton LineDropDownButton;
    private ThemeColorPaletteControl LinePalette;
    private ToolStripControlHost LinePaletteHost;
    private ToolStripMenuItem MoreLineColorsMenuItem;
    private ToolStripComboBox LineWidthComboBox;
    private ToolStripButton DashedButton;
    private ToolStripDropDownButton TextColorDropDownButton;
    private ThemeColorPaletteControl TextPalette;
    private ToolStripControlHost TextPaletteHost;
    private ToolStripMenuItem MoreTextColorsMenuItem;
    private ToolStripComboBox FontSizeComboBox;
    private ToolStripDropDownButton TextOutlineDropDownButton;
    private ThemeColorPaletteControl TextOutlinePalette;
    private ToolStripControlHost TextOutlinePaletteHost;
    private ToolStripMenuItem NoTextOutlineMenuItem;
    private ToolStripMenuItem MoreTextOutlineColorsMenuItem;
    private ToolStripComboBox TextOutlineWidthComboBox;
    private ToolStripMenuItem DuplicateMenuItem;
    private ToolStripMenuItem CopyStyleMenuItem;
    private ToolStripMenuItem PasteStyleMenuItem;
    private ToolStripSeparator StyleSeparator;
    private ToolStripComboBox RoutingComboBox;
    private ToolStripComboBox ArrowHeadsComboBox;
    private ToolStripButton ResetRouteButton;
    private ToolStripSeparator ConnectorsSeparator;
    private ToolStripMenuItem GroupMenuItem;
    private ToolStripMenuItem UngroupMenuItem;
    private ToolStripSeparator TurnSeparator;
    private ToolStripMenuItem RotateRightMenuItem;
    private ToolStripMenuItem RotateLeftMenuItem;
    private ToolStripMenuItem FlipHorizontalMenuItem;
    private ToolStripMenuItem FlipVerticalMenuItem;
    private ToolStripSeparator TurnContextSeparator;
    private ToolStripMenuItem TurnContextMenuItem;
    private ToolStripMenuItem RotateRightContextMenuItem;
    private ToolStripMenuItem RotateLeftContextMenuItem;
    private ToolStripMenuItem FlipHorizontalContextMenuItem;
    private ToolStripMenuItem FlipVerticalContextMenuItem;
    private ToolStripSeparator ImageSeparator;
    private ToolStripMenuItem InsertImageMenuItem;
    private ToolStripButton FrontButton;
    private ToolStripButton BackButton;
    private ToolStripButton PanelsButton;
    private ToolStripLabel ZoomLabel;
    private ToolStripDropDownButton ViewDropDownButton;
    private ToolStripMenuItem TopLeftMenuItem;
    private ToolStripMenuItem CenterMenuItem;
    private ToolStripMenuItem ZoomResetMenuItem;
    private ToolStripSeparator ResetSettingsSeparator;
    private ToolStripMenuItem ResetSettingsMenuItem;
    private DiagramCanvasControl Canvas;
    private RichTextBox TextInputBox;
    private ToolStrip QuickBar;
    private ToolStripDropDownButton QuickStylesButton;
    private ToolStripButton QuickFillButton;
    private ToolStripButton QuickLineButton;
    private ToolStripButton QuickTextColorButton;
    private ToolStripComboBox QuickFontComboBox;
    private ToolStripComboBox QuickFontSizeComboBox;
    private ToolStripComboBox QuickLineWidthComboBox;
    private ToolStripButton QuickBoldButton;
    private ToolStripButton QuickItalicButton;
    private ToolStripButton QuickAlignLeftButton;
    private ToolStripButton QuickAlignCenterButton;
    private ToolStripButton QuickAlignRightButton;
    private ToolStripComboBox QuickRoutingComboBox;
    private ToolStripComboBox QuickArrowsComboBox;
    private Panel PropertiesPanel;
    private Panel ImagesPanel;
    private BufferedListView ImagesListView;
    private Label ImagesEmptyLabel;
    private TextBox ImageSearchBox;
    private Button ImagesFolderButton;
    private LinkLabel OfficialIconsLinkLabel;
    private TableLayoutPanel PropertiesTable;
    private Label PropertiesTitleLabel;
    private Label NameLabel;
    private TextBox NamePropertyBox;
    private Label TextLabel;
    private TextBox TextPropertyBox;
    private Label XLabel;
    private NumericUpDown XBox;
    private Label YLabel;
    private NumericUpDown YBox;
    private Label WidthLabel;
    private NumericUpDown WidthBox;
    private Label HeightLabel;
    private NumericUpDown HeightBox;
    private CheckBox XLockCheckBox;
    private CheckBox YLockCheckBox;
    private CheckBox WidthLockCheckBox;
    private CheckBox HeightLockCheckBox;
    private ToolTip PropertiesToolTip;
    private Label CornerRadiusLabel;
    private NumericUpDown CornerRadiusBox;
    private Label FillLabel;
    private Button FillColorButton;
    private Label LineLabel;
    private Button LineColorButton;
    private Label LineWidthLabel;
    private NumericUpDown LineWidthBox;
    private CheckBox DashedCheckBox;
    private CheckBox HeaderCheckBox;
    private Label TextColorLabel;
    private Button TextColorButton;
    private Label FontFamilyLabel;
    private ComboBox FontFamilyBox;
    private Label FontSizeLabel;
    private NumericUpDown FontSizeBox;
    private Label TextOutlineLabel;
    private Button TextOutlineColorButton;
    private Label TextOutlineWidthLabel;
    private NumericUpDown TextOutlineWidthBox;
    private Label RoutingLabel;
    private ComboBox RoutingPropertyBox;
    private Label ArrowsLabel;
    private ComboBox ArrowsPropertyBox;
    private Label DirectionLabel;
    private ComboBox DirectionPropertyBox;
    private ToolStripDropDownButton TitleFillDropDownButton;
    private ThemeColorPaletteControl TitleFillPalette;
    private ToolStripControlHost TitleFillPaletteHost;
    private ToolStripMenuItem SameAsFillMenuItem;
    private ToolStripMenuItem NoTitleFillMenuItem;
    private Label BottomCornerRadiusLabel;
    private NumericUpDown BottomCornerRadiusBox;
    private ToolStripMenuItem MoreTitleFillColorsMenuItem;
    private Label TitleFillLabel;
    private Button TitleFillColorButton;
    private Label TextAlignLabel;
    private ComboBox TextAlignPropertyBox;
    private CheckBox ProportionsCheckBox;
    private Button ResetSizeButton;
    private ToolStripMenuItem ResetSizeMenuItem;
    private ToolStripSeparator MermaidEditSeparator;
    private ToolStripMenuItem EditMermaidMenuItem;
    private ToolStripMenuItem ConvertMermaidMenuItem;
    private ToolStripSeparator MermaidContextSeparator;
    private ToolStripMenuItem EditMermaidContextMenuItem;
    private ToolStripMenuItem ConvertMermaidContextMenuItem;
    private Panel LayersPanel;
    private TabControl SidePanelTabs;
    private TabPage ImagesTab;
    private TabPage LayersTab;
    private TabPage PropertiesTab;
    private BufferedListView LayersListView;
    private Label LayersHintLabel;
    private ToolStripMenuItem CopyPictureMenuItem;
    private System.Windows.Forms.Timer AutosaveTimer;
    private ToolStripMenuItem BoldMenuItem;
    private ToolStripMenuItem ItalicMenuItem;
    private ToolStripSeparator TextFormatSeparator;
    private ToolStripMenuItem CenterContextMenuItem;
    private ToolStripSeparator CenterContextSeparator;
    private ToolStripMenuItem CopyPictureContextMenuItem;
    private ToolStripSeparator CopyPictureContextSeparator;
    private StatusStrip StatusBar;
    private ToolStripStatusLabel PointerStatusLabel;
    private ToolStripStatusLabel SelectionStatusLabel;
    private ToolStripStatusLabel FindResultLabel;
    private ToolStripTextBox FindBox;
}
