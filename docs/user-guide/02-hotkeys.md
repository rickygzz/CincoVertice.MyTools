# Hotkeys and hotkeys.cfg

## Default hotkeys

| Action | Default shortcut | What it does |
|---|---|---|
| `ShowCalculator` | Ctrl+Alt+C | Shows the calculator |
| `ToggleActivity` | Ctrl+Alt+M | Starts or stops the mouse mover |
| `ToggleKeepAwake` | Ctrl+Alt+K | Starts or stops keeping the computer awake, whether the mouse mover is on or not |
| `ToggleAlwaysOnTop` | Ctrl+Alt+Win+T | Keeps the active window on top of the others, or no longer. See [Keeping a window on top](13-window-zones.md#keeping-a-window-on-top). |
| `TransformText` | Ctrl+Alt+X | Transforms the text selected in any program, from a menu at the mouse pointer. See [Text Transforms](17-text-transforms.md). |
| `OpenJsonEditor` | Ctrl+Alt+J | Opens a new JSON editor window. See [JSON Editor](18-json-editor.md). |
| `SnipAndEdit` | Ctrl+Alt+S | Takes a snip, then opens the snip editor |
| `SnipRegion` | Ctrl+Alt+Shift+S | Takes a snip to the clipboard |
| `SnipText` | Ctrl+Alt+T | Takes a snip and copies the text in it, as text |
| `RecordScreen` | Ctrl+Alt+R | Records a video of an area of the screen; again to stop |
| `PickColor` | Ctrl+Alt+P | Copies the color of a pixel you click on the screen, as HEX (Ctrl+click: RGB), and shows it in the Color window |
| `DiagramEditor` | Ctrl+Alt+D | Opens a new diagram editor window |
| `CheckFolder` | none | Pick a folder, check the C# standard |
| `CompareFiles` | none | Opens a new Compare files window. See [Compare Files](15-compare-files.md). |
| `OpenHotkeyEditor` | none | Opens the hotkeys window: every action with its shortcut, to assign one by pressing it or remove it. See [The hotkeys window](#the-hotkeys-window). |
| `ShowKeyboard` | none | Shows a drawn keyboard with your hotkeys on its keys, or what your keyboard layout types. See [Keyboard](21-keyboard.md). |
| `FixFolder` | none | Pick a folder, fix it in place, with the fixers ticked in the tray menu |
| `EditHotkeys` | none | Opens `hotkeys.cfg` in the config editor |
| `EditActivitySettings` | none | Opens `activity.cfg` in the config editor |
| `EditScripts` | none | Opens the first script in the config editor |
| `OpenScriptsFolder` | none | Opens `config\scripts` in Explorer |
| `MoveToZone` | none | Moves the active window to a zone, given after the shortcut: `MoveToZone = Ctrl+Alt+1, 1`. See [Window Zones](13-window-zones.md). |
| `MoveToNextZone` | none | Moves the active window to the next zone |
| `MoveToPreviousZone` | none | Moves the active window to the zone before |
| `EditZones` | none | Opens the window zones editor |
| `BackUpSettings` | none | Saves the `config` folder to a ZIP file you choose. See [Back up or restore settings](10-files-and-updates.md#back-up-or-restore-settings). |
| `RestoreSettings` | none | Restores the settings from a backup, after showing what changes |
| `ShowHelp` | none | Opens this user guide in the help window |
| `ShowMouseSpotlight` | none | Shows the mouse spotlight, as tapping Left Ctrl twice does. See [Mouse Spotlight](14-mouse-spotlight.md). |
| `ShowAppSpotlight` | none | Shows where the active window is, as tapping Right Ctrl twice does. See [Mouse Spotlight](14-mouse-spotlight.md#app-spotlight). |
| each script | none | Runs the script |

Hotkeys work in the same way whichever window is active, including My Tools' own windows. Holding a hotkey down does not repeat it.

## The generated hotkeys.cfg

On a fresh install the app creates this file. Actions without a default shortcut are written as comments.

```
# MyTools hotkeys: one line per hotkey, Action = Shortcut. Changes apply when you save.
# Modifiers: Ctrl, Alt, Shift, Win.
# Keys: A-Z, 0-9, F1-F24, NumPad0-NumPad9, Space, Enter, Esc, Tab, Delete, Insert, Home, End,
#       PageUp, PageDown, Up, Down, Left, Right, PrintScreen, Plus, Minus.
#       Or the character a key types, e.g. Ctrl+Alt+< (adds Shift if it needs it).
# A line starting with # is ignored: remove the # to turn a hotkey on, add it to turn one off.
# A script can get a value after the shortcut (script.argument()), one line per value:
#   PrTemplate = Ctrl+Alt+1, app1
#   PrTemplate = Ctrl+Alt+2, app2

# BackUpSettings = Ctrl+Alt+
# CheckFolder = Ctrl+Alt+
# CompareFiles = Ctrl+Alt+
DiagramEditor = Ctrl+Alt+D
# EditActivitySettings = Ctrl+Alt+
# EditHotkeys = Ctrl+Alt+
# EditScripts = Ctrl+Alt+
# EditZones = Ctrl+Alt+
# FixFolder = Ctrl+Alt+
# GoogleSearch = Ctrl+Alt+
# MoveToNextZone = Ctrl+Alt+
# MoveToPreviousZone = Ctrl+Alt+
# MoveToZone = Ctrl+Alt+
OpenJsonEditor = Ctrl+Alt+J
# OpenScriptsFolder = Ctrl+Alt+
# PasteAsText = Ctrl+Alt+
PickColor = Ctrl+Alt+P
RecordScreen = Ctrl+Alt+R
# RestoreSettings = Ctrl+Alt+
# ShowAppSpotlight = Ctrl+Alt+
ShowCalculator = Ctrl+Alt+C
# ShowHelp = Ctrl+Alt+
# ShowMouseSpotlight = Ctrl+Alt+
SnipAndEdit = Ctrl+Alt+S
SnipRegion = Ctrl+Alt+Shift+S
SnipText = Ctrl+Alt+T
ToggleActivity = Ctrl+Alt+M
ToggleAlwaysOnTop = Ctrl+Alt+Win+T
ToggleKeepAwake = Ctrl+Alt+K
TransformText = Ctrl+Alt+X
```

The file is created only if it does not exist.

## The hotkeys window

Right-click the tray icon and choose **Hotkeys...** to see every action and script in a list, with its shortcut, or **none**, what it does, and its default shortcut. A script with a value after its shortcut (see [Script hotkeys with a value](#script-hotkeys-with-a-value)) has a row for each value. Asking for the window while it's open brings it to the front.

![The hotkeys window with its Actions, Configuration and Scripts lists, each action with its shortcut or none, what it does and its default](images/hotkeys-window.png)

The rows are in three lists, each under a bold title on a colored band that says how many it has and how many of them have a shortcut. Click a title, or select it and press **Enter**, **Space** or **Left**, to collapse its list; again, or **Right**, opens it:

- **Actions**: the tools, such as snipping, the calculator and the window zones.
- **Configuration**: what changes or shows My Tools' own settings: backing up and restoring settings, editing the activity settings, hotkeys, scripts and zones, the hotkeys window itself, the scripts folder, the help and the keyboard window.
- **Scripts**: your scripts from `config\scripts`.

The window opens in Windows' mode for apps, dark or light. The **Dark** or **Light** button at the right of its toolbar switches to the other one; your choice is kept in `config\hotkeyeditor.json`.

- **Assign shortcut...** (or **Enter**, or a double-click on the row): a blue bar says "Press the shortcut for ...". Press the keys together, as you will to use it, for example **Ctrl+Alt+G**. While the window waits, your hotkeys are off, so pressing one that's taken doesn't run its action. **Esc**, or clicking another window, cancels.
  - A shortcut needs Ctrl, Alt, Shift or Win, except F1 to F24 alone. The window says so, and waits for another.
  - A shortcut another action has: the window asks whether to take it from that action, which then has none.
- **Remove shortcut** (or **Delete**): the action has no hotkey from now on. Its line in `hotkeys.cfg` stays, with a `#` before it, so assigning a shortcut again later takes the `#` away.
- **Edit as text...**: opens `hotkeys.cfg` in the config editor, as **Edit hotkeys...** does. The other way, the config editor shows a **Hotkeys window...** button while `hotkeys.cfg` is open.

Every change is saved in `hotkeys.cfg` at once, and applies at once, as when you save the file yourself. The window changes only the action's own line: your comments, the order of the lines and the other lines stay as they were. An action that has no line yet gets one at the end. The window reads the file again whenever it comes to the front, so a change you made in the config editor shows there too.

A shortcut that can't be used, written by hand in the file, is red; point at it to see why.

## How to change a hotkey

The [hotkeys window](#the-hotkeys-window) does it for you. To change the file itself:

![hotkeys.cfg in the config editor: its lines in colors, a shortcut with no key underlined and listed below it, and the action names offered while one is typed](images/config-editor.png)

1. Right-click the tray icon and choose **Edit hotkeys...**.
2. Change a line, or remove the `#` from a commented line and finish the shortcut, for example `GoogleSearch = Ctrl+Alt+G`.
3. Save with **Ctrl+S**.

The change applies about half a second after the file is saved, with no restart. If it does not, choose **Reload hotkeys** from the tray menu. A balloon "Hotkeys reloaded." confirms a clean reload.

The diagram below shows what happens after you change a hotkey.

```mermaid
flowchart TD
    A["Edit hotkeys... in the tray menu"] --> B["Change a line and save with Ctrl+S"]
    B --> C["About half a second later the change applies, no restart"]
    C --> D{"Any problems in the file?"}
    D -->|No| E["Hotkeys work. Balloon: Hotkeys reloaded."]
    D -->|Yes| F["Bad lines are skipped, good lines still work"]
    F --> G["Balloon and Hotkey problems (N)... in the tray menu"]
    B -.->|"Change did not apply"| H["Choose Reload hotkeys in the tray menu"]
    H --> D
```

To turn a hotkey off, put `#` at the start of its line.

## Line format

- One hotkey per line: `Action = Shortcut`.
- The action name is made of letters, digits and `_`. Action names are not case sensitive.
- Blank lines are fine.
- A `#` at the start of a line makes the line a comment. A `#` after the shortcut starts a comment only when it begins the value or follows a space.
- Each action may appear only once, except script actions with different arguments (see below).

## Shortcut syntax

- Join the parts with `+`. Spaces around parts and letter case do not matter.
- **Modifiers:** `Ctrl` (or `Control`), `Alt`, `Shift`, `Win` (or `Windows`).
- **Keys:**
  - letters `A` to `Z` and digits `0` to `9`;
  - `F1` to `F24` and `NumPad0` to `NumPad9`;
  - `Space`, `Enter` (or `Return`), `Esc` (or `Escape`), `Tab`, `Backspace`, `Del` (or `Delete`), `Ins` (or `Insert`), `Home`, `End`, `PageUp` (or `PgUp`), `PageDown` (or `PgDn`), `Up`, `Down`, `Left`, `Right`, `PrintScreen` (or `PrtSc`), `Pause`;
  - `Plus` and `Minus`;
  - a single character as typed by your current keyboard layout, such as `<`. Shift is added if your layout needs it.
- A shortcut needs at least one modifier, except for `F1` to `F24`.
- A modifier key cannot be the main key.
- Use `Plus` for the + key. Typing a bare `+` as the key gives an error.
- `AltGr` can't be part of a shortcut, nor can a character typed with it, such as `@` on a Spanish keyboard: write its key, as `Ctrl+Alt+2`. Windows sees AltGr as Ctrl+Alt, so My Tools tells them apart: where AltGr and the key type a character in your layout, AltGr types it, and Ctrl with the left Alt runs the hotkey. Scripts can still press it with `keyboard.press("AltGr+...")` (see [Scripts](08-scripts.md)).

## Script hotkeys with a value

A script can receive a value typed after the shortcut, separated by a comma. Each line needs its own shortcut:

```
OpenSite = Ctrl+Alt+1, example.com
OpenSite = Ctrl+Alt+2, wikipedia.org
```

The text after the first comma (that is not the shortcut's own key) is trimmed, and its letter case is kept. Only script actions accept a value. For example, `Ctrl+,, app1` means the shortcut `Ctrl+,` with the value `app1`. An empty value after a trailing comma is ignored.

## Hotkey problems

A bad line never blocks the good ones. Each bad line is reported and skipped, and every other line still works. Problems appear in three places:

- a balloon titled "My Tools: some hotkeys are off", listing the first 3 problems, then "...and N more.", then "Tray menu: Hotkey problems, Edit hotkeys.";
- the tray item **Hotkey problems (N)...**, which opens a warning box titled "My Tools: some hotkeys are off" with all problems;
- the problem list at the bottom of the config editor, while you edit.

**Messages.** `<name>` is the action name.

| Message | Meaning |
|---|---|
| `<name>: unknown action. Actions: <list>.` | No action has that name. The message lists the valid ones. |
| `<name>: set more than once; the first line is used.` (when a value was given, ` with <argument>` is added after the name, before the colon) | The same action appears twice. The first line wins, even if it was the invalid one. |
| `<name>: <shortcut> is already used by <other action>.` | Two actions share a shortcut. The later one is skipped. |
| `<name>: <shortcut> is not available. <Windows error text>` | Windows refused the shortcut, usually because another program owns it. Tray list only. |
| `<name>: takes no value after the shortcut (<argument>).` | You gave a value to an action that is not a script. Tray list only. |
| `Line N: '<text>' is not 'Action = Shortcut'.` | The line is not in `Name = Value` form. |
| `<name>: the [" is never closed, so the rest of the file is ignored.` | A value starting with `["` has no closing `"]`. Everything after that line is lost. |
| `Could not use <path>, so the default hotkeys are used: <reason>` | The file could not be read or written, so the built-in defaults are used. Tray list only. |

**Shortcut messages** (shown after `<name>: `):

- `No shortcut.`
- `'<text>' has an empty part; use Plus for the + key.`
- `'<text>' has more than one key.`
- `'<part>' is not a key.`
- `'<text>' has no key, only modifiers.`
- `'<text>' needs a modifier (Ctrl, Alt, Shift or Win).`
- `No key types '<c>' on the current keyboard layout.`
- `'<c>' is typed with AltGr, which a hotkey can't have; write its key instead, e.g. Ctrl+Alt+2.`
- `'<text>' has AltGr, which can't be part of a hotkey: Windows sees it as Ctrl+Alt.`

The app does not retry a shortcut Windows refused. Free the shortcut in the other program, or pick another one, then choose **Reload hotkeys**.

---

← Previous: [Getting Started](01-getting-started.md) | [Contents](README.md) | Next: [Calculator](03-calculator.md) →
