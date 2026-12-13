# Notes

A window to write notes in, as you would in Notepad++: write, close it, and next time it opens with your notes as you left them. Nothing to save: each note is saved a second after you stop typing. Notes are written in Markdown, which shows as you type: headings are larger, bold is bold, code is in a fixed-width font. The preview shows a note as a formatted page beside it.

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

## Preview

**Preview** (**Ctrl+Shift+V**) shows the note beside it as a formatted page: headings, lists with their boxes ticked or not, tables, code, and the pictures it links to. It follows your typing, a moment after you stop, and shows the tab you're on. Click a link in it to open it, as **Ctrl+click** does in the note. Drag the line between the two to make the preview wider or narrower. Press **Ctrl+Shift+V** again to hide it; the window remembers whether it's shown. To read a note without the Markdown beside it, choose **View > Preview only** (**Ctrl+Shift+P**): the preview takes the whole window. Press it again to bring the note back; a new note, **Ctrl+F**, or a line chosen in the search also brings it back.

## Finding

**Find** (**Ctrl+F**) opens a bar over the note: type, and every match is marked, the first after the caret selected. **Enter** or **F3** goes to the next, **Shift+Enter** or **Shift+F3** to the one before, round past the end. **Aa** matches capitals and small letters as typed. **Esc** closes it. What's typed is found as it is: `*` or `.` are just those characters.

**Search all notes** (**Ctrl+Shift+F**) opens a list under the note of every line with the text, in every note in the `notes` folder and every tab open, notes not yet saved included. Click a line, or press **Enter** on it, and its note opens there, the text selected. From the search box, **Down** goes to the list.

## Lists, tasks and links

Press **Enter** at the end of a list item and the next one starts: `- ` again, the next number after `1. `, an empty box after a task. **Enter** on an empty item ends the list, taking its mark away. **Shift+Enter** is a plain new line.

Click a task's box, `[ ]`, to tick it, `[x]`; click again to untick it. **Ctrl+Enter** does the same for the task the caret is on.

**Ctrl+click** a link to open it: a web address in your browser, a note (`[plan](Trip%20plan.md)`, from the note's folder) in a tab, any other file with its program.

## Pictures

Paste a picture (**Ctrl+V** after a snip, for example) and it's saved as a PNG in an `images` folder beside the note, named after the note and the time, and its link is written where you pasted: `![screenshot](images/Note-1-20261213-143005.png)`. The note shows the link, not the picture; **Ctrl+click** it to open the picture. Any Markdown viewer shows it.

## Tabs and view

Drag a tab along the tab bar to move it; the order is kept for next time.

Line numbers run down the left of the note. A long line that wraps keeps one number, so the numbers match the file's lines. **View > Line numbers** hides or shows them, and **View > Word wrap** (**Alt+Z**) wraps long lines at the edge of the window or keeps each on one row, with a bar to scroll sideways; the window remembers both.

**Dark** and **Light**, on the right of the toolbar (also **View > Dark colors**), switch the window's colors. It follows Windows' mode until you choose, and keeps your choice.

## Keys

| Key | Effect |
|---|---|
| Ctrl+N or Ctrl+T | New note |
| Ctrl+O | Open a note or text file |
| F2 | Rename the note shown |
| Ctrl+W or Ctrl+F4 | Close the note's tab |
| Ctrl+Tab, Ctrl+Shift+Tab | Next or previous tab (also Ctrl+PageDown, Ctrl+PageUp) |
| Ctrl+F, F3, Shift+F3 | Find in the note, the next match, the one before |
| Ctrl+Shift+F | Search all notes |
| Ctrl+Shift+V | Show or hide the preview |
| Ctrl+Shift+P | The preview alone, in the whole window, or the note again |
| Alt+Z | Word wrap on or off |
| Enter, Shift+Enter | In a list, the next item; a plain new line |
| Ctrl+Enter | Tick or untick the task on the caret's line |
| Ctrl+click | Open the link |
| Ctrl+B | Bold: puts `**` around the selection |
| Ctrl+I | Italic: puts `*` around the selection |
| Ctrl+Z, Ctrl+Y | Undo, redo |
| Ctrl+S | Saves now; there's no need, it's saved as you type |

---

← Previous: [Video Editor](22-video-editor.md) | [Contents](README.md)
