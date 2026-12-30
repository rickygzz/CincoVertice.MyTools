# MyTools

**Everyday Windows tools, one shortcut away.**

Capture a screenshot and explain it with arrows. Record a quick how-to and trim it into a short video. Find what
changed between two documents. Keep notes, arrange your windows, convert a measurement, or turn a repeated task into a
shortcut—all from your system tray.

**Free and open source. No installer.** Download the Windows ZIP, extract it, and run MyTools.

[**Download for Windows**](https://github.com/rickygzz/CincoVertice.MyTools/releases/latest) ·
[**Try the step-by-step tutorials**](docs/user-guide/16-tutorials.md) ·
[**See every feature**](#see-it-in-action) ·
[**Get help**](docs/user-guide/README.md)

![MyTools snip editor showing a trip checklist with an arrow, a highlighted step, and a hidden sample booking code](docs/user-guide/images/snip-editor.png)

*Make the useful part of a screenshot obvious. These screenshots show the real MyTools interface with sample data.*

## Your first two minutes

1. [Download the latest release](https://github.com/rickygzz/CincoVertice.MyTools/releases/latest) and extract the ZIP into a folder you can write to.
2. Run `CincoVertice.MyTools.Ui.Win.exe`. Look for **My Tools** in the Windows system tray; check the hidden icons arrow if needed.
3. Press **Ctrl+Alt+S**, drag over part of your screen, and add an arrow in the editor. **Ctrl+C** copies it; **Ctrl+S** saves it.
4. Press **Ctrl+Alt+C**, type `10 km to mi`, and press **Enter**.

You can also right-click the tray icon and choose a tool from **Actions**. If a shortcut is already taken by another
program, **Hotkey problems** in the tray menu tells you which one. [First-run help](docs/user-guide/01-getting-started.md).

The release is self-contained: you do not need to install .NET. Settings stay in a `config` folder next to the program.
The tray menu's **Back up or restore settings** saves that folder to a ZIP, and restores one after showing what changes.
Windows may ask you to confirm an unsigned application; see [Troubleshooting](docs/user-guide/11-troubleshooting.md).

## What would you like to do?

| Your task | MyTools can help | Start here |
|---|---|---|
| Explain something on your screen | Snip, draw arrows, add text and numbered steps, hide details, crop, and save | **Ctrl+Alt+S** · [Tutorial](docs/user-guide/16-tutorials.md#1-explain-a-screenshot) |
| Copy words you cannot select | Capture an area and recognize its text for the clipboard | **Ctrl+Alt+T** · [Tutorial](docs/user-guide/16-tutorials.md#2-copy-text-from-a-picture) |
| Show someone what to click | Record an area as MP4 or GIF, with optional click and shortcut overlays | **Ctrl+Alt+R** · [Tutorial](docs/user-guide/16-tutorials.md#3-record-a-short-how-to) |
| Make a recording short and clear | Cut it, speed up the waits, fade, add titles, a close-up, music and your voice; save MP4 or GIF | Tray → **Video editor** · [Tutorial](docs/user-guide/16-tutorials.md#9-turn-a-recording-into-a-short-video) |
| Find what changed | Compare and edit two text files or pasted texts side by side | Tray → **Compare files...** · [Tutorial](docs/user-guide/16-tutorials.md#4-find-what-changed-between-two-texts) |
| Work out a number or conversion | Calculate expressions; convert units, temperatures, time zones, and dates; translate a line between Spanish, Portuguese, and English | **Ctrl+Alt+C** · [Tutorial](docs/user-guide/16-tutorials.md#7-calculate-and-convert-without-breaking-your-flow) |
| Put a plan into a picture | Draw shapes, connectors, and tables, or write a Mermaid flowchart that lays itself out; save editable SVG and export PNG or PDF | **Ctrl+Alt+D** · [Tutorial](docs/user-guide/16-tutorials.md#5-draw-a-plan-you-can-share) |
| Fix the text you selected | Change its case, sort or trim lines, encode or decode it, format JSON, in any program | **Ctrl+Alt+X** · [Guide](docs/user-guide/17-text-transforms.md) |
| Keep notes that are always there | Write in Markdown, a tab per note, with tasks, nested lists, tables, colored code, emoji, a preview, and search; each is saved as you type, and exports to HTML or PDF | **Ctrl+Alt+N** · [Guide](docs/user-guide/23-notes.md) |
| Find and handle files quickly | Browse in tabs and two folders side by side, preview pictures, text and Markdown, keep favorite and recent folders, and see which folders take the most space | **Ctrl+Alt+F** · [Guide](docs/user-guide/24-file-explorer.md) |
| Stop typing the same phrase | Type a short name, such as `btw`, and get the full text | Tray → **Edit hotkeys...**, then `hotstrings.cfg` · [Guide](docs/user-guide/19-hotstrings.md) |
| Keep your workspace organized | Design window zones and drop windows into them | **Shift while dragging a window** · [Tutorial](docs/user-guide/16-tutorials.md#6-set-up-a-workspace-that-fits-your-task) |
| Reuse a color you see | Pick a screen color, copy its values, and explore matching shades | **Ctrl+Alt+P** · [Guide](docs/user-guide/04-snipping.md#picking-a-color-from-the-screen) |
| Find your pointer during a presentation | Dim the screen around a spotlight that follows the pointer | **Tap Left Ctrl twice** · [Guide](docs/user-guide/14-mouse-spotlight.md) |
| Keep the computer awake temporarily | Toggle Keep Awake, which stays on after a restart until you turn it off, or use the separate configurable mouse mover | **Ctrl+Alt+K** / **Ctrl+Alt+M** · [Guide](docs/user-guide/06-mouse-mover.md) |
| Choose your own shortcuts | See every action with its shortcut; press a new one to assign it | Tray → **Hotkeys...** · [Guide](docs/user-guide/02-hotkeys.md#the-hotkeys-window) |
| Save time on repeated steps | Run scripts from the tray or a shortcut | [First shortcut tutorial](docs/user-guide/16-tutorials.md#8-make-a-shortcut-for-a-repeated-task) |
| Read, search, or fix JSON | Colors, a tree of values, JMESPath search, schema checks, repair, and conversions | **Ctrl+Alt+J** · [Guide](docs/user-guide/18-json-editor.md) |
| Write or understand a regular expression | See its matches in your own text, what a replacement gives beside it, and the pattern explained in plain English: what each part does, why it finds nothing, and what VS Code would refuse | Tray → **Regex tester** · [Guide](docs/user-guide/20-regex-tester.md) |
| Tidy source-code formatting | Check C# and JavaScript files and choose which formatting fixes to apply | [Code review guide](docs/user-guide/09-code-review.md) |

## See it in action

Pick a task, see what it looks like, then follow the tutorial. Screenshots show real MyTools windows with
sample data. Try the [included sample files](docs/tutorials/README.md); Windows theme and scaling may look different.

### Explain a screenshot

**Useful for:** answering a question, reporting a problem, or showing a friend where to click.

Press **Ctrl+Alt+S**, choose an area, and draw attention to what matters. Add arrows, text, shapes, freehand marks,
numbered steps, or emoji. Hide details with Blur, crop the image, and copy or save the result. Keep several snips in
one editor and undo changes as you work.

![A snip of a trip checklist marked with numbered steps, a highlighted line, an emoji, a circle and an outlined note](docs/user-guide/images/snip-tools.png)

[Screenshot tutorial](docs/user-guide/16-tutorials.md#1-explain-a-screenshot) · [Complete guide](docs/user-guide/04-snipping.md)

### Copy text from a picture

**Useful for:** a screenshot, an error message, or a document whose text will not select.

Press **Ctrl+Alt+T**, drag over the words, and paste the recognized text into your document. Already editing a snip?
Use **Copy text** there. Recognition accuracy depends on the image, so check the result before using it.

[Text-capture tutorial](docs/user-guide/16-tutorials.md#2-copy-text-from-a-picture)

### Record a quick explanation

**Useful for:** a short how-to, a bug report, or a demonstration that needs motion.

Press **Ctrl+Alt+R** and select an area. After the countdown, show the steps, then press the shortcut again to stop.
Save an **MP4** video or a looping **GIF**. Pause and resume from the recording bar. Optional overlays show clicks
and keyboard shortcuts. Recordings have no audio.

![A red frame around the area being recorded, with the recording bar showing the time, Pause and Stop](docs/user-guide/images/screen-recording.png)

[Recording tutorial](docs/user-guide/16-tutorials.md#3-record-a-short-how-to) · [Recording settings](docs/user-guide/04-snipping.md#recordingcfg)

### Turn a recording into a short video

**Useful for:** a recording with waits, wrong clicks, or a long install in the middle.

Choose **Video editor** from the tray and open an MP4. Split and delete on the timeline, let **Find waits...** speed
up or cut the stretches where nothing moves, and fade parts in and out. Draw titles, arrows, and blurs with the snip
editor's tools, put a close-up small in a corner, add music, or record your voice over it. Waveforms show where
speech starts. Save a new MP4 or GIF at the size and quality you choose, with an estimate first; the original stays
as it was.

![The video editor with a trip video cut into four parts, a map close-up small in the corner, a title drawn over the lake, and music under it, with waveforms on the parts and the music](docs/user-guide/images/video-editor.png)

[Video tutorial](docs/user-guide/16-tutorials.md#9-turn-a-recording-into-a-short-video) · [Video editor guide](docs/user-guide/22-video-editor.md)

### See what changed between two texts

**Useful for:** revised notes, checklists, configuration files, and source code.

Choose **Compare files...** from the tray. Open two files, paste text on either side, or type directly. Added and
removed lines have different colors; changed words have stronger highlights. Both sides are editable, with undo,
synchronized scrolling, difference navigation, and options to ignore whitespace or case.

![Side-by-side text comparison showing changes to a weekend trip plan](docs/user-guide/images/compare-files.png)

[Comparison tutorial](docs/user-guide/16-tutorials.md#4-find-what-changed-between-two-texts) · [Sample texts](docs/tutorials/README.md)

### Keep notes that are always there

**Useful for:** a to-do list, trip plans, meeting notes, or a command you need again.

Press **Ctrl+Alt+N** and write. Each note is a tab and a Markdown file, saved as you type, and the window opens
again as you left it. Headings, bold, lists, tasks to tick, tables, and code blocks in their language's colors
show as you type; **Tab** puts a list item a level in, and the toolbar inserts emoji and code blocks.
**Ctrl+P** shows the note as a formatted page beside it, and **Export** saves that page as HTML or PDF.
**Ctrl+Shift+F** searches every note, **Ctrl+1** to **Ctrl+0** switch tabs, **Ctrl++** and **Ctrl+-** zoom, and
**Help > Markdown in notes** lists everything a note understands.

![The Notes window with a weekend-trip note in Markdown on the left and its formatted preview, with ticked tasks and a table, on the right](docs/user-guide/images/notes.png)

![Notes in dark colors, with a JSON block and a PowerShell block in their colors, in the note and in its preview](docs/user-guide/images/notes-dark.png)

[Notes guide](docs/user-guide/23-notes.md) · [Markdown in notes](docs/user-guide/23-notes.md#markdown) · [Code blocks](docs/user-guide/23-notes.md#code-blocks)

### Find and handle files

**Useful for:** sorting photos, comparing a folder with its backup, or finding a file without opening five of them.

Press **Ctrl+Alt+F**. Each tab is a folder, and **F6** shows a second one beside it: **F7** copies what's selected
across, **F8** moves it. **Alt+P** previews pictures, text, code, and Markdown. Double-click a folder in the path to
go to it, or click it to choose one beside it. Right-click a tab to duplicate it, copy its folder's path, or keep the
folder as a favorite.

Disk filling up? **Ctrl+Shift+S** shows which folders and files take the most space, everything inside them counted.
A folder's right-click menu has **Open in PowerShell**, plus Git Bash, VS Code, 7-Zip, and WinMerge when you have
them; Windows' own menu is one click further.

![The file explorer with numbered tabs, a folder tree with favorites, a folder of trip photos, and the selected photo of a lake in the preview](docs/user-guide/images/file-explorer.png)

![Two folders side by side in the file explorer, a trip and its backup, each with its own tabs and path](docs/user-guide/images/file-explorer-two-panes.png)

[File explorer guide](docs/user-guide/24-file-explorer.md) · [Two panes](docs/user-guide/24-file-explorer.md#two-panes) · [What takes up the space](docs/user-guide/24-file-explorer.md#what-takes-up-the-space) · [Right-click menu](docs/user-guide/24-file-explorer.md#the-right-click-menu)

### Calculate, convert, and get back to work

**Useful for:** a quick total, a measurement in another unit, or planning across time zones.

Press **Ctrl+Alt+C**. Type an expression such as `10 km to mi` or `100 F to C` and press **Enter**. Use history to
reuse a result or change an earlier calculation; it's still there the next time you start MyTools, until you type
`clear`. The calculator also supports dates, named values, and time-zone conversions. Start a line with `br:`,
`en:`, or `sp:` to translate it to Portuguese, English, or Spanish; this one needs the internet, through Google
Translate.

![Calculator history showing arithmetic, distance, temperature, and data-size conversions](docs/user-guide/images/calculator.png)

![Calculator history with a distance conversion and three lines translated with br:, en:, and sp:](docs/user-guide/images/calculator-translate.png)

[Calculator tutorial](docs/user-guide/16-tutorials.md#7-calculate-and-convert-without-breaking-your-flow) · [All expressions](docs/user-guide/03-calculator.md)

### Put a plan into a picture

**Useful for:** explaining a process, planning a trip, mapping a project, or sketching an idea.

Press **Ctrl+Alt+D**. Draw shapes and connectors, add labels, and arrange your plan. Connectors follow shapes as
you move them. Add tables, or paste cells from Excel or Google Sheets as one. Rotate and flip shapes, group objects,
use layers, insert SVG images, and restyle the selection from the bar that floats above it. Ctrl+drag copies, and
guides show when shapes are evenly spaced. Save editable SVG, or export PNG and PDF to share.

![A four-step trip-planning diagram in the diagram editor](docs/user-guide/images/diagram-editor.png)

Prefer to type it? The **Mermaid** tool takes a flowchart written as text, such as `A[Start] --> B{Rain?}`, and lays
it out by itself. Double-click it to change the text or start from a template, resize it to spread it out, or turn
it into ordinary shapes.
Import and export `.mmd` files, or paste a flowchart copied from a README.

![A Mermaid flowchart of weekend choices, laid out by the diagram editor, with Yes and No branches](docs/user-guide/images/diagram-mermaid.png)

[Diagram tutorial](docs/user-guide/16-tutorials.md#5-draw-a-plan-you-can-share) · [Open this sample SVG](docs/tutorials/samples/weekend-plan.svg) · [Mermaid flowcharts](docs/user-guide/05-diagram-editor.md#mermaid-flowcharts)

### Give your windows a place

**Useful for:** writing beside reference material, comparing documents, or keeping a chat beside your main task.

Design a layout in **Edit window zones...**. Start dragging a window and press **Shift** to show the numbered
zones, then drop it where you want it. Use columns, rows, grids, or your own sizes. Each monitor can have its own layout.

![Window-zone editor with one wide zone on the left and two stacked zones on the right](docs/user-guide/images/window-zones.png)

[Workspace tutorial](docs/user-guide/16-tutorials.md#6-set-up-a-workspace-that-fits-your-task) · [Window-zone guide](docs/user-guide/13-window-zones.md)

### Reuse a color from your screen

**Useful for:** matching colors in a document, presentation, diagram, or design.

Press **Ctrl+Alt+P**, point at a color, and pick it. Copy its HEX, RGB, HSL, or HSV value. The color window shows
lighter and darker shades and colors that go well together.

![The color picker's magnifier showing a title's letter enlarged, with the pixel's HEX and RGB values](docs/user-guide/images/color-magnifier.png)

![Color window showing a picked blue color, numeric values, shades, and matching colors](docs/user-guide/images/color-picker.png)

[Color-picker guide](docs/user-guide/04-snipping.md#picking-a-color-from-the-screen)

### Choose your own shortcuts

**Useful for:** a shortcut that clashes with another program, or giving one to a tool or script you use often.

Choose **Hotkeys...** from the tray. Every action and script is listed with its shortcut, in three lists: Actions,
Configuration, and Scripts. Select one, click **Assign shortcut...**, and press the keys you want; it works at once.
**Remove shortcut** turns one off. Prefer the light or dark look? The moon or sun button on the right switches.

![The hotkeys window listing actions and scripts with their shortcuts, in Actions, Configuration, and Scripts lists](docs/user-guide/images/hotkeys-window.png)

[Hotkeys window](docs/user-guide/02-hotkeys.md#the-hotkeys-window) · [All default shortcuts](docs/user-guide/12-quick-reference.md)

### Make repeated steps a shortcut

**Useful for:** pasting without formatting, opening a web search, filling a repeated message, or starting a workflow.

Run the included scripts from the tray before assigning shortcuts. When you want more, the built-in editor colors
your scripts and points out syntax problems. Scripts can work with the clipboard, ask questions, launch programs,
and type into the active window.

![Script editor displaying the included sample web-search script with syntax highlighting](docs/user-guide/images/scripts.png)

[First shortcut tutorial](docs/user-guide/16-tutorials.md#8-make-a-shortcut-for-a-repeated-task) · [Script guide](docs/user-guide/08-scripts.md)

### Read and fix JSON

**Useful for:** an API response, a settings file, or a log line you need to understand.

Press **Ctrl+Alt+J** and open or paste JSON. Colors, line numbers, and collapsible sections make it readable; the
tree shows its values. Search with text or a JMESPath expression, copy a value's path, format or minify, sort keys,
repair almost-JSON, check a schema, and convert to YAML or CSV.

![The JSON editor showing a sample weekend-trip document with colors and its tree of values](docs/user-guide/images/json-editor.png)

[JSON editor guide](docs/user-guide/18-json-editor.md)

### Small tools for everyday interruptions

| Need | Tool | How to start |
|---|---|---|
| Find your mouse during a presentation | A spotlight follows the pointer and dims the surrounding screen | Tap **Left Ctrl twice** · [Guide](docs/user-guide/14-mouse-spotlight.md) |
| See which window you're typing in | The screen dims around the active window, framed | Tap **Right Ctrl twice** · [Guide](docs/user-guide/14-mouse-spotlight.md#app-spotlight) |
| Keep a video or notes in view | Keep the active window on top of the others, or let it go | **Ctrl+Alt+Win+T** · [Guide](docs/user-guide/13-window-zones.md#keeping-a-window-on-top) |
| See your shortcuts on a keyboard | A drawn keyboard with your hotkeys on their keys, or what each key types | Tray → **Keyboard** · [Guide](docs/user-guide/21-keyboard.md) |
| Keep the computer awake while you need it | Keep Awake, ticked in the tray menu and still on after a restart | **Ctrl+Alt+K** · [Guide](docs/user-guide/06-mouse-mover.md) |
| Move the pointer periodically | A separate, configurable mouse mover | **Ctrl+Alt+M** · [Guide](docs/user-guide/06-mouse-mover.md) |
| Edit settings as text | A config editor with colors, suggestions, problem hints, and a dark look | Tray → **Edit hotkeys...** · [Guide](docs/user-guide/07-config-editor.md) |
| Tidy C# and JavaScript formatting | A folder checker and configurable fixer | Tray → **Check folder for standard...** · [Guide](docs/user-guide/09-code-review.md) |
| Learn a tool while using it | The built-in user guide, with search | **F1** in supported windows · [Contents](docs/user-guide/README.md) |

### More to see

<table>
  <tr>
    <td width="50%"><a href="docs/user-guide/03-calculator.md#time-zones"><img src="docs/user-guide/images/calculator-suggestions.png" alt="The calculator offering places, each with its UTC offset, while a time is converted"></a><br><b>Calculator suggestions</b>: places, units, and functions as you type.</td>
    <td width="50%"><a href="docs/user-guide/21-keyboard.md"><img src="docs/user-guide/images/keyboard.png" alt="The Keyboard window showing the default hotkeys on a drawn keyboard"></a><br><b>Keyboard</b>: your hotkeys on their keys, or what each key types.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/20-regex-tester.md#in-words"><img src="docs/user-guide/images/regex-tester-words.png" alt="The regex tester telling a pattern for dates in numbered steps, beside a sample text with its matches colored"></a><br><b>Regex tester</b>: matches colored as you type, and the pattern explained in plain English.</td>
    <td><a href="docs/user-guide/07-config-editor.md"><img src="docs/user-guide/images/config-editor.png" alt="hotkeys.cfg in the config editor with a problem underlined and names offered"></a><br><b>Config editor</b>: colors, suggestions, and problems shown as you type.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/19-hotstrings.md"><img src="docs/user-guide/images/hotstrings.png" alt="Sample hotstrings such as btw and omw in hotstrings.cfg"></a><br><b>Hotstrings</b>: type <code>btw</code>, get "by the way".</td>
    <td><a href="docs/user-guide/18-json-editor.md#dark-or-light"><img src="docs/user-guide/images/json-editor-dark.png" alt="The JSON editor in dark colors"></a><br><b>Dark or light</b>: the JSON editor, notes, file explorer, config editor, hotkeys, and help windows switch.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/05-diagram-editor.md#tables"><img src="docs/user-guide/images/diagram-table.png" alt="A packing list drawn as a table in the diagram editor, with a header row"></a><br><b>Diagram tables</b>: rows and columns of text, pasted from a spreadsheet or edited in a grid.</td>
    <td><a href="docs/user-guide/05-diagram-editor.md#mermaid-flowcharts"><img src="docs/user-guide/images/diagram-mermaid-templates.png" alt="The Mermaid window with its Templates menu open"></a><br><b>Mermaid templates</b>: ten flowcharts to start from, previewed with <b>Apply</b>.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/05-diagram-editor.md#style-and-properties"><img src="docs/user-guide/images/diagram-quick-bar.png" alt="A selected step of a diagram with the quick style bar above it and its Styles menu open"></a><br><b>Quick style bar</b>: colors, font, and ready-made looks right above the selection.</td>
    <td><a href="docs/user-guide/22-video-editor.md#size-and-quality"><img src="docs/user-guide/images/video-save.png" alt="The video save window with format, picture size, frame rate, quality, and a size estimate"></a><br><b>Saving a video</b>: MP4 or GIF, size and quality, and how large it will be.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/23-notes.md#markdown"><img src="docs/user-guide/images/notes-emoji.png" alt="The notes window's Emoji menu, with the emoji used last and a grid of faces"></a><br><b>Emoji in notes</b>: in color, from the toolbar, the ones used last first.</td>
    <td><a href="docs/user-guide/03-calculator.md#dates"><img src="docs/user-guide/images/calculator-dates.png" alt="Calculator history with a date plus 30 days, the days between two dates, and the workdays in June"></a><br><b>Dates</b>: days between dates, a date plus a month, workdays.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/24-file-explorer.md#material-icons"><img src="docs/user-guide/images/file-explorer-dark.png" alt="The file explorer in dark colors with Material icons, previewing a Markdown plan"></a><br><b>Material icons</b>: folders and files you can tell apart at a glance, in light or dark.</td>
    <td><a href="docs/user-guide/01-getting-started.md#the-tray-icon-and-menu"><img src="docs/user-guide/images/help-window.png" alt="The help window showing a page of the guide with its picture"></a><br><b>Help, built in</b>: <b>F1</b> opens the guide at the page you need, with pictures and search.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/24-file-explorer.md#what-takes-up-the-space"><img src="docs/user-guide/images/folder-sizes.png" alt="The folder sizes of a trip: Videos takes most of it, then Photos and a zip file, each with its size and a bar"></a><br><b>Folder sizes</b>: which folders and files take the most space.</td>
    <td><a href="docs/user-guide/20-regex-tester.md#when-it-finds-nothing"><img src="docs/user-guide/images/regex-tester-why.png" alt="The regex tester telling how far a pattern gets in the sample text, and which part of it isn't there"></a><br><b>Why a pattern finds nothing</b>: how far it gets, and what the text has there instead.</td>
  </tr>
  <tr>
    <td><a href="docs/user-guide/10-files-and-updates.md#back-up-or-restore-settings"><img src="docs/user-guide/images/settings-restore.png" alt="The restore window listing the settings files a backup would replace or add, and one it would keep"></a><br><b>Restoring settings</b>: every file it would change, listed before anything changes.</td>
    <td><a href="docs/user-guide/09-code-review.md"><img src="docs/user-guide/images/code-review.png" alt="A code standard check of a sample folder, listing each file's issues with their line and what is wrong"></a><br><b>Code review</b>: formatting issues in C# and JavaScript files, by file and line.</td>
  </tr>
</table>

## Make it your own

Choose your own shortcuts in **Hotkeys...**, by pressing them, or as text in **Edit hotkeys...**. Use the included
`PasteAsText` script to paste without formatting,
or make a script that asks a question, opens a program, or types a reusable message. You can run tools and scripts
from the tray before assigning any hotkeys.

The everyday tools run locally. Update checks are optional, and the calculator's translations are the only other
thing sent online, and only the line you translate. Scripts can open websites and launch programs you choose.

[Customize hotkeys](docs/user-guide/02-hotkeys.md) · [Explore scripts](docs/user-guide/08-scripts.md) ·
[Browse the complete user guide](docs/user-guide/README.md)

## Updates and feedback

[Releases](https://github.com/rickygzz/CincoVertice.MyTools/releases) ·
[Report a problem or suggest a feature](https://github.com/rickygzz/CincoVertice.MyTools/issues)

**About My Tools...** in the tray menu shows your version. **Check for updates...** opens the newer release when one is available.
[Updating and uninstalling](docs/user-guide/10-files-and-updates.md).

## For contributors

MyTools is built with C# and WinForms. Start with [ARCHITECTURE.md](ARCHITECTURE.md).
The shared `common/` library is a Git submodule.

```powershell
git clone --recurse-submodules https://github.com/rickygzz/CincoVertice.MyTools.git
cd CincoVertice.MyTools
dotnet build src/CincoVertice.MyTools.sln
```

[Maintaining screenshots and release copy](docs/marketing/README.md).

## License

[GNU General Public License v3.0](https://www.gnu.org/licenses/gpl-3.0.en.html). You are welcome to use, modify, and redistribute MyTools under its license.
