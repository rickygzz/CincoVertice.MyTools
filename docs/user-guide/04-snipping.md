# Snipping and the Snip Editor

There are three ways to take a snip, one to record a video, and one to pick a color from the screen.

| Hotkey | Action | Result |
|---|---|---|
| **Ctrl+Alt+Shift+S** | `SnipRegion` | The area you select is placed on the clipboard as an image. |
| **Ctrl+Alt+S** | `SnipAndEdit` | The same snip, then the **Snip editor** opens so you can mark it up. |
| **Ctrl+Alt+T** | `SnipText` | The text in the area you select is placed on the clipboard as text. See [Copying the text in a snip](#copying-the-text-in-a-snip). |
| **Ctrl+Alt+R** | `RecordScreen` | Records a video of the area you select, until you press Ctrl+Alt+R again. See [Recording a video](#recording-a-video). |
| **Ctrl+Alt+P** | `PickColor` | The color of the pixel you click is placed on the clipboard as text. See [Picking a color from the screen](#picking-a-color-from-the-screen). |

## Selecting an area

When you press the hotkey, the whole screen (all monitors) freezes and is shown dimmed with a cross-hair cursor.

![A frozen, dimmed screen with a notes window; the three checklist lines are selected at full brightness, with the label 400 × 140](images/snip-select-area.png)

1. Press the left mouse button and drag. The area you cover appears at normal brightness with a blue border and a label "W × H" showing its size in pixels.
2. **Release the button.** The snip is taken at once. To move or resize the selection before it's taken, turn on [Adjust the area before snipping](#adjusting-the-area-before-snipping).

To cancel, press **Esc** or click the **right mouse button**. A drag smaller than 2 pixels in either direction selects nothing and the overlay stays. Clicking away so the overlay loses focus also cancels it (not during the first second after it opens). No hint text is shown on the overlay, unless the area is adjusted before snipping. Pressing the hotkey again while a snip is open is ignored.

The diagram below shows the steps of taking a snip.

```mermaid
flowchart TD
    A["Press the snip hotkey"] --> B["Screen freezes, dimmed, cross-hair cursor"]
    B --> C["Drag with the left mouse button"]
    C --> D["Release the button: the snip is taken"]
    B -.->|"Esc or right-click"| X["Cancelled, nothing is taken"]
    D --> E["Snip is placed on the clipboard as an image"]
    E --> F{"Which hotkey?"}
    F -->|"Ctrl+Alt+Shift+S (SnipRegion)"| G["Done"]
    F -->|"Ctrl+Alt+S (SnipAndEdit)"| H["Snip editor opens"]
```

### Adjusting the area before snipping

In the snip editor, **Options** > **Adjust the area before snipping** changes how every snip is selected, from any hotkey (also the area of a screen recording):

- The snip starts with **the area you snipped last** already selected, at the same place and size, so the same part of the screen is one key away. The first time, or when that area is no longer on any monitor, you drag one as usual. An area partly off the monitors is cut to what's on them.
- Letting go of the mouse button **keeps the selection**, with eight square handles on its corners and sides, and the label says `W × H   Enter to snip`. Two round buttons sit under its bottom right corner (inside it, when it reaches the bottom of the screen): a green check mark and a cross.
- **Drag a handle** to resize the selection, **drag inside it** to move it (it stops at the edges of the screen), or **drag outside it** to draw a new one. The pointer shows which: arrows on a handle, the move arrows inside, the cross-hair elsewhere. A click outside changes nothing.
- **Enter**, or a click on the **green check mark**, takes the snip, and then whatever the hotkey does with it: **Ctrl+Alt+S** opens it in the editor, **Ctrl+Alt+T** reads its text, and so on.
- **Esc**, a click on the **cross**, or a right click cancels.
- When the editor is already open, a new snip **leaves its window where it is**, only fitting its size to the snip, rather than centering it on the screen again.

![A selection kept on the frozen screen, with eight square handles, the label "400 × 140   Enter to snip", and a cross and a green check mark under its bottom right corner](images/snip-adjust.png)

The area of each snip is remembered, in `config\snipping.json`, whether this option is on or not, so turning it on starts at your last snip. The option itself is kept with the editor's settings, in `config\snipeditor.json`, and applies from the next snip.

## The Snip editor window

The window is titled "Snip editor". It opens at the snip's size (at most 90% of the usable area of the screen your mouse is on), centered on that screen; a snip taken while it's open centers it again, unless [Adjust the area before snipping](#adjusting-the-area-before-snipping) is on. The snip is shown at 100%; a larger snip gets scroll bars. The minimum window size is 480 by 200 pixels.

**Zoom** with **Ctrl+wheel**, or **Ctrl++** and **Ctrl+-**, from 25% to 800%. The zoom shows at the right of the toolbar; click it, or press **Ctrl+0**, for 100% again. Zooming changes only what you see: you draw on the snip's own pixels, and Copy and Save give the snip at its size.

![The snip editor, with a checklist marked with an arrow, a highlighted step and a blurred booking code](images/snip-editor.png)

**Your clipboard is replaced.** The snip is placed on the clipboard as soon as the editor opens, and again after every change. Whatever the clipboard held before is gone. **Save** writes a file and does not change the clipboard.

**Several snips in one window.** If the editor is already open, a new snip is added to the same window. Earlier snips stay until you close the window. Browse them with the `<` and `>` buttons (tooltips "Previous snip of this window (Alt+Left)" and "Next snip of this window (Alt+Right)"). An "n / m" label shows where you are; its tooltip reads "The snips stay here until this window closes". Each snip keeps its own drawings and its own undo history. A minimized editor is restored when a new snip arrives.

**Closing.** Close with the X button, or press **Esc** when nothing is selected. The editor does not ask anything. All snips and drawings are lost; the clipboard keeps the last copied image.

## Tools

The tools are on the left of the toolbar, in this order. Choose one with its button or its key, then drag on the snip (or click, for Text, Step and Emoji).

![A second snip of the checklist, marked with numbered steps 1 to 3, a highlighted line with an umbrella emoji, a circle drawn with the smooth pen around the booking code, and white text with a red edge](images/snip-tools.png)

| Tool | Key | Tooltip |
|---|---|---|
| Select | V | "Select (V): click what's drawn, then drag it or its handles, arrow keys to move it, Delete to remove it, double-click a text to edit it" |
| Pen | P | "Pen (P)" |
| Smooth pen | S | "Smooth pen (S): like the pen, with the wobble of the hand evened out" |
| Highlighter | H | "Highlighter (H)" |
| Arrow | A | "Arrow (A)" |
| Rectangle | R | "Rounded rectangle (R)" |
| Text | T | "Text (T): click where it goes, Enter to end, Esc to end and select it, Shift+Enter for a new line" |
| Step | N | "Numbered step (N): each click adds the next number" |
| Emoji | E | "Emoji (E): click where it goes; pick which one from the emoji list beside the sizes" |
| Blur | B | "Blur (B): drag over what to hide. It can't be recovered from the copied or saved image" |
| Crop | C | "Crop (C): drag over the part to keep, adjust it with its handles, then Enter. Ctrl+Z brings back the rest" |

**Smooth pen** draws as the pen does, but evens out the wobble of your hand as you draw, so a circle around something looks drawn on purpose.

**Step** drops a filled circle with a number, for the steps of a how-to: each click adds the next one. Each snip counts from 1, and after you delete or undo the last step, its number is used again. The size is the circle's width, from 16 to 80 pixels (28 at first).

**Blur** is not a true blur. The covered area is replaced by the average color of the pixels just outside it, with a fixed cloudy pattern. Nothing from the covered pixels is kept, so it cannot be reversed from the copied or saved image. Blur has no color, size or transparency choices.

**Emoji** drops an emoji, in its own colors as Windows shows them, where you click, and again at each click. Choose which one from the emoji list that shows beside the sizes while the tool is chosen: at its top, **Used last** has the 10 emoji you dropped most recently, newest first, and below are all of them by group: Faces, Gestures, Marks and arrows, Work, Hearts and symbols, Nature and food. Picking one from the list also chooses the tool. With an emoji selected, picking another one changes it. An emoji has no color choice, but it has a size, from 16 to 200 pixels, and a transparency. The emoji chosen and the ones used last are remembered between runs. Flags are not offered: Windows draws them as two letters.

![The emoji list open from the toolbar: Used last with an umbrella, a thumbs up, a check mark, a train and a backpack, then the groups Faces, Gestures, Marks and arrows, Work, Hearts and symbols, Nature and food](images/snip-emoji.png)

### Cropping

Choose **Crop** (C) and drag over the part of the snip to keep. The rest is dimmed, and the frame has eight handles: drag a handle to resize it, drag inside to move it, or drag outside to start again. **Apply crop** on the toolbar, **Enter**, or a double-click inside the frame keeps only that part; **Cancel** or **Esc** leaves the snip as it was. After cropping, the tool you had before is chosen again.

![The crop tool: the top part of the checklist is in a frame with eight handles, the rest dimmed, and Apply crop and Cancel buttons on the toolbar](images/snip-crop.png)

A crop is one step of the undo history: **Ctrl+Z** brings back the whole snip. The window fits itself to what's left. Copy, Copy text and Save use the cropped snip.

## Toolbar choices

While a tool is chosen, the toolbar shows its choices after the tools; while a drawing is selected, it shows that drawing's.

![The rounded rectangle tool chosen, with its color list open: 24 colors and More colors..., then the width, the transparency and how round the corners are (12 px)](images/snip-colors.png)

- **Color of this tool** (a drop-down): a palette of 24 colors, plus "More colors...". Up to 8 custom colors are remembered, newest first.
- **Line width, or text size, in pixels (- and +)**: line widths 1, 2, 3, 4, 5, 6, 8, 10, 12, 16, 20, 24, 32, 40, 48; text sizes 10, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 64, 72. Step sizes 16, 20, 24, 28, 32, 40, 48, 64, 80. Emoji sizes 16, 20, 24, 32, 40, 48, 64, 80, 96, 128, 160, 200 (48 at first).
- **Transparency**: 0 to 90% in steps of 10.
- **Arrow heads:** "Head at the end", "Head at the start", "Heads at both ends".
- **How round the corners are**, for rectangles, and for a highlighted area when it's selected: "Square", 4, 8, 12, 16, 24, 32 or 48 px (12 at first).
- **Text edge:** an "Edge" color drop-down and an edge width list ("No edge" for 0, otherwise "N px": 0, 1, 2, 3, 4, 5, 6, 8, 10, 12).
- **Apply crop** and **Cancel**, while a crop is adjusted.
- Buttons for Undo, Redo, Copy, Copy text and Save, then `<` and `>` with several snips, and the zoom.
- **Options**, on the right:
  - **Leave this window out of new snips** (on at first): the editor stays on the screen while you snip, but isn't in the screenshot. Turn it off to snip the editor itself.
  - **Adjust the area before snipping** (off at first): a new snip starts at the area snipped last, with handles to move and resize it, and Enter takes it. See [Adjusting the area before snipping](#adjusting-the-area-before-snipping).
  - **Always on top** (off at first): the editor stays in front of every other window, even when you click another one. Kept for the next time the editor opens.

Defaults: the Pen is the starting tool unless you used another last time. Pen, Smooth pen, Arrow and Rectangle are 4 px, the Highlighter is 16 px, 50% transparent and yellow, Text is 24 px and Step is 28 px. Everything else starts red. Arrow heads start at the end, and the text edge starts off with white as the edge color. Each tool remembers its own color, size and transparency between runs.

## Keys in the editor

| Key | Effect |
|---|---|
| Ctrl+Z | Undo |
| Ctrl+Y or Ctrl+Shift+Z | Redo |
| Ctrl+C | Copy the snip with its drawings to the clipboard |
| Ctrl+Shift+C | Copy the text in the snip, as text |
| Ctrl+S | Save |
| Alt+Left / Alt+Right | Previous / next snip |
| `-` or `[` | Next smaller size |
| `+` or `]` | Next larger size |
| V, P, S, H, A, R, T, N, E, B, C | Choose a tool |
| Ctrl+A | Select everything drawn |
| Ctrl+D | Duplicate what's selected |
| Ctrl+] / Ctrl+[ | Bring what's selected to the front / send it to the back |
| Ctrl++ / Ctrl+- / Ctrl+0 | Zoom in / out / back to 100% |
| Esc | Ends a text being typed; else cancels a crop; else deselects the selection; else closes the editor |
| Enter / Shift+Enter | End a text / start a new line in a text; Enter also applies a crop |

While you are typing a text, these keys belong to the text. When the text ends they work again right away. When you end a text with Esc, an empty text is dropped; otherwise the text is kept and selected.

## Select tool

Choose Select (V), or end a text with Esc.

![A text selected, with eight handles, its size and edge on the toolbar, and its right-click menu: Duplicate, Bring to front, Send to back, Reset to original and Delete](images/snip-select.png)

- **Select:** click a drawing. Lines and rectangle outlines are selected by clicking on the line (the empty inside of a rectangle does not count). Texts, blurs and highlighted areas are selected anywhere in their box. An arrow can be selected on its line or on its head(s).
- **Select several:** Shift+click adds a drawing, or takes it away. Dragging on an empty part draws a box that selects what's wholly inside it (with Shift, adds it). **Ctrl+A** selects everything.
- **Move:** drag it, or use the arrow keys (10 px; with Shift, 1 px).
- **Scale:** drag one of the small white square handles. A box shows 8 handles (4 corners and 4 edge middles). An arrow shows only its two end points. Where handles overlap, the nearest one is used. There is no rotation.
  - A text changes its font size.
  - A pen line is scaled and its width changes with it.
  - A highlighter line becomes a highlighted area.
  - With several drawings selected, the frame around them all has the 8 handles and scales them together: each keeps its place in the frame. Texts and step numbers grow or shrink around their middle, and arrows move their ends with the frame. Line widths stay as they are.
- **Edit a text:** double-click it.
- **Delete:** press Delete or Backspace.
- **Right-click** a drawing for its menu:
  - **Duplicate** (Ctrl+D) adds a copy, 10 pixels down and to the right, and selects it. A copy of a step gets the next number.
  - **Bring to front** (Ctrl+]) and **Send to back** (Ctrl+[) put it over or under the other drawings. Each is grayed out when it's there already.
  - **Reset to original** returns that one drawing to how it was first drawn, however many changes it had. It is enabled only when the drawing has changed.
  - **Delete**.
- While a drawing is selected, the toolbar shows and changes its color, size, transparency, arrow heads, corners and text edge instead of the tool's.
- Every change can be undone with Ctrl+Z. Esc deselects.

## Recording a video

Press **Ctrl+Alt+R** (`RecordScreen`) and drag over the area to record, as for a snip. When you release the button (or press **Enter**, with [Adjust the area before snipping](#adjusting-the-area-before-snipping) on):

- A red frame shows the area, and a small bar below it (or above, when there's no room) counts down, **Starts in 3**, then shows how long it has recorded. Drag the bar by its time to move it. Neither is in the video, and the bar doesn't take the focus from the program you record.
- **Pause** stops adding to the video, and **Resume** goes on; the time paused isn't in the video.
- To stop, press **Ctrl+Alt+R** again or click **Stop**. Stopping during the countdown records nothing. After a moment, a dialog titled "Save recording" asks where to save, starting in your Videos folder with the name `Recording yyyy-MM-dd HHmmss.mp4`. Choose **MP4 video** or **GIF animation** as the type. Cancel deletes the recording.
- A notification says it was saved. Click it to open the folder with the file selected.

![A notes window being recorded: a red frame around the checklist, and below its right edge the bar titled "Recording (Ctrl+Alt+R stops)" showing 0:07, Pause and Stop](images/screen-recording.png)

In the video:

- **The mouse pointer**, as it was on the screen, unless `ShowMouseCursor = false` in recording.cfg. When a program hides it, as some do while you type, the video doesn't show it either.
- **Clicks**: a ring that grows and fades where you click: yellow for the left button, blue for the right, green for the middle.
- **Shortcuts**: those you press with Ctrl, Alt or Win, and keys such as Enter, Esc, Tab and F1 to F24, in the bottom left corner, as `Ctrl+Shift+P`. What you type is never shown, so a password or message you type doesn't end up in the video.

An MP4 is H.264, made with the encoder built into Windows, using the graphics card when it can; it plays in any video player and in browsers. A GIF is made from the video once you save it, at fewer frames a second and at most 800 pixels wide by default, and plays over and over; it's handy to paste into chats and documents, but its colors are fewer and its file larger. Neither has sound. Width and height are made even, which the encoder needs, so an area 1 pixel off loses that pixel. While it's recorded, the video is kept in your temporary folder.

If Windows can't record, or the file can't be saved, a notification says why. If saving fails, the original MP4 is
kept in your temporary folder; the notification gives its path. Copy it to a safe folder to keep it. An existing GIF
is replaced only after the new GIF has been written successfully.

### recording.cfg

`config\recording.cfg` is created with the defaults the first time you record, and read at each recording, so a change applies at the next one. It's in the config editor's file list.

| Setting | Meaning | Allowed | Default |
|---|---|---|---|
| `FramesPerSecond` | How smooth the video is; more makes larger files | 5 to 30 | 20 |
| `Quality` | How sharp, against how large the file is | `Low`, `Medium`, `High` | `Medium` |
| `MaxMinutes` | Stops by itself after this long, then asks where to save | 0 to 240; 0 for never | 0 |
| `Countdown` | Seconds counted down before it starts | 0 to 10; 0 for none | 3 |
| `ShowClicks` | Show a ring where you click | `true`, `false` | `true` |
| `ShowKeys` | Show the shortcuts you press | `true`, `false` | `true` |
| `ShowMouseCursor` | Show the mouse pointer in the video; `false` leaves it out, as for a recording of a slideshow | `true`, `false` | `true` |
| `Folder` | Where the save dialog starts; `%USERPROFILE%`-style variables work | a folder that exists; empty for Videos | empty |
| `GifFramesPerSecond` | Frames a second kept when you save as a GIF | 2 to 20 | 10 |
| `GifMaxWidth` | A wider GIF is made smaller, in pixels | 200 to 1920 | 800 |

A value that can't be used is shown in a notification titled `recording.cfg` when you record, and squiggled in the config editor; that setting keeps its default.

## Copying the text in a snip

My Tools can read the text in a snip (OCR) and put it on the clipboard as text, to paste anywhere. It uses the text recognition built into Windows, so nothing leaves your computer.

- **Ctrl+Alt+T** (`SnipText`): select an area as for any snip. Its text goes on the clipboard, and a notification says "Copied N lines of text." The image is not copied, and no window opens.
- In the snip editor, click **Copy text** or press **Ctrl+Shift+C**. It reads the snip as it is shown: cropped, with your drawings. A blurred area stays unreadable, and text you added is read too. A note under the button says how many lines were copied. The next change in the editor copies the image again, replacing the text on the clipboard.

Each line of text on the screen becomes one line, top to bottom, indented with spaces as far as it is in the snip, so code keeps its indentation. Tables and columns come out as plain lines, without their layout. Handwriting isn't read.

Some editors draw a dot for each space, such as Visual Studio with **View White Space** on. Those dots are left out of the text. A dot first on a line, before a word, is kept as a bullet. Code still reads best with them turned off (in Visual Studio, **Ctrl+R, Ctrl+W**).

If nothing could be read, you are told "No text found in the snip." Very small text, or text on a busy background, may be read with mistakes or not at all: zoom in on it before you snip it. Code is harder than ordinary text: expect a few wrong letters, such as `I` for `l`.

Windows reads the languages you have added in **Settings > Time & language > Language & region**, using the first one in that list that it can read. If none of them can be read, you are told so. Add a language there, with its **Optical character recognition** feature.

The hotkey **Ctrl+Alt+T** is in the `hotkeys.cfg` that a new install creates. If your `hotkeys.cfg` is older, add the line `SnipText = Ctrl+Alt+T` yourself: see [Hotkeys](02-hotkeys.md).

## Saving

Press **Ctrl+S** or click **Save**. The dialog is titled "Save snip", with the file types "PNG image (*.png)", "JPEG image (*.jpg)" and "Bitmap (*.bmp)" (PNG first). The first time, it starts in `Pictures\Screenshots` if that folder exists, otherwise in `Pictures`, with PNG chosen. After that it starts in the folder you saved to last, with the file type you used last, even after a restart; if that folder is gone, it starts in `Pictures\Screenshots` again. It suggests the name `Snip yyyy-MM-dd HHmmss.png` (or `.jpg`, `.bmp`), which is the date and time of the save. For example, `Snip 2026-11-04 153012.png` is a snip saved on 4 November 2026 at 15:30:12. The file extension decides the format; any other extension saves a PNG.

Your tool choices are saved in `config\snipeditor.json` after every change. If that file is missing or damaged, the defaults are used.

## Picking a color from the screen

Press **Ctrl+Alt+P** (`PickColor`). The screen freezes, as for a snip, and a magnifier follows the pointer, showing the pixels around it larger, with the one in the middle framed. Under it are that pixel's color and its value, such as `#1E90FF` and `rgb(30, 144, 255)`.

![The magnifier over the letter W of a title: its pixels eight times larger, the one in the middle framed, and under it #191970, rgb(25, 25, 112) and the keys to use](images/color-magnifier.png)

| Key or mouse | Effect |
|---|---|
| Click, or **Enter** | Copies the color as HEX: `#1E90FF` |
| **Ctrl**+click, or **Ctrl+Enter** | Copies the color as RGB: `rgb(30, 144, 255)` |
| Arrow keys | Move the pointer by one pixel; with **Shift**, by ten |
| Mouse wheel, **+** and **-** | Zoom the magnifier in and out, from 2 to 32 times |
| **Esc**, or a right click | Closes it without copying anything |

The color is the pixel's as it was when the screen froze, on any monitor.

### The Color window

After a pick, the **Color** window opens (or, if it's open, shows the new color):

![The Color window, showing a picked blue color, its values, shades and matching colors](images/color-picker.png)

- **In the middle**, the chosen color, large, with its values, each with a **Copy** button:
  - **HEX**: `#1E90FF`
  - **RGB**: `rgb(30, 144, 255)`, each from 0 to 255
  - **HSL**: `hsl(210, 100%, 56%)`, hue, saturation and lightness
  - **HSV**: `hsv(210, 88%, 100%)`, hue, saturation and value
- **On the left**, its shades: three darker above it and three lighter below it. The color picked is the one in the middle, marked with a dot.
- **On the right**, under **Goes well with**, a dark and a light color of each hue that goes well with it: **Neutral** (nearly gray, with a hint of its hue, for text and backgrounds), **Complementary** (the opposite hue), **Analogous** (30° either side) and **Triadic** (120° either side).

Click any of those colors to see its values in the middle; the one shown is framed. **Use as base** makes the shades and the colors that go well from the color shown, instead of the one picked. **Back to picked** shows the color you picked again, with its own shades and colors that go well; it's grayed out while that's what is shown.

**Pick another color from the screen** freezes the whole screen again to pick a new color, as **Ctrl+Alt+P** does: the Color window isn't in the frozen screen, so you see what's behind it. The new color is copied as HEX (Ctrl+click: RGB) and replaces the one in the window, and **Back to picked** then goes back to it. **Esc** cancels the pick and leaves the window as it was.

Hover over a color to see its HEX value. **Esc** closes the window, and **F1** opens this page.

The hotkey **Ctrl+Alt+P** is in the `hotkeys.cfg` that a new install creates. If your `hotkeys.cfg` is older, add the line `PickColor = Ctrl+Alt+P` yourself: see [Hotkeys](02-hotkeys.md).

---

← Previous: [Calculator](03-calculator.md) | [Contents](README.md) | Next: [Diagram Editor](05-diagram-editor.md) →
