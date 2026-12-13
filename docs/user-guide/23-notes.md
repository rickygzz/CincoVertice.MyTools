# Notes

A window to write notes in, as you would in Notepad++: write, close it, and next time it opens with your notes as you left them. Nothing to save: each note is saved a second after you stop typing. Notes are written in Markdown, which shows as you type: headings are larger, bold is bold, code is in a fixed-width font.

Open it with **Ctrl+Alt+N**, or from the tray menu, **Notes**. Asking again while it's open brings it to the front. Press **F1** in the window to open this page.

## Where the notes are

Each note is a Markdown file (`.md`) in the `notes` folder next to `MyTools.exe`. They're ordinary text files: open them in any editor, back them up, or keep the folder in a synced drive. Rename a note (**Rename...** or **F2**) and its file is renamed too.

A new note is called `Note 1`, `Note 2` and so on, and gets its file once you type something in it. Close a note's tab (**Close tab**, **Ctrl+W**, or a middle click on the tab) and its file stays; a note you emptied is deleted with its tab.

**Open...** (**Ctrl+O**) opens any note or text file, also outside the `notes` folder. It's saved as you type too, keeping its encoding and its line endings.

The tabs open the next time as you left them, each at the place you were writing, with the same tab shown. If a note is changed by another program while the window is open, it's read again when the window comes to the front.

If a note can't be saved (its file is in use by another program, say), the status bar says why and it's tried again every second. Closing the window then asks before your changes are lost.

## Markdown

| Type | Shows |
|---|---|
| `# Title`, `## Section`, `### Part` | A heading, larger the fewer the `#` |
| `**bold**` or `__bold__` | **bold** |
| `*italic*` or `_italic_` | *italic* |
| `` `code` `` | `code` in a fixed-width font |
| ```` ``` ```` on a line, then lines, then ```` ``` ```` | A block of code: nothing inside counts as Markdown |
| `- item`, `* item`, `1. item` | A list, its mark in blue |
| `- [ ] to do`, `- [x] done` | A task list |
| `> quoted` | A quote, in gray |
| `[text](https://example.com)` | A link; addresses starting with `https://` or `www.` too |
| `---` | A line across |

The marks themselves (`#`, `**`, `` ` ``) stay in the text, faint, so what you see is what's in the file.

## Keys

| Key | Effect |
|---|---|
| Ctrl+N or Ctrl+T | New note |
| Ctrl+O | Open a note or text file |
| F2 | Rename the note shown |
| Ctrl+W or Ctrl+F4 | Close the note's tab |
| Ctrl+Tab, Ctrl+Shift+Tab | Next or previous tab (also Ctrl+PageDown, Ctrl+PageUp) |
| Ctrl+B | Bold: puts `**` around the selection |
| Ctrl+I | Italic: puts `*` around the selection |
| Ctrl+Z, Ctrl+Y | Undo, redo |
| Ctrl+S | Saves now; there's no need, it's saved as you type |

---

← Previous: [Video Editor](22-video-editor.md) | [Contents](README.md)
