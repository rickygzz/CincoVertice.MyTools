# Quick Reference: Default Shortcuts

The **Keyboard** window (tray → **Keyboard**) shows your hotkeys on a drawn keyboard; see [Keyboard](21-keyboard.md).

![The Keyboard window with Ctrl and Alt held, showing the default hotkeys on their keys](images/keyboard.png)

## Global hotkeys (work anywhere)

| Shortcut | Action |
|---|---|
| Ctrl+Alt+C | Calculator |
| Ctrl+Alt+S | Snip, then edit |
| Ctrl+Alt+Shift+S | Snip to the clipboard |
| Ctrl+Alt+T | Snip, then copy the text in it |
| Ctrl+Alt+R | Record a video of an area; again to stop |
| Ctrl+Alt+P | Pick a color from the screen |
| Ctrl+Alt+D | New diagram editor window |
| Ctrl+Alt+M | Turn the mouse mover on or off |
| Ctrl+Alt+K | Keep the computer awake, or stop |
| Ctrl+Alt+Win+T | Keep the active window on top of the others, or stop |
| Ctrl+Alt+X | Transform the text selected: case, lines, base64, URL, JSON (see [Text Transforms](17-text-transforms.md)) |
| Ctrl+Alt+J | New JSON editor window (see [JSON Editor](18-json-editor.md)) |
| Ctrl+Alt+N | Notes, saved as you type (see [Notes](23-notes.md)) |
| Ctrl+Alt+F | File explorer: tabs, two panes, a preview (see [File Explorer](24-file-explorer.md)) |
| Left Ctrl, twice | Show where the mouse is: see [Mouse Spotlight](14-mouse-spotlight.md) |
| Right Ctrl, twice | Show which window is active: see [Mouse Spotlight](14-mouse-spotlight.md#app-spotlight) |

All other actions have no default hotkey. Add them in `hotkeys.cfg`.

## Window zones

| Key | Effect |
|---|---|
| Shift, or a right click, while dragging a window | Shows the zones, which stay until the next press; drop the window on one to put it there. See [Window Zones](13-window-zones.md). |

## Calculator

| Key | Effect |
|---|---|
| Enter | Calculate |
| Esc | Hide |
| Ctrl+H | Show or hide history |
| Up / Down | Bring back the lines entered before |
| Ctrl+Arrow (Shift for larger steps) | Move the window |

## Snip editor

| Key | Effect |
|---|---|
| V, P, S, H, A, R, T, N, E, B, C | Select, Pen, Smooth pen, Highlighter, Arrow, Rectangle, Text, Step, Emoji, Blur, Crop |
| Ctrl+Z / Ctrl+Y or Ctrl+Shift+Z | Undo / redo |
| Ctrl+C / Ctrl+S | Copy / save |
| Ctrl+Shift+C | Copy the text in the snip |
| Alt+Left / Alt+Right | Previous / next snip |
| `-` or `[` / `+` or `]` | Smaller / larger size |
| Arrows (Shift for 1 px) | Nudge the selection |
| Delete or Backspace | Delete the selection |
| Ctrl+A / Ctrl+D | Select all / duplicate the selection |
| Ctrl+] / Ctrl+[ | Bring to front / send to back |
| Ctrl++ / Ctrl+- / Ctrl+0, or Ctrl+wheel | Zoom in / out / 100% |
| Enter while cropping | Apply the crop |
| Esc | End text, cancel a crop, deselect, or close |

## Diagram editor

| Key | Effect |
|---|---|
| V, C, L, R, U, O, D, P, H, Y, M, B, T, G, A | Select, Connector, Line, Rectangle, Rounded rectangle, Ellipse, Diamond, Parallelogram, Hexagon, Cylinder, Document, Container, Text, Mermaid, Table |
| Ctrl+N / Ctrl+O / Ctrl+S / Ctrl+Shift+S | New / open / save / save as |
| Ctrl+E | Export as PDF |
| Ctrl+Shift+E | Export as PNG |
| Ctrl+Z / Ctrl+Y or Ctrl+Shift+Z | Undo / redo |
| Delete or Backspace | Delete the selection |
| Space (held) or middle mouse button | Drag the view |
| Esc | Cancel a text, end a drag, switch to Select, or clear the selection |
| Ctrl+X / Ctrl+C / Ctrl+V / Ctrl+D | Cut / copy / paste / duplicate |
| Ctrl+I | Insert SVG images |
| Ctrl+Shift+C / Ctrl+Shift+V | Copy style / paste style |
| Ctrl+A | Select all |
| Ctrl+G / Ctrl+Shift+G | Group / ungroup |
| Ctrl+R / Ctrl+Shift+R | Rotate a quarter right / left |
| Ctrl+] / Ctrl+[ | Bring to front / send to back |
| Ctrl++ / Ctrl+- / Ctrl+0 | Zoom in / out / reset |
| F4 | Properties panel |
| Arrows (Shift for 1 px) | Nudge the selection |
| Ctrl+Alt+Arrow | Add the next shape on that side, connected, and type its text |

## Config editor

| Key | Effect |
|---|---|
| Ctrl+S | Save |
| F5 | Read the list of files again |
| Ctrl+0 | Reset zoom |
| Ctrl+wheel | Zoom |
| Shift+wheel | Scroll sideways |
| Ctrl+Space | Suggestions; Enter or Tab writes the one chosen, Esc closes them |

## Compare files

| Key | Effect |
|---|---|
| F7 / Shift+F7 | Next / previous change |
| F5 | Read the files again |
| Ctrl+O | Choose the left file, or two files |
| Ctrl+S | Save the side with the caret |
| F6 | Move the caret to the other side |
| Ctrl+Z / Ctrl+Y | Undo / redo on that side |

## Regex tester

| Key | Effect |
|---|---|
| Ctrl+1 to Ctrl+4 | Matches, Result, In words, Quick reference |

---

← Previous: [Troubleshooting](11-troubleshooting.md) | [Contents](README.md) | Next: [Window Zones](13-window-zones.md) →
