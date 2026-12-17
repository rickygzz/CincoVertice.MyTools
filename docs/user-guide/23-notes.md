# Notes

A window to write notes in, as you would in Notepad++: write, close it, and next time it opens with your notes as you left them. Nothing to save: each note is saved a second after you stop typing. Notes are written in Markdown, which shows as you type: headings are larger, bold is bold, code is in a fixed-width font. The preview shows a note as a formatted page beside it.

![The Notes window with a weekend-trip note, its tasks, table and crossed-out line in Markdown on the left, and its preview as a formatted page on the right](images/notes.png)

Open it with **Ctrl+Alt+N**, or from the tray menu, **Notes**. Asking again while it's open brings it to the front. Press **F1** in the window to open this page.

To jot something down at once, the action `OpenNewNotes` opens the window with a new note to type in, or the new one already there if you haven't typed in it yet. It has no hotkey at first: to give it one, add a line to `hotkeys.cfg`, as `OpenNewNotes = Ctrl+Alt+Shift+N` (see [Hotkeys](02-hotkeys.md)).

## Where the notes are

Each note is a Markdown file (`.md`) in the `notes` folder next to `MyTools.exe`. They're ordinary text files: open them in any editor, back them up, or keep the folder in a synced drive. Rename a note (**Rename...** or **F2**) and its file is renamed too.

A new note is called `Note 1`, `Note 2` and so on, and gets its file once you type something in it. Close a note's tab (**Close tab**, **Ctrl+W**, or a middle click on the tab) and its file stays; a note you emptied is deleted with its tab.

**Open...** (**Ctrl+O**) opens any note or text file, also outside the `notes` folder. It's saved as you type too, keeping its encoding and its line endings.

The tabs open the next time as you left them, each at the place you were writing, with the same tab shown. A note left empty isn't opened again: when the window closes, its tab goes, and its file too if it had one in the `notes` folder. If a note is changed by another program while the window is open, it's read again when the window comes to the front.

If a note can't be saved (its file is in use by another program, say), the status bar says why and it's tried again every second. Closing the window then asks before your changes are lost.

## Markdown

Everything a note understands, as you type it and in the [preview](#preview):

| Type | Shows |
|---|---|
| `# Title`, `## Section`, `### Part` | A heading, larger the fewer the `#` |
| `**bold**` or `__bold__` | **bold** |
| `*italic*` or `_italic_` | *italic* |
| `~~crossed out~~` or `~crossed out~` | ~~crossed out~~ |
| `==marked==` | ==marked==, as with a highlighter |
| `` `code` `` | `code` in a fixed-width font |
| ```` ``` ```` on a line, then lines, then ```` ``` ```` | A block of code: nothing inside counts as Markdown |
| ```` ```json ````, then lines, then ```` ``` ```` | A block of code in its language's colors: see [Code blocks](#code-blocks) |
| `- item`, `* item`, `1. item` | A list, its mark in blue; **Enter** starts the next item, **Tab** puts one a level in |
| `- [ ] to do`, `- [x] done` | A task list; click the box or press **Ctrl+Enter** to tick it |
| `> quoted` | A quote, in gray |
| `[text](https://example.com)` | A link; addresses starting with `https://` or `www.` too. **Ctrl+click** opens it |
| `[text](Other note.md)` | A link to another note, opened in a tab |
| `![description](images/picture.png)` | A picture: its link in the note, the picture in the preview |
| `\| a \| b \|`, then `\|---\|---\|` and rows | A table, laid out in the preview |
| `---` | A line across |
| A line ending in two spaces or `\` | The next line starts below it, in the same paragraph |
| Several empty lines | One empty line starts a new paragraph; each one after it is an empty line in the preview too |

The marks themselves (`#`, `**`, `~~`, `==`, `` ` ``) stay in the text, faint, so what you see is what's in the file. Marks only count around a word: `a == b` and `~/folder` stay as written. Put a `\` before a mark to keep it as written, as in `\*not italic\*`.

Emoji show in their colors, in the note and in the preview, as Windows shows them elsewhere. Flags show as two letters, as they do everywhere in Windows. In a PDF, emoji are black and white.

The toolbar's **Emoji** button puts one at the caret, over the selection if there is one. At its top, **Used last** has the 10 you inserted most recently, newest first; below are all of them by group, as in the snip editor. The ones used last are remembered between runs.

![The Emoji menu open over a packing list, with the emoji used last in a row at its top and the Faces group's grid beside it](images/notes-emoji.png)

**Help > Markdown in notes** in the notes window opens this section.

## Code blocks

A block of code starts with a line of three backticks and ends with another. Write the language's name right after the first three, and the block shows in that language's colors, as you type and in the preview:

````
```json
{ "name": "Ann", "age": 42 }
```
````

The name can be written in any case. A block with no name, or a name not in the table, shows in one color, as code. A block not closed yet is colored to the end of the note.

The toolbar's **Code block** lists the languages below, and Plain text: choosing one puts the selection in a block of that language, or, with nothing selected, an empty block with the caret inside it. The block always gets lines of its own.

![The Code block menu open, listing Plain text, Bash, C#, JavaScript, JSON, PowerShell and TypeScript, over a note with a JSON block and a PowerShell block](images/notes-code-block.png)

| Language | Names | What's colored |
|---|---|---|
| JSON | `json`, `jsonc` | Names, strings, numbers, `true`, `false`, `null`, comments |
| C# | `cs`, `csharp`, `c#` | Keywords, strings of every kind (`"..."`, `@"..."`, `$"..."`, `"""..."""`), characters, numbers, comments, functions called |
| TypeScript and JavaScript | `ts`, `typescript`, `tsx`, `js`, `javascript`, `jsx` | Keywords, strings and templates (`` `...` ``), numbers, comments, functions called |
| Bash and other shells | `bash`, `sh`, `shell`, `zsh` | The command, its options (`-f`, `--all`), variables (`$HOME`, `${USER}`), keywords, strings, comments |
| curl | `curl` | As Bash: `curl`, its options (`-X`, `-H`, `--data`), the strings sent |
| PowerShell | `powershell`, `pwsh`, `ps1`, `ps` | Cmdlets (`Get-ChildItem`), parameters and operators (`-Path`, `-gt`), variables (`$env:TEMP`), keywords in any case, strings and here-strings, numbers (`1KB`), comments (`#` and `<# #>`) |

What's between the colored parts, as brackets and commas, keeps the text's color. The colors follow the window's: light or dark.

![The Notes window in dark colors, with a JSON block and a PowerShell block in their colors, in the note and in its preview](images/notes-dark.png)

An example of each, as the notes window and this window show them:

```json
{
  "trip": "Weekend",
  "people": 4,
  "booked": true,
  "notes": null
}
```

```cs
// Counts the days left
public static int DaysLeft(DateTime trip) => (trip - DateTime.Today).Days;
```

```ts
const items = await fetch(`/api/trips/${id}`); // load the trip
```

```bash
if test -f "$HOME/packing.txt"; then cat "$HOME/packing.txt"; fi # the list
```

```curl
curl -X POST "https://example.com/api/trips" -H 'Content-Type: application/json' --data '{"days": 2}'
```

```powershell
Get-ChildItem -Path $env:TEMP | Where-Object { $_.Length -gt 1MB } # large files
```

**Help > Code blocks** in the notes window opens this section.

## Preview

**View > Preview** (**Ctrl+P**) shows the note beside it as a formatted page: headings, lists with their boxes ticked or not, tables, code, and the pictures it links to. It follows your typing, a moment after you stop, and shows the tab you're on. Click a link in it to open it, as **Ctrl+click** does in the note. Drag the line between the two to make the preview wider or narrower. Press **Ctrl+P** again to hide it; the window remembers whether it's shown. To read a note without the Markdown beside it, choose **View > Preview only** (**Ctrl+Shift+P**): the preview takes the whole window. Press it again to bring the note back; a new note, **Ctrl+F**, or a line chosen in the search also brings it back.

## Export

**Export > As HTML...** saves the note shown as a web page, and **Export > As PDF...** as a PDF, both laid out as the preview shows it, in light colors. Choose where: the note's own folder is offered, with the note's name. The page's title is the note's first heading, or else its name.

- **HTML** is one file: its pictures are inside it, so it shows anywhere, even sent on its own. Code blocks keep their colors, and tasks show as boxes, ticked or not. Links stay as written, so a link to another note only works beside it.
- **PDF** is printed by **Microsoft Print to PDF**, which comes with Windows: its pages are Letter or A4, as that printer is set. If it's not there, tick it in Windows' **Turn Windows features on or off**.

## Finding

**Find** (**Ctrl+F**) opens a bar over the note: type, and every match is marked, the first after the caret selected. **Enter** or **F3** goes to the next, **Shift+Enter** or **Shift+F3** to the one before, round past the end. **Aa** matches capitals and small letters as typed. **Esc** closes it. What's typed is found as it is: `*` or `.` are just those characters.

**Search all notes** (**Ctrl+Shift+F**) opens a list under the note of every line with the text, in every note in the `notes` folder and every tab open, notes not yet saved included. Click a line, or press **Enter** on it, and its note opens there, the text selected. From the search box, **Down** goes to the list.

![Search all notes listing the lines with "lake" in two notes, with each note's name and line number](images/notes-search.png)

## Lists, tasks and links

Press **Enter** at the end of a list item and the next one starts: `- ` again, the next number after `1. `, an empty box after a task. **Enter** on an empty item ends the list, taking its mark away. **Shift+Enter** is a plain new line.

Press **Tab** at the start of a list item, before its text, and it goes a level in, under the item above: a numbered one starts again at `1.` or goes on from the items already there, and the items after it are numbered again. Its own items go in with it. **Shift+Tab** takes the item the caret is on a level out again. With several lines selected, each item among them moves. The note keeps numbers at every level, as Markdown has them, so other Markdown programs read it as a list; the editor and the preview show the second level as a, b, c and the third as i, ii, iii. On the line you are on, the editor shows the number as it is written, the one you edit.

![A packing list with items three levels deep: numbered 1, 2, 3, then a, b under them, then i, in the note and in its preview](images/notes-lists.png)

Click a task's box, `[ ]`, to tick it, `[x]`; click again to untick it. **Ctrl+Enter** does the same for the task the caret is on.

**Ctrl+click** a link to open it: a web address in your browser, a note (`[plan](Trip%20plan.md)`, from the note's folder) in a tab, any other file with its program.

## Pictures

Paste a picture (**Ctrl+V** after a snip, for example) and it's saved as a PNG in an `images` folder beside the note, named after the note and the time, and its link is written where you pasted: `![screenshot](images/Note-1-20261213-143005.png)`. The note shows the link, not the picture; **Ctrl+click** it to open the picture. Any Markdown viewer shows it.

## Tabs and view

Each of the first ten tabs shows its number on its left, in red: **Ctrl+1** to **Ctrl+9** show those tabs, and **Ctrl+0** the tenth. Drag a tab along the tab bar to move it, or press **Ctrl+Alt+Left** or **Ctrl+Alt+Right** to move the tab shown one place; the numbers follow the new order, which is kept for next time.

Line numbers run down the left of the note. A long line that wraps keeps one number, so the numbers match the file's lines. **View > Line numbers** hides or shows them, and **View > Word wrap** (**Alt+Z**) wraps long lines at the edge of the window or keeps each on one row, with a bar to scroll sideways; the window remembers both.

**View > Zoom in** (**Ctrl++**) and **Zoom out** (**Ctrl+-**), or **Ctrl** with the mouse wheel, make the note and the preview larger or smaller, from 50% to 300%; **View > Reset zoom** shows the zoom and puts it back to 100%. Only what you see changes, never the file, and the window remembers it.

**Dark** and **Light**, on the right of the toolbar (also **View > Dark colors**), switch the window's colors. It follows Windows' mode until you choose, and keeps your choice.

## Keys

| Key | Effect |
|---|---|
| Ctrl+N or Ctrl+T | New note |
| Ctrl+O | Open a note or text file |
| F2 | Rename the note shown |
| Ctrl+W or Ctrl+F4 | Close the note's tab |
| Ctrl+Tab, Ctrl+Shift+Tab | Next or previous tab (also Ctrl+PageDown, Ctrl+PageUp) |
| Ctrl+1 to Ctrl+9, Ctrl+0 | The tab with that number; 0 is the tenth |
| Ctrl+Alt+Left, Ctrl+Alt+Right | Move the tab shown one place left or right |
| Ctrl+F, F3, Shift+F3 | Find in the note, the next match, the one before |
| Ctrl+Shift+F | Search all notes |
| Ctrl+P | Show or hide the preview |
| Ctrl+Shift+P | The preview alone, in the whole window, or the note again |
| Alt+Z | Word wrap on or off |
| Ctrl++, Ctrl+-, Ctrl+wheel | Zoom in or out |
| Enter, Shift+Enter | In a list, the next item; a plain new line |
| Ctrl+Enter | Tick or untick the task on the caret's line |
| Tab, Shift+Tab | In a list, the item a level in or out |
| Ctrl+click | Open the link |
| Ctrl+B | Bold: puts `**` around the selection |
| Ctrl+I | Italic: puts `*` around the selection |
| Ctrl+Z, Ctrl+Y | Undo, redo |
| Ctrl+S | Saves now; there's no need, it's saved as you type |

---

← Previous: [Video Editor](22-video-editor.md) | [Contents](README.md)
