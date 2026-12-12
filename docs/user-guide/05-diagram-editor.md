# Diagram Editor

Press **Ctrl+Alt+D** or choose **Diagram editor** from the tray menu. Each time, a **new** window opens with an empty diagram. Windows are independent.

![A four-step plan in the diagram editor](images/diagram-editor.png)

A `hotkeys.cfg` made by a version without the diagram editor has no line for it, since the file is created only once. Add `DiagramEditor = Ctrl+Alt+D` to it to get the hotkey (see [How to change a hotkey](02-hotkeys.md#how-to-change-a-hotkey)).

The window title is `<name> - Diagram editor`, with `*` after the name when there are unsaved changes. A new diagram is called "Untitled". The default size is 1280 by 760 pixels, and the editor remembers its last size.

New text uses [Roboto](https://fonts.google.com/specimen/Roboto), which comes with the app under the [SIL Open Font License](https://openfontlicense.org). The first time you open it, the editor installs Roboto for your Windows user if it is missing, so that other programs such as a browser show saved diagrams in the same font. This needs no administrator rights. On a computer without a diagram's font, its SVG shows in another sans serif font.

## Tools

| Tool | Key | Tooltip |
|---|---|---|
| Select | V | "Select, move and scale (V). Space or the middle button drags the view" |
| Connector | C | "Connector (C): drag from one shape to another. Double-click it for a label" |
| Line | L | "Line (L): drag from one point to another. Shift keeps it level, upright or diagonal" |
| Rectangle | R | "Rectangle, or process (R)" |
| Rounded rectangle | U | "Rounded rectangle, or start and end (U)" |
| Ellipse | O | "Ellipse (O)" |
| Diamond | D | "Diamond, or decision (D)" |
| Parallelogram | P | "Parallelogram, or input and output (P)" |
| Hexagon | H | "Hexagon, or preparation (H)" |
| Cylinder | Y | "Cylinder, or database (Y)" |
| Document | M | "Document (M)" |
| Container | B | "Container (B): a box with a title; what's inside goes along when it's moved" |
| Text | T | "Text (T): click where it goes, Enter to end, Shift+Enter for a new line" |
| Mermaid | G | "Mermaid (G): a flowchart written as text, laid out by itself; double-click it" (see [Mermaid flowcharts](#mermaid-flowcharts)) |
| Table | A | "Table (A): rows and columns of text; double-click it to edit its cells" (see [Tables](#tables)) |

## Working with shapes

- **Add** a shape: pick it on the left, or press its key, then drag on the canvas. A click instead adds it at the usual size, 120 by 60 pixels.
- **Select:** click a shape, Shift+click (or Ctrl+click) to add or remove one, or drag on empty canvas to draw a box around several. Ctrl+A selects everything.
- **Move** the selection by dragging it, or with the arrow keys.
- **Resize** a shape with its 8 handles; with several selected, the handles go around all of them. The minimum size is 10 pixels.
- **Connectors** join two shapes and follow them when the shapes move. Deleting a shape also deletes its connectors.
  - *Connect:* hover a shape, and circles appear around it; drag from one to another shape. Drop on one of that shape's circles to choose its side too.
  - *Connect to a new shape:* drag from a circle to empty space, and the new shape shows where it will go: a copy of the one you dragged from, with its kind, size and style but no text, already connected, entered on the side that faces it. It lines up with the shape you dragged from when you drop it near its middle line, and goes on the grid otherwise. It's the quickest way to build a flowchart: drag out the next step, type its text, and go on. A container gives a plain box of the usual size. Dropped within 40 pixels of its own shape, nothing is added. Adding the shape and its connector is one step to undo. Or pick the Connector tool (C) and drag from one shape to the other, and the sides are chosen for you. **V** or **Esc** goes back to selecting.
  - *Add the next step in one click:* select one shape and move the pointer near it: an arrow shows past each side's circle. Click one, or press **Ctrl+Alt+Arrow**, and a copy of the shape (kind, size and style, no text) appears on that side, connected to it, selected, with its text box open: type, then press **Ctrl+Alt+Arrow** again for the step after it, so a whole flow is typed without the mouse. **Enter** ends the text and leaves the shape selected. The new shape is lined up with the one it comes from, as far from it as the nearest shape it's already connected to on that side, or 60 pixels; when another shape is in the way, it goes on past it. A container, a Mermaid object or a table gives a plain box of the usual size. Adding it is one step to undo, and its text another. On some computers the graphics card's own software uses Ctrl+Alt+Arrow to turn the screen; turn that off there to use these keys, or click the arrows.
  - *Attach an end somewhere else:* click the connector, then drag one of the dots at its ends to another shape, or to a circle on it to choose the side. Dropped on nothing, the end stays where it was. Dropped on the middle of its own shape, the side is chosen for you again.
  - *Change the path:* click an elbow connector, then drag any piece of its line sideways. The line stays level and upright, with rounded corners. **Reset line** on the toolbar lets it work out its own path again, and so does choosing **Elbow** or **Straight**.
  - *Move the label:* drag a connector's or a line's label, and it slides along its line, to the place on it nearest the mouse; past an end, it stays at that end. It keeps its place along the line as the shapes move and the line changes. A click on a label selects its connector without moving it, and a double-click edits it. Each slide is one step to undo; a label never moved stays in the middle.
- **Lines** go from one point to another, attached to nothing, so they stay where they are when shapes move. Use them for arrows that point at something, dividers, or underlines.
  - *Draw:* pick the Line tool (L), then drag from where the line starts to where it ends. Hold **Shift** to keep it level, upright or at 45°. Hold **Alt** to stop it snapping to shapes and the grid. A click without dragging draws nothing. The new line is selected and the Select tool comes back, as after drawing a shape.
  - *Arrows:* a new line gets the arrows chosen on the toolbar. To change them, select the line and choose **Arrow at end**, **Arrow at start**, **Arrows at both** or **No arrows**, on the toolbar or in the Properties panel.
  - *Move:* drag the line, or use the arrow keys. A line drawn over a shape is picked before the shape, since it's on top. To change where one end is, click the line, then drag the dot at that end. An end dropped on the other end stays where it was.
  - *Style and label:* a line takes the line color, width, dashes and text settings, like a connector. Double-click it for a label in its middle.
  - *Direction:* in the Properties panel, **Direction** is **Free**, **Horizontal** or **Vertical**. A horizontal line stays level and a vertical one upright: dragging an end moves it only along the line, and an end that would land on the other one stays where it was. Choosing Horizontal or Vertical turns a line that points another way around its start, keeping its length; Free lets its ends go anywhere again. New lines are free.
  - Lines are always straight, so **Elbow** and **Straight** don't change them. They can be selected with other things, by Shift+click or a selection box around all of a line. They are moved, scaled, copied, pasted, duplicated and deleted with the rest, but not grouped.
- **Images** are SVG files, such as the Azure architecture icons, placed on the diagram.
  - *Insert:* choose **Edit > Insert image...** (Ctrl+I) and pick one or more SVG files, or drop them from File Explorer onto the canvas. You can also copy SVG markup, for example from a web page or a text editor, and paste it with Ctrl+V. Several images go in a row, from where the mouse was last, or where you dropped them. They are selected, so you can move them right away. A file that can't be read, or isn't an SVG image, is named in a message, and the others are still inserted.
  - *Size:* an image goes in at its own size, with its longer side made at least 64 and at most 320 pixels. It goes in with **Keep proportions** on (see [Lock a shape's place or size](#style-and-properties)), so its handles, even those on its sides, and the Width and Height fields keep its width and height in proportion. The image always fills its box: turn Keep proportions off in the Properties panel to stretch or squash it, and **Reset size** to give it its own proportions back.
  - *Reset size:* **Reset size** in the Properties panel, or **Edit > Reset image size**, gives the selected images the size and proportions they were inserted at, keeping their top left corner. It's a step you can undo.
  - *Text:* double-click an image to type its name. The text goes under the image, and can be wider than it.
  - An image works like any other shape: connectors attach to it, and it can be locked, grouped, copied, duplicated and deleted. It has no fill, border or corners. An image Windows can't draw shows as a gray box with a cross.
  - *The images panel*, the **Images** tab of the side panel (see [The side panel](#the-side-panel)), keeps every image you insert, to insert again:
    - Each image inserted, from a file, a drop or pasted text, is copied into the `config\images` folder next to the exe. The same image inserted again isn't copied twice; a different image with the same file name gets a number, as in `vm (2).svg`.
    - The panel shows **Recent**, the 12 images used last, then **Inserted**, then a group for each folder of your own in `config\images`, then the shape libraries that come with My Tools. Copy SVG files there, such as a whole icon pack in its folders: **Open the images folder**, at the bottom, opens it, and the panel shows what's new when you come back to the editor.
    - *Shape libraries:* **Library: Flowchart** (the flowchart symbols the tools don't have, such as predefined process, manual input, delay, off-page connector and merge), **Library: Network** (server, database, router, switch, firewall, load balancer, cloud, user and more), **Library: Cloud** (generic icons for virtual machines, containers, functions, storage, queues, API gateways, monitoring and more) and **Library: UML** (actor, use case, class, component, package, node, note, lifeline, states and the robustness symbols). Search finds them by name, such as `router`, or by library, such as `uml`.
    - *Official Azure and AWS icons:* they belong to Microsoft and Amazon, so they don't come with My Tools. The **Azure** and **AWS** links at the bottom of the panel open the pages where they offer them: download the icon pack, unzip it and copy its folder into `config\images` (**Open the images folder**), and its icons show in the panel, in its folders, searchable like the rest.
    - Names are easier to read than the files': dashes and underscores show as spaces, and Azure's `10021-icon-service-` goes away, so `10021-icon-service-Virtual-Machine.svg` is "Virtual Machine". Hover over one for its whole name and file.
    - **Search images**, at the top, shows only the images whose name or folder has the text.
    - Double-click an image, or press Enter on it, to insert it where the mouse was last on the canvas; or drag it onto the canvas, where you drop it. It goes first in Recent.
    - The panel is only a help to insert again: a diagram keeps its own copy of each image, so the folder can be emptied at any time.
  - Images are drawn by Windows. Style sheets in the file (`<style>`) are applied when it's inserted, but only simple rules, by element name, class or id; scripts are left out. Text inside an SVG image isn't shown.
- **Text:** double-click a shape to edit its text, double-click a connector to edit its label, or double-click empty canvas for free text. The Text tool also adds free text where you click, and the Properties panel has a Text box. You type right on the canvas: click to place the caret, drag or Shift+arrows to select, Ctrl+A for all. Enter ends editing; Shift+Enter inserts a new line; Esc drops what you typed.
  - *Bold and italic:* while typing, select a part of the text and press **Ctrl+B** for bold or **Ctrl+I** for italic; press it again to take it off. With nothing selected, it's for what you type next. A part can be both. Shapes and connector labels both have them, and the SVG, PDF and PNG files show them.
  - *A whole text:* select shapes or connectors, not typing, and press **Ctrl+B**, or choose **Edit > Bold** or **Edit > Italic**: their whole text becomes bold or italic, or, when all of it already is, no longer. (On the canvas, Ctrl+I inserts images, so italic is in the menu.)
  - Pasting while typing pastes only the text, in the diagram's font. Changing a text in the Properties panel keeps its bold and italic parts where they were; what you type there takes the format of the character before it.
- **Containers** are boxes with a title band at the top, for what holds other things: a resource group, a virtual network, a subnet, a lane of a process.
  - *Draw:* pick the Container tool (B) and drag around what it should hold. It goes under the shapes it's drawn around, so it never hides them. Double-click its title band to type its title. The band grows with its title: a larger **Text size**, or a title on two lines, makes it taller. **Text align** in the Properties panel puts the title at the left, in the middle or at the right.
  - *Pick:* a container is picked by its title band or its border. A click inside it picks what's there, and a drag from an empty place inside it draws a selection box, as on the canvas.
  - *Move:* moving a container, by dragging its title, with the arrow keys or with **Align**, takes along everything wholly inside it: shapes, images, text, lines, and containers inside it with what they hold. Copy, paste and **Duplicate** take what's inside too. Resizing it or deleting it leaves what's inside where it is.
  - A connector can start or end anywhere on a container, to show something reaching a whole group. Style it as any shape: a light fill and a dashed border look like Azure's diagrams. Its **Fill** colors its inside, and **Title fill**, in the Properties panel, its title band, a dark title fill and white text make a header bar. Its menu also has **Same as fill**, as at first, for the inside's fill in the band too (the button then shows that color, saying "Same as fill"), and **No title fill**, which leaves the band see-through, showing what's behind the container, while its inside keeps its fill.
  - *Corners:* **Top corners** and **Bottom corners**, in the Properties panel, round the top corners, the title band's with them, and the bottom ones, each as much as you choose, apart; 0 is square.
- **Align and distribute:** select two or more shapes, then choose from **Align** on the toolbar, or right-click one of them and choose **Align**.
  - **Align left**, **Align centers** and **Align right** line up the left edges, the middles or the right edges with those of the box around all of them; **Align tops**, **Align middles** and **Align bottoms** do the same up and down.
  - **Distribute horizontally** and **Distribute vertically** need three or more: the two at the ends stay, and the ones between move so the space between each two is the same.
  - A group moves as one, and so does a container with what's inside it. A locked X or Y is kept. Each is one step to undo.
- **Group:** select two or more shapes and press Ctrl+G, or choose **Edit > Group**, or right-click one of them and choose **Group**. Selecting one shape of a group selects the whole group. Ctrl+Shift+G, **Edit > Ungroup** or **Ungroup** in the right-click menu ungroups. In the right-click menu, Group is grayed out unless two or more shapes are selected that are not already one group, and Ungroup unless a selected shape is in a group.
- **Rotate and flip:** select shapes or images and press Ctrl+R to turn them a quarter clockwise, Ctrl+Shift+R a quarter back, or choose **Rotate right 90°**, **Rotate left 90°**, **Flip horizontally** or **Flip vertically** in the **Edit** menu, or under **Rotate or flip** in the right-click menu. Each turns around its own middle: a rotation stands its box up (a wide shape becomes a tall one), a flip mirrors what's in its box. Text stays level, in the part of the shape it fits in, so a turned cylinder's text sits beside its rim. Connectors stay attached; images turn and mirror too, in the canvas and in SVG, PDF and PNG files. Texts, containers, Mermaid objects and tables read one way up, so they're left as they are (the right-click item is grayed out for them), and a rotation leaves out a shape whose place or size is locked; a flip doesn't change its box, so it still applies.
  - *Groups inside groups:* select two groups, or a group and other shapes, and group them: the groups go inside the new one whole. Ungroup takes away only the outermost group, so the groups inside are back as they were; ungroup again to take them apart too. Copies and pastes keep the groups inside, and so does saving.
- **Copy and paste** use the Windows clipboard as text: the selected shapes and lines, and the connectors between the shapes. Pasting adds them 20 pixels further each time. Pasting other text does nothing. If you paste into another program, you get that text, not a picture. Because it is the clipboard, you can copy from one editor window and paste into another. **Duplicate** (Ctrl+D, **Edit > Duplicate**, or in the right-click menu of a selection) does the same without using the clipboard: a copy of what's selected, 20 pixels further, selected so you can move it at once. Press it again for another.
- **Copy by dragging:** hold **Ctrl** while you drag what's selected, and copies move instead: the originals stay where they are, and the copies (with the connectors between copied shapes) are dropped where you let go, selected, as one step to undo. Let go of Ctrl before the button and it's a plain move. A copy snaps to its original too, so a row of copies lines up. **Ctrl+click** still adds a shape to the selection or takes it out.
- **Copy as picture** (Ctrl+Shift+P, **Edit > Copy as picture**, or in the right-click menu) puts a picture of the selection on the clipboard, or of the whole diagram when nothing is selected, to paste in a chat, an email or a document. It is drawn as **Export as PNG** draws it, on white, sharp at your screen's scaling. The editor itself pastes only shapes copied with Ctrl+C, not pictures.
- **Snapping.** While you drag with the mouse, shapes snap in two ways.
  - *To other shapes:* the left edge, middle or right edge of what you move lines up with the left edge, middle or right edge of any other shape (top, middle and bottom likewise) when it is close. A thin guide line is drawn along each alignment.
  - *Evenly spaced:* moving a shape along a row (or a column) of others, it snaps to the same gap as between two shapes of that row, or to halfway between two neighbours, and the equal gaps are marked with short lines with ticks at their ends, under the row (or to the right of the column). So a row of boxes comes out evenly spaced without **Align > Distribute**. When lining up and spacing evenly are both close, the closer wins.
  - *To a grid:* when no other shape is close in a direction, the position rounds to the nearest 10 pixels: a moved shape's left and top edges land on a multiple of 10 (when resizing, the edge you drag does). The faint grid lines on the canvas are every 50 pixels, not every 10.
  - It applies when moving selected shapes, resizing with a handle, drawing a new shape or line, dragging a line's end, and dragging a connector's bend segment. Dragging a connector from one shape to another does not snap to lines or the grid; the connector attaches to a shape's side instead.
  - Arrow-key nudging and the Properties panel never snap.
  - To drag without snapping, hold **Alt**. When resizing, hold **Alt** or **Shift** (Shift also keeps the proportions). There is no other setting to switch snapping off.
- **Layers:** the **Layers** tab of the side panel (see [The side panel](#the-side-panel)) lists everything in the diagram, what's in front first: the connectors and lines, which are always in front of the shapes, then the shapes, the one drawn last at the top.
  - Each row shows its name, or else its kind and the start of its text, such as `Rectangle: Start`, `Connector: Start → End` or `Line`.
  - *Select:* click a row, or Ctrl+click or Shift+click for several. The canvas selects them too, and selecting on the canvas marks their rows. A row selects only that one, even a shape in a group, which a click on the canvas can't: so you can change one shape of a group without ungrouping it.
  - *Name:* double-click a row, or select it and press **F2**, and type a name; Enter keeps it, Esc doesn't. Or type it in the **Name** field of the Properties tab, which shows the name of the one thing selected; Enter, or leaving the field, keeps it. Clearing the name gives the row its kind and text back. Names are saved with the diagram, and **Find** finds them too.
  - *Hide and lock:* each row ends with a lock and an eye. Click the **eye** to hide it: it isn't drawn, on the canvas or in the SVG, PDF and PNG files, and neither are the connectors to a hidden shape; its row is grayed and its eye crossed out. Click it again to show it. Click the **lock** to lock it: it's drawn, but clicks on the canvas go through it, to what's behind, and selection boxes and Ctrl+A leave it out, so a background, a container or a large picture doesn't get picked by mistake. A locked one can still be selected by its row, to change it in the Properties tab. Each is one step to undo, and both are saved with the diagram. (The lock here isn't the Properties tab's locks, which keep a shape's place or size.)
  - *Put in front or behind:* drag rows up or down; a line shows where they'll go. Dropped above a row, they're in front of it. Shapes stay behind the connectors and lines: a shape dropped among those goes in front of all the shapes. Each drag is one step to undo. **Front** and **Back** on the toolbar still bring the selection to the very front or back.
  - **Delete** in the panel deletes what's selected. The editor remembers whether the panel is shown.
- **Bring the diagram into view:** press **Home**, or choose **View > Go to the top left** at the top right, to put the top left corner of what's selected, or of the whole diagram, at the window's top left, with a margin. **Shift+Home**, **View > Center**, or **Center in view** in the right-click menu of a selected object, puts it in the middle of the window instead. The zoom stays as it is; **View > Zoom to 100%** (Ctrl+0) resets it. Only the view moves: there's nothing to undo, and the diagram has no changes to save.
- **Reset settings:** **View > Reset settings to default...** asks first, then puts the style of new shapes and connectors, the theme of new diagrams, routing, arrow heads and the side panel back to how they were when you first opened the editor. Your diagrams, the recent files and colors, and the window's size stay as they are.
- **Find:** press **Ctrl+F**, or click the **Find** box at the bottom right, and type. The first shape whose text has what you type, or connector whose label has it, in any case, is selected; they go top to bottom, then left to right. **Enter** or **F3** goes to the next one, and **Shift+Enter** or **Shift+F3** to the one before; after the last, it starts again from the first. Beside the box, "2 of 5" says which one it is, or "Not found". One out of view is brought to the middle of the canvas. **Esc** goes back to the canvas.
- **The status bar**, under the canvas, shows where the mouse is on the diagram, as `x, y` in diagram pixels, and what's selected, such as `2 shapes, 1 line: 240 × 120 at 40, 80`: its width and height, then its left and top. It follows a drag as it goes, so you can move or resize something to an exact size.

## Mermaid flowcharts

A Mermaid object is a flowchart written as text in [Mermaid](https://mermaid.js.org/syntax/flowchart.html)'s language, which the editor lays out by itself: you write which boxes there are and what links them, not where they go.

![A Mermaid flowchart of weekend choices in the diagram editor: a rounded start, a rain-forecast decision with Yes and No branches, and a cylinder they both lead to, inside the dashed box of the Mermaid object](images/diagram-mermaid.png)

```
flowchart TD
    A[Start] --> B{Is it working?}
    B -->|Yes| C[Great]
    B -->|No| D[Fix it]
    D --> B
```

- **Placing one:** choose the **Mermaid** tool (G) and click, or drag out a box. It starts with the flowchart above, and the window for its text opens at once.
- **Editing it:** double-click it, or choose **Edit > Edit Mermaid...**, or **Edit Mermaid...** in its right-click menu. The line under the text says, as you type, whether it can be drawn, or why not: "Line 2: a link needs a node after it." **OK** (or **Ctrl+Enter**) keeps the text; **Tab** writes four spaces. The box then grows or shrinks to hold the flowchart, from its top left corner. **Apply** (**Alt+A**) draws the text on the canvas with the window still open, to see it before you choose: **OK** keeps it, as one step to undo, and **Cancel** puts back what was there. Move the window aside if it covers the object.
- **Templates:** **Templates ▾**, at the bottom left of the window, offers flowcharts to start from: steps in order, a yes or no question, a step repeated until done, an approval, troubleshooting, signing in, a build and release pipeline, a web app in groups (subgraphs), several sources into one, and a hierarchy. Point at one for what it shows. It replaces the text at once when that's empty, the sample a new object starts with, or another template you haven't changed; over a flowchart you wrote, it asks first.

![The Mermaid window with the weekend flowchart's text, and its Templates menu open: Steps in order, Yes or no, Repeat until done, Approval, Troubleshooting, Sign in, Build and release, Web app, Several into one and Hierarchy; under the text, "The flowchart can be drawn", with OK, Cancel and Apply](images/diagram-mermaid-templates.png)

- **The layout:** each box goes a rank after the boxes linking to it: under them for `flowchart TD` (or `TB`), above for `BT`, to their right for `LR`, to their left for `RL`. Each rank is ordered so links cross as little as they can. A link over several ranks bends around the boxes between, and one that goes back up, closing a loop, goes around the side.
- **Its look** is its own style: select it and change the fill, line, width, text color, font size or font, and every box and link in it follows. Dotted links (`-.->`) are dashed, thick ones (`==>`) twice as wide, and subgraphs are containers with a slightly darker fill.
- **Its size:** in a box smaller than its flowchart, everything is drawn smaller to fit, text included. In a larger one, the boxes keep their size and move apart to fill it, so the links between them grow: taller spreads the ranks, wider spreads the boxes of each rank. On the canvas the box is a dashed gray line, which files leave out.
- **Labels** sit on the last part of their link, just before the box it goes to, so the labels of links leaving one box together don't land on each other.
- **It's one object:** select it, move it, scale it, connect other shapes to it, copy it and undo as with any shape. The diagram file keeps its text.
- **Make it shapes:** **Mermaid to shapes**, in the **Edit** menu or its right-click menu, puts the boxes and links it shows in its place, as shapes and connectors of their own, where they were, in a group (**Ctrl+Shift+G** ungroups). Connectors you had attached to the object go, having nothing to attach to. Undo brings the object back.
- **Import:** **File > Import Mermaid...** adds the flowchart of a `.mmd` or `.mermaid` file, or the first `` ```mermaid `` block of a Markdown file, where the mouse was. Pasting a flowchart's text (Ctrl+V), as copied from a README or a chat, does the same. A flowchart that can't be drawn goes in all the same, saying why in its box, to fix with a double-click.
- **Export:** **File > Export as Mermaid...** writes what's selected, or the whole diagram when nothing is, as a `.mmd` file: each shape a box with its text and the brackets of its kind (`[ ]` rectangle, `( )` rounded, `{ }` diamond, `(( ))` ellipse, `[( )]` cylinder, `{{ }}` hexagon, `[/ /]` parallelogram), each connector between two of them a link with its label (dashed `-.->`, no heads `---`, both `<-->`), and each container a subgraph around the shapes inside it. Mermaid objects are written as the boxes they show; a Mermaid object selected alone is written as its own text. Texts, images and lines on their own have no Mermaid box, so they're left out. It goes left to right (`LR`) when the links mostly do, else top down (`TD`).
- **What can be written:** flowcharts only (`flowchart` or `graph`), not Mermaid's sequence, class or other diagrams. Boxes `A[text]` with the brackets above, and `A>text]`; quotes for text with brackets, `<br>` for a new line; links `-->`, `---`, `-.->`, `-.-`, `==>`, `===`, `<-->`, with labels `-->|text|` or `-- text -->`; chains `A --> B --> C`; several at once `A & B --> C`; subgraphs `subgraph id [Title]` ... `end`; comments `%%`. Styling lines (`classDef`, `style`, `linkStyle`, `click`) are read and skipped, and so are Font Awesome icons in a text (`fa:fa-car Car` shows "Car"), as the editor has no icon font. A box linked to itself has no room in a rank, so that link isn't drawn.

## Tables

A table is rows and columns of text in one shape: a data model's fields and types, a comparison, a list of servers and their addresses. It moves, scales, connects and is styled as any shape, and goes into the SVG, PDF and PNG files as you see it.

![A packing list in the diagram editor: a table with the header row Item, Who, Packed and four rows (Train tickets, Rain jackets, Snacks for the hike, Picnic blanket), with an arrow to it from the step Book the tickets](images/diagram-table.png)

- **Placing one:** choose the **Table** tool (A) and click, or drag out a box. It starts with a header row ("Column 1", "Column 2", "Column 3") and two empty rows, and the window for its cells opens at once.
- **From a spreadsheet:** copy cells in Excel or Google Sheets, or a Markdown table (`| a | b |` lines with a `| --- | --- |` line under the first), and press **Ctrl+V** on the canvas: it goes in as a table where the mouse was, its first row the header. A cell with a line break comes along with it.
- **Editing the cells:** double-click the table (the window starts at the cell you double-clicked). It shows the cells in a grid, columns named A, B, C as in a spreadsheet. Type in a cell, or press **F2** to change what's in it; **Tab** goes to the next cell, and from the last one adds a row; **Shift+Enter** writes a new line in the cell. The buttons above the grid insert a row above or below, or a column left or right, of the cell chosen, and delete its row or column (the last row and column stay). **Apply** (**Alt+A**) draws the table on the canvas with the window still open; **OK** (or **Ctrl+Enter**) keeps it, as one step to undo, and **Cancel** puts back what was there. The box grows or shrinks to hold the table, keeping the size you gave it in proportion.

![The Table window: buttons Row above, Row below, Column left, Column right, Delete row, Delete column and Header row over a grid with columns A, B and C, the packing list's cells in it with the header row in bold, and OK, Cancel and Apply under it](images/diagram-table-grid.png)

- **The header:** the first row is a header at first: bold, on the **Header fill**. Turn it off or on with **Header row** above the grid, or in the Properties panel, where **Header fill** (the Title fill of a container) changes its color.
- **Column widths and row heights:** columns are as wide as their widest line, and rows as high as their text. To change them, select the table alone and drag a border inside it (the pointer shows a double arrow): a border between columns takes from the column on its other side, so the table keeps its width, and the text wraps to fit; a border between rows makes the row above it higher or lower, but never lower than its text. Its outer edges scale it as any shape. A table whose height is locked keeps its rows.
- **Its look:** fill, border, border width, dashes, text color, font, size and alignment are the table's, for every cell; new tables have their text at the left. In a box smaller than the table, the text is drawn smaller to fit; in a larger one, the cells grow and the text keeps its size.
- **Finding it:** **Ctrl+F** finds a table by the text in its cells, and the Layers panel shows the start of it. Export as Mermaid leaves tables out, as Mermaid's flowcharts have none.

## The side panel

At the right of the canvas, one panel holds three tabs: **Images** (the images to insert again), **Layers** (what's in front of what, and names) and **Properties** (the fields of what's selected). Click a tab to switch. The **Panels** button at the top right, or **F4**, hides the panel, for more room, and shows it again at the tab it had; it stays pressed while the panel shows. The editor remembers which tab was shown, or that the panel was hidden.

## Style and properties

The toolbar offers the **File** menu (see [Saving and opening](#saving-and-opening)), the **Edit** menu, Fill (with "No fill"), Line, line width, Dashed, Text color, text size, Edge color (with "No edge") and width, routing ("Elbow" or "Straight", tooltip "How connectors go between shapes"), arrows ("Arrow at end", "Arrow at start", "Arrows at both", "No arrows"), "Reset line" (tooltip "Let the selected connectors work out their own path again"), Front, Back, Align, and at the right View and Panels.

The **Edit** menu has **Undo** (Ctrl+Z), **Redo** (Ctrl+Y), **Copy as picture** (Ctrl+Shift+P), **Duplicate** (Ctrl+D), **Copy style** (Ctrl+Shift+C), **Bold** (Ctrl+B), **Italic**, **Paste style** (Ctrl+Shift+V), **Group** (Ctrl+G), **Ungroup** (Ctrl+Shift+G), **Rotate right 90°** (Ctrl+R), **Rotate left 90°** (Ctrl+Shift+R), **Flip horizontally** and **Flip vertically**. Undo and Redo are grayed out when there is nothing to undo or redo.

A toolbar change goes to everything selected, and to what you draw next.

**Quick style bar.** When you select shapes or connectors, a small bar floats just above them (or under them, near the top of the window) with **Styles** (ready-made looks from the diagram's theme: Light, as new shapes are, Accent 1 to 4 filled with white text, Outline, Subtle and Dark; each sets the fill, border and text colors at once, as one step to undo, and what you draw next gets it too; the look the selection has is ticked, and a new theme gives them its own colors), their **Fill** and **Line** colors, the line width, the **Text** color, font and size, **B** (bold) and **I** (italic), and the text's alignment (left, center, right), so you needn't go up to the toolbar. For connectors it also has how they go (Elbow or Straight) and their arrows. Its color buttons open the same menus as the toolbar's; B and I are pressed when all of the selected text has them, and act as **Edit > Bold** and **Italic**. It shows only what applies (a connector has no fill, a shape no arrows), hides while you drag or type text, and comes back where the selection ends up.

![The weekend plan with the "Plan the journey" step selected: the quick style bar floats just above it with Styles, Fill, Line, the line width, Text color, the font Roboto, 20 px, B, I and the three alignment buttons, and its Styles menu is open on Light, Accent 1 to 4, Outline, Subtle and Dark, each with a small preview](images/diagram-quick-bar.png)

**Colors.** Every color menu (Fill, Line, Text, Edge, and the Fill, Title fill, Border, Text color and Text edge buttons of the Properties tab) offers, as Office does:

- *Theme colors:* the diagram theme's ten colors across the top (two backgrounds, two text colors and six accents), each with five lighter and darker versions under it. Hover over a square to see what it is and its code, such as `Accent 1 · #4472C4` or `Accent 1, lighter 40%`.
- *Standard colors:* ten colors that are the same in every theme: dark red, red, orange, yellow, light green, green, light blue, blue, dark blue and purple.
- *Used lately:* the last ten colors you used that the menu doesn't offer otherwise, from **More colors...**, typed or picked from the screen, newest first. They're remembered for the next time.
- **More colors...** opens Windows' color dialog; **Pick from the screen...** freezes the screen as the color picker (Ctrl+Alt+P) does, and the pixel you click is the color; the box under it takes a color's code, such as `#1E90FF` or `#19F`: type it and press Enter.
- The color in use has a black frame.

**Themes.** **Theme** at the bottom of every color menu lists the themes: Office (the one a diagram has at first), Azure, Pastel, Grayscale, Vivid, Earth and Ocean. Choosing one:

- gives the diagram the theme, which is saved with it, so the menus offer its colors whenever it's opened;
- makes what you draw next take the theme's colors: accent 1, lighter 80%, inside; accent 1, darker 25%, for the border and lines; text 1 for the text;
- when the diagram has colors from its old theme, asks "Give the colors already in the diagram the ... theme's colors?". **Yes** gives each color picked from the old theme's grid the new theme's color at the same place (accent 2, lighter 40%, stays accent 2, lighter 40%); standard colors and colors picked otherwise stay. **No** leaves the diagram's colors as they are.

Either way it's one step to undo. New diagrams get the theme chosen last.

**Text edge.** An edge is a line drawn around the letters of a text, to make it stand out on any background. It is off at first. Turn it off with **No edge** in the Edge color menu, or with the width "No edge"; its color then shows as none, and is kept for when you turn it on again. Picking an edge color while it is off turns it on at 2 px.

**Copy a style.** Select a shape or connector and choose **Edit > Copy style** (or press **Ctrl+Shift+C**). Then select one or more others and choose **Edit > Paste style** (**Ctrl+Shift+V**). Both are also on the menu you get by right-clicking a shape or connector: a right-click on something not selected selects just it first, and one on the selection keeps it all. Paste style is grayed out there until you copy a style. Pasted objects get the copied fill, border, border width, dashes, text color, font, text size and text edge, as one step to undo. What you draw next gets that style too. A style copied from a connector leaves a shape's fill as it is, since a connector has none. Routing and arrows are not copied. The copied style stays until you copy another, in that window only.

The **Properties** tab of the side panel has these fields: Name (when one shape, connector or line is selected; see [Layers](#working-with-shapes)), Text, X, Y, Width, Height, Keep proportions, Reset size (images only), Top corners, Bottom corners (rectangles and containers), Fill, Title fill (containers only), Border, Border width, Dashed, Text color, Font, Text size, Text align, Text edge, Edge width, Route, Arrows and Direction (lines only, see [Lines](#working-with-shapes)).

**Text align** puts the lines of a shape's text at the left, in the middle (as at first) or at the right of the part of the shape the text fits in; for a container, of its title band, and for an image, under it, from its left or right edge. A connector's label lines up its lines the same way. Like the other text settings, it goes to what's selected and to what you draw next, and **Copy style** takes it.

**Corners.** A rectangle, a rounded rectangle or a container has **Top corners** and **Bottom corners**: how round its two top corners and its two bottom ones are, in pixels. Each changes apart from the other: a rectangle with only its top corners round looks like a tab.

**Lock a shape's place or size.** Beside X, Y, Width and Height is a lock button, shown as an open padlock. Click it to lock that value for the selected shapes: the button stays pressed, shows a closed padlock, and the field is grayed out. Click it again to unlock it. Each one is separate, so you can, say, lock only the width.

- A locked value stays as it is when you drag the shape, move it with the arrow keys, scale it by its handles or type in the fields. The rest still changes. For example, with X locked a drag only moves the shape up and down, and with the width locked the side handles do nothing.
- With several shapes selected, a lock button is pressed only when all of them have that lock, and clicking it locks or unlocks it for all of them. Shapes that are moved or scaled together keep what each one has locked.
- **Keep proportions**, under Height, locks the shape's proportions: scaling it by any handle, or typing its width or height, changes both, in proportion. Dragging the left or top edge leaves the right or bottom edge where it was. With the width or height also locked, its size can't change at all. Images have it when inserted; other shapes can have it too.
- Locks are saved with the diagram, and locking or unlocking is a step you can undo. Copies and pastes keep them, but a pasted copy still goes where it's pasted.

## Keys

| Key | Effect |
|---|---|
| Ctrl+N / Ctrl+O | New / open |
| Ctrl+S / Ctrl+Shift+S | Save / save as |
| Ctrl+E | Export as PDF |
| Ctrl+Shift+E | Export as PNG |
| Ctrl+Z | Undo |
| Ctrl+Y or Ctrl+Shift+Z | Redo |
| Ctrl+X, Ctrl+C, Ctrl+V | Cut, copy, paste |
| Ctrl+Shift+P | Copy as picture |
| Ctrl+B | Bold: the selected shapes' whole text, or, while typing, the selected part |
| Ctrl+I while typing | Italic for the selected part |
| Ctrl+D | Duplicate |
| Ctrl+drag | Copy what's selected where you drop it |
| Ctrl+Alt+Arrow | Add a connected copy of the shape selected on that side, and type its text; also while typing |
| Ctrl+I | Insert SVG images |
| Ctrl+Shift+C / Ctrl+Shift+V | Copy style / paste style |
| Ctrl+A | Select all |
| Ctrl+G / Ctrl+Shift+G | Group / ungroup |
| Ctrl+R / Ctrl+Shift+R | Rotate the selected shapes and images a quarter right / left |
| Ctrl+] / Ctrl+[ | Bring to front / send to back |
| Ctrl++ / Ctrl+- / Ctrl+0 | Zoom in / zoom out / reset zoom |
| Home / Shift+Home | Bring what's selected, or the whole diagram, to the window's top left / middle |
| Delete or Backspace | Delete the selection |
| Arrow keys | Move the selection 10 px (with Shift, 1 px) |
| F4 | Show or hide the side panel |
| Ctrl+F | Find a shape by its text |
| F3 / Shift+F3 | Next / previous one found |
| Space (held) or middle mouse button | Drag the view |
| Wheel / Shift+wheel | Move the view up and down / sideways |
| Ctrl+wheel | Zoom (25% to 400%) |
| Esc | Cancels a text being typed; else returns focus from the Properties panel to the canvas (applying what you typed); else ends a drag in progress, or switches to Select, or clears the selection |

The zoom label shows the percentage; its tooltip reads "Ctrl+wheel to zoom. Click, or Ctrl+0, for 100%".

## Saving and opening

- The toolbar's **File** menu has **New** (Ctrl+N), **Open...** (Ctrl+O), **Recent**, **Save** (Ctrl+S), **Save as...** (Ctrl+Shift+S), **Export as PDF...** (Ctrl+E), **Export as PNG...** (Ctrl+Shift+E) and **Exit**. Exit closes this window, as its X button does, and asks about unsaved changes; the rest of My Tools keeps running.
- **Recent** lists the diagrams opened or saved lately, ten at most, newest first, with their folders, numbered so a key opens one; first come any unsaved changes waiting to be got back (see [Getting unsaved changes back](#getting-unsaved-changes-back)), as "Unsaved: name, time". Choosing one opens it in this window, after asking about this one's changes. A diagram that isn't there any more is said so, and leaves the list. The list is the same in every editor window.
- The dialogs are "Save diagram" and "Open diagram", with the filter "SVG image (*.svg)". The suggested name is `Diagram.svg`.
- A saved diagram is a normal SVG image that any browser can show. It carries the diagram's data inside, so only My Tools can edit it again. A failed save leaves the old file as it was.
- **An SVG image made elsewhere**, such as an icon or a drawing from Inkscape, opens as a new, untitled diagram that holds it as an image, at its own size (its longer side at least 64 and at most 2000 pixels). Add to it and save it as a diagram; the file you opened is never saved over. The image also goes into the images panel. A file that isn't an SVG image gives `This isn't an SVG file.`
- Messages from the editor, in boxes titled "Diagram editor":
  - "Save the changes to <name>?" (Yes, No or Cancel), shown when closing or leaving unsaved work.
  - "<name> was changed elsewhere since it was opened here. Replace it with this diagram?" (Yes or No).
  - `Could not open <file name>: <message>`, `Could not save <file name>: <message>` and `Could not export <file name>: <message>`.
- There is no printing from the editor; print the PDF instead.

### Getting unsaved changes back

While a window has changes that aren't saved, the editor keeps a copy of its diagram, every 10 seconds, in `config\recovery`. Once you save it, or close the window and choose to save it or not, the copy is deleted. So when My Tools ends or Windows shuts down with changes not saved, at most the last 10 seconds are lost.

- When Windows shuts down, or My Tools exits from the tray menu, the editor doesn't ask about the changes, since the question could stop Windows shutting down: it keeps the copy instead.
- The next time you open the diagram editor, it lists the diagrams with changes that weren't saved, each with when its copy was made, and asks to open them. **Yes** opens each in a window of its own, with the changes still to save: **Save** saves to the file it was opened from, asking first if that file was changed since, and a diagram never saved asks where. **No** throws the changes away. **Cancel** keeps them, to ask again next time.

### Export as PDF

**Export as PDF...** (Ctrl+E) writes a copy of the diagram as a PDF file, to share or print. The dialog is "Export as PDF", with the filter "PDF document (*.pdf)"; the suggested name is the diagram's, such as `flow.pdf`, or `Diagram.pdf` for a diagram never saved.

- The page is as large as the SVG image would be, around everything with a margin, at the size the diagram has at 100% zoom.
- Shapes, lines and arrows are drawn as lines and curves, so they stay sharp when you zoom in or print.
- Text keeps the font it has in the editor, even on a computer without that font, because each letter is drawn as its outline. So the text can't be selected, copied or searched in the PDF.
- Images are drawn as pictures at 4 pixels to each pixel of the diagram, sharp enough for print, though not lines and curves like the rest. The SVG file keeps them as they are.
- The export doesn't save the diagram: the title keeps its `*` until you save, and the editor can't open the PDF. A failed export leaves the old file as it was.

### Export as PNG

**Export as PNG...** (Ctrl+Shift+E) writes a copy of the diagram as a PNG picture, which chats and emails show at once. In the dialog, the type of file chooses the size: **PNG picture, twice as large, sharper**, which is the first, or **PNG picture, actual size**.

- The picture is the same part of the diagram as the SVG and PDF files, on white, without the grid or the selection.
- A very large diagram gets fewer pixels, so the picture is at most 8000 pixels wide or high.
- As with PDF, the export doesn't save the diagram, and the editor can't open the picture.

The editor remembers your last style, routing, arrow heads, whether the Properties panel is shown, and the window size in `config\diagrameditor.json`.

---

← Previous: [Snipping and the Snip Editor](04-snipping.md) | [Contents](README.md) | Next: [Mouse Mover and Keep Awake](06-mouse-mover.md) →
