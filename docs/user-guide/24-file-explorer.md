# File Explorer

A window to find and handle files, quicker to open and to move around in than Windows Explorer: tabs, two folders side by side, a preview of the file selected, and your favorite folders on the left. Copying, moving and deleting are Windows' own, so you get its progress window and its questions, and the right-click menu is Windows' menu, with what your other programs add to it. Windows Explorer itself stays as it is.

![The file explorer with numbered tabs, a folder tree with favorites, a folder of trip photos, and the selected photo of a lake in the preview on the right](images/file-explorer.png)

Open it with **Ctrl+Alt+F**, or from the tray menu, **File explorer**. It opens on the screen the mouse is on. Asking again while it's open brings it to the front, and moves it to the mouse's screen if it's on another one. Press **F1** in the window to open this page.

If you used My Tools before this version, your `hotkeys.cfg` has no line for it yet: give `OpenFileExplorer` a shortcut in the **Hotkeys** window (see [Hotkeys](02-hotkeys.md)), or open it from the tray menu.

## Moving around

- **Double-click** a folder, or select it and press **Enter**, to go into it. **Backspace** or **Alt+Up** goes to the folder above, with the one you left selected.
- **Alt+Left** and **Alt+Right** go back and forward, as in a browser. Each tab keeps its own history.
- **Recent** on the toolbar lists the last 15 folders you went to, in any tab, the latest first; choose one to go there. **Clear the list** at its end empties it. The list is kept for next time.
- The path above the list is a row of buttons, one per folder from the drive down. Click one to list the folders beside it, itself ticked, and choose where to go; the drive's button lists your drives. **Double-click** a button to go straight to its folder: in `D:\Trips\Photos`, double-click **Trips**. **Middle-click** one to open its folder in a new tab. The **›** after a folder lists the folders in it, the next one of the path ticked. When the path is longer than the pane, the first folders go into the **«** menu at its start.
- To type a path, click the empty part after the buttons, or press **Ctrl+L**, **Alt+D** or **F4**: the buttons become a box with the path selected. Type or paste a path and press **Enter**; **Esc**, or clicking elsewhere, brings the buttons back. The box also takes a path relative to the folder shown (`..\Photos`), variables such as `%APPDATA%`, quotes, and a file's path, which shows its folder with the file selected.
- Typing the first letters of a name in the list selects it.
- The tree on the left has **Favorites**, then **This PC** with each drive; open a folder's arrow to see the folders in it, click one to show it. It follows the list you're using: its drive opens down to the folder shown, which is selected. **View > Folder tree** (**Ctrl+B**) hides it, or shows it again; the window remembers which.

A folder that changes, from this window or any program, is read again a moment later. If the folder shown is deleted, the window goes to the nearest folder above it that's still there.

## Files

| To | Do |
|---|---|
| Open a file with its program | Double-click it, or **Enter** |
| Rename | **F2**, or click the name of the file selected |
| Delete to the Recycle Bin | **Delete** |
| Delete for good | **Shift+Delete** (Windows asks first) |
| Copy, cut, paste | **Ctrl+C**, **Ctrl+X**, **Ctrl+V** |
| Copy the path | **Ctrl+Shift+C**: each path in quotes, or the folder's when nothing is selected |
| See its properties | **Alt+Enter** |
| Make a folder | **Ctrl+Shift+N**, then type its name |
| Select all | **Ctrl+A** |
| Read the folder again | **F5** |

Files copied or cut here can be pasted in Windows Explorer, and the other way around. Pasting into the folder a file is in makes a copy with a new name, as Windows does.

Dragging works too, between the panes, onto a folder in the list or the tree, and to and from other programs: files move on the same drive and are copied to another one. Hold **Ctrl** to copy, **Shift** to move.

The list's columns are Name, Date modified, Type and Size. Click a column's title to sort by it; click it again to turn the order around. Folders always come first, and numbers in names are sorted by their value: `photo 2` before `photo 10`. Each tab keeps its own sorting; a new tab starts with that of the tab it was opened from.

## The right-click menu

A right click on files or folders, in the list or the tree, or the menu key, shows a short menu at once: **Open**, **Open in new tab** (folders), **Cut**, **Copy**, **Rename**, **Delete**, **Folder sizes...** (one folder), **Copy as path**, **Add to favorites** or **Remove from favorites**, **Show in Windows Explorer** and **Properties** (**Alt+Enter**).

![The right-click menu of a Photos folder: open, open in a new tab or in PowerShell, cut, copy, rename, delete, folder sizes, copy as path, favorites, properties and more options](images/file-explorer-menu.png)

On one folder, **Open in PowerShell** opens PowerShell there (PowerShell 7 when it's installed, else Windows PowerShell), and **Open in Git Bash** opens Git Bash there when Git for Windows is installed. Each opens in its own window, which is Windows Terminal when that's your default terminal.

Three more show, each with its program's icon, when their programs are installed:

- **Open in Code** opens what's selected in Visual Studio Code. A right click on an empty part of the list has it too, for the folder shown.
- **7-Zip** is 7-Zip's own menu, with the commands and language you chose in 7-Zip's options: add to an archive, extract, test, checksums. Only 7-Zip is asked, and only when you point at it, so the menu still shows at once.
- **WinMerge** compares in WinMerge: **Compare** with two or three files or folders selected, left to right. With one, **Select left side** keeps it, and **Compare to** and its name, on another, compares the two, as in WinMerge's own menu; **Compare...** alone opens WinMerge with it, asking for the other.

**Show more options** at its end opens Windows' own menu for them: open with, share, send to, and what other programs add, such as an archiver's or a version control's commands. Windows takes a moment to gather those, as with Windows 11's own menu. To go straight to it, hold **Shift** while you right-click, or press **Shift+F10**; Shift also shows the longer menu, as in Windows Explorer.

A right click on an empty part of the list has the folder's commands: **New folder**, **Paste**, **Refresh**, **Folder sizes...**, **Copy folder's path**, **Open in Windows Explorer**, **Open in Code**, **Open in PowerShell**, **Open in Git Bash** and **Add to favorites**.

## Tabs

Each pane has tabs above its list, each with a folder of its own. They look and work as the [Notes](23-notes.md) tabs: each of the first ten shows its number in a red circle.

- **Ctrl+T** or the **+** button opens a new tab at `C:\`. A **middle click** on a folder, in the list or the tree, opens it in a new tab.
- **Ctrl+W** (or **Ctrl+F4**) or a **middle click** on a tab closes it. A pane always keeps one.
- **Right-click** a tab for its menu: **New tab**, **Duplicate tab**, which opens another at the same folder beside it, sorted the same, **Copy folder's path**, in quotes, **Add to favorites** or **Remove from favorites**, for the tab's folder, and **Close tab**.

![The menu of the Recipes tab: New tab, Duplicate tab, Copy folder's path, Add to favorites and Close tab](images/file-explorer-tab-menu.png)

- **Ctrl** and a tab's number (**Ctrl+1** to **Ctrl+9**, then **Ctrl+0** for the tenth) shows that tab of the pane you're using.
- **Ctrl+Tab** and **Ctrl+Shift+Tab** go to the next and the one before.
- Drag a tab left or right to move it.

The tabs open the next time as you left them, each sorted as it was.

## Two panes

**View > Two panes** (**F6**) shows a second list beside the first, with tabs of its own, to see two folders at once. The pane you're using has a colored line above it; **Tab** goes to the other one.

![Two folders side by side, a trip and its backup, each with its own tabs and path; a line above the left one shows it is in use](images/file-explorer-two-panes.png)

- **F7** (**Copy to other pane**) copies what's selected to the folder the other pane shows.
- **F8** (**Move to other pane**) moves it there.

## What takes up the space

**Folder sizes...** shows which folders and files take the most space in a folder, everything inside them counted. Right-click a folder or a drive, in the list or the tree, or an empty part of the list for the folder shown (**Ctrl+Shift+S**, or **View > Folder sizes...**).

![The folder sizes of a trip: Videos takes most of it, then Photos and a zip file, each with its size, a bar for its part and how many files are in it](images/folder-sizes.png)

- The largest come first, folders and files together, each with its size, its part of the folder as a bar, and how many files are in it.
- **Double-click** a folder, or press **Enter**, to see what takes the space in it; **Backspace** goes back up. It was all measured already, so this is at once.
- **Largest files** on the toolbar lists the 200 largest files in the folder and all those inside it, wherever they are.
- **Double-click** a file, or right-click anything and choose **Show in the file explorer**, to see it there, where you can delete or move it. Then **F5** measures again.
- A whole drive can take a while: the status bar says how much was measured so far, and **Stop** (**Esc**) shows that much. The file explorer can be used meanwhile.

The sizes are the files' own, hidden ones included, which can differ a little from what they take on the disk. Links to other folders aren't followed. OneDrive files that are only online count as taking nothing. Folders Windows doesn't let you open can't be measured, and the status bar says how many there were, so a drive's total can be less than the space Windows says is used.

## Preview

**View > Preview** (**Alt+P**) shows the selected file on the right:

- Pictures (PNG, JPEG, GIF, BMP, icons, TIFF), fitted to the panel.
- Markdown files as a formatted page, as the [Notes](23-notes.md) preview shows them.
- Text and code, with JSON, C#, JavaScript, TypeScript, shell and PowerShell in color. Only a large file's start is shown.
- For anything else, and folders, its name, size and date.

Selecting several shows how many and their size. Text in the preview can be selected and copied.

## Favorites

**View > Add this folder to favorites** (**Ctrl+D**), or **Add to favorites** in the list's right-click menu, puts the folder shown under **Favorites** in the tree; in a tab's right-click menu, that tab's folder. Right-click a favorite to remove it. Files dropped on a favorite are copied or moved into it, as on any folder of the tree.

At first the favorites are your Desktop, Downloads, Documents and Pictures.

## Material icons

**View > Material icons** shows the icons of VS Code's Material Icon Theme instead of Windows': each folder by its name (`src`, `docs`, `test`, `node_modules` and thousands more, with an open folder in the tree), each file by its name (`package.json`) or its extension (`.cs`, `.ts`, `.md`). **View > Windows icons** goes back. Programs, shortcuts and icon files keep their own icon, and drives keep Windows'.

![The file explorer in dark colors with Material icons: folders such as Music and Photos have icons of their own, and a Markdown plan shows as a formatted page](images/file-explorer-dark.png)

To give your own folders and files an icon of the theme, write `config\fileexplorericons.json` as Material Icon Theme's settings in VS Code, and press **F5**:

```json
{
  "folders": { "Trips": "images", "build": "dist" },
  "files": { "*.mts": "javascript", "hotkeys.cfg": "settings" }
}
```

A folder's icon is named without its `folder-` (`dist` is `folder-dist`); a file's key is `*.` and an extension, or a whole name. The names are the file names in `materialicons\icons` next to the app, without `.svg`; one that isn't there is left out. Your names come before the theme's.

The icons are Material Icon Theme's, under the MIT license (`licenses\MaterialIconTheme-MIT.txt`).

## Zoom, hidden files and the dark look

**Ctrl++** and **Ctrl+-**, or **Ctrl** and the mouse wheel over a list or the tree, make the lists and the tree larger or smaller: their text, icons and columns, from 50% to 300%, in the same steps as the [Notes](23-notes.md). **View > Reset zoom** goes back to 100%; **View > Zoom in** and **Zoom out** do the same as the keys. The toolbar, the path and the preview keep their size.

**Shift** and the mouse wheel over a list scroll it sideways, when its columns are wider than the pane.

**View > Hidden files** (**Ctrl+H**) shows the files and folders Windows hides, such as `desktop.ini`.

The window follows Windows' dark or light mode until you choose with the **Dark**/**Light** button on the right of the toolbar.

The window's size, the tabs, the panes, the preview, the favorites, the recent folders, the zoom, the icons and these choices are kept in `config\fileexplorer.json`.
