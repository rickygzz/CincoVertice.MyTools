# Files and Updates

## Files the App Creates

Everything below is in the `config` folder next to the exe unless noted.

| File | When it is created | Purpose |
|---|---|---|
| `hotkeys.cfg` | On startup, if missing | Your hotkeys |
| `scripts\GoogleSearch.mts`, `scripts\PasteAsText.mts` | On startup, if the `scripts` folder is missing | Example scripts |
| `activity.cfg` | The first time you turn the mouse mover on, or open it in the config editor | Mouse mover settings |
| `startup.cfg` | The first time Windows starts My Tools, or you open the config editor | Actions to run when Windows starts My Tools (see [Startup actions](01-getting-started.md#startup-actions)) |
| `hotstrings.cfg` | When My Tools starts | Names replaced by texts as you type (see [Hotstrings](19-hotstrings.md)) |
| `zones.cfg` | The first time you show the zones, or open it in the config editor | Window zones (see [Window Zones](13-window-zones.md)) |
| `recording.cfg` | The first time you record the screen, or open the config editor | Screen recording settings (see [recording.cfg](04-snipping.md#recordingcfg)) |
| `global.vars` | The first time a script uses `global.set` | Values scripts keep between runs |
| `snipeditor.json` | After the first snip editor setting change | Snip editor tool choices and options, and the folder and file type saved to last |
| `snipping.json` | After the first snip | The area snipped last, which a snip starts at with **Adjust the area before snipping** on |
| `diagrameditor.json` | After diagram editor settings are saved | Diagram editor choices and window size, and whether its panels are shown |
| `defaults\diagrameditor.json` next to the exe, not in `config` | Comes with the app | The diagram editor's settings for someone who has none yet, and what **View > Reset settings to default...** goes back to. An update replaces it; your own settings in `config` stay |
| `images\` | When you first insert an image in the diagram editor | The images inserted, to insert again from its images panel, and `recent.json`, which were used last. You can add SVG files and folders of your own (see [Diagram Editor](05-diagram-editor.md#working-with-shapes)) |
| `library\` next to the exe, not in `config` | Comes with the app | The diagram editor's shape libraries: flowchart, network, cloud and UML shapes. An update replaces them, so put images of your own in `config\images` instead |
| `recovery\` | While a diagram editor window has changes that aren't saved | A copy of each window's unsaved diagram, deleted once it's saved or you choose not to save it; offered back the next time the diagram editor opens (see [Getting unsaved changes back](05-diagram-editor.md#getting-unsaved-changes-back)) |
| `calculator.json` | Each time you enter a line in the calculator | The last 200 lines entered, which **Up** brings back after a restart too, and the history (**Ctrl+H**) of the last 200 operations with their results. Delete it to forget them |
| `jsoneditor.json` | When you click **Dark**, **Light** or **Tree** in the JSON editor | Whether the JSON editor is dark or light, and shows its tree (see [Dark or light](18-json-editor.md#dark-or-light)) |
| `configeditor.json` | When you click **Dark** or **Light** in the config editor | Whether the config editor is dark or light (see [Config editor](07-config-editor.md)) |
| `hotkeyeditor.json` | When you click **Dark** or **Light** in the hotkeys window | Whether the hotkeys window is dark or light (see [The hotkeys window](02-hotkeys.md#the-hotkeys-window)) |
| `regextester.json` | When you change anything in the regex tester | The pattern, options, text and replacement the next regex tester starts with (see [Regex Tester](20-regex-tester.md)) |
| `help.json` | When the help window closes | Where the help window was, the page it showed last, and dark or light if you chose one with its button |
| `notes.json` | When the notes window closes, or a note is opened, closed or renamed | Which notes are open in the notes window, where you were writing in each, and its size. The notes themselves are in the `notes` folder next to the exe (see [Notes](23-notes.md)) |
| `fixers.json` | When you change a choice under **Fix folder for standard** | The fixers that **Fix a folder...** doesn't run, and the line ending and encoding it gives the files |
| `updates.json` | The first time you click **Check for updates at start** | Whether to look for a newer version at start |
| `keepawake.json` | The first time you turn keep awake on or off | Whether keep awake is on, so it's on again when My Tools starts (see [Keeping the computer awake](06-mouse-mover.md#keeping-the-computer-awake)) |
| `backups\` next to the exe, not in `config` | Each time you restore settings | Your settings as they were before each of the last 10 restores (see [Back up or restore settings](#back-up-or-restore-settings)) |
| `%LocalAppData%\Microsoft\Windows\Fonts\Roboto.ttf` and a Fonts registry entry | The first time the diagram editor opens, if Roboto is not installed | Lets other programs show saved diagrams in the right font |
| Startup entries in the Windows registry | When you turn **Start with Windows** on | Starts the app when you sign in |

The `scripts` folder is recreated with the example if it is missing when the app next lists scripts. Deleting it while the app runs and then using **Open scripts folder** creates an empty folder.

The app writes no log files and keeps no diagnostic files for support. It goes on the internet only to look for a newer version: when you choose **Check for updates...**, and at start if **Check for updates at start** is checked. It then asks GitHub for the latest release and sends nothing about you or your files. Scripts can also open web addresses (the example script `GoogleSearch` does).

### Back up or restore settings

Choose **Back up or restore settings** from the tray menu, then **Back up settings...** to save the `config` folder to a ZIP file you choose. Keep the backup outside the My Tools folder if it must survive moving or deleting that folder. It holds your scripts, global values and calculator lines, so keep it as private as they are.

To restore, choose **Restore settings from a backup...** and pick the ZIP file. Nothing changes yet: a window lists each file the restore writes, **Replaced** or **Added**, and each file your settings have that the backup doesn't. Files that are the same are left alone and not listed. Select a text file and choose **Compare** (or double-click it) to see your version and the backup's side by side; pictures and files over 64 MB can't be compared.

![The restore window: three settings files to be replaced, a script to be added, and an image that is kept since the backup doesn't have it](images/settings-restore.png)

Files the backup doesn't have, such as diagram recovery copies or images added since, are kept unless you tick **Also delete the files the backup doesn't have**. When you choose **Restore**, My Tools first saves your settings as they are to a ZIP in the `backups` folder next to the exe (`settings-before-restore-` and the date and time; the last 10 are kept), then writes each file whole. To undo a restore, restore that ZIP the same way.

Close My Tools' other windows before restoring, and exit and reopen My Tools after: an open window, such as the calculator, may write its settings from before over the restored ones. `BackUpSettings` and `RestoreSettings` can also be bound to hotkeys. The backup covers the files in `config`, not Windows registry settings such as **Start with Windows**, nor the installed Roboto font.

If the folder holding the exe is protected, the `config` folder cannot be written. Hotkeys and activity settings then use their defaults and report `Could not use <path>, so the default ... used`, the JSON settings do not save, and `global.set` fails with a script error.

---

## Updating and Uninstalling

### Updating

**Which version you have.** Every My Tools window shows it at the end of its title, as in "Snip editor - v0.0.14". The tray menu's **About My Tools...** shows it too, and Windows shows it in the exe's file properties, on the **Details** tab.

**Is there a newer one.** Choose **Check for updates...** from the tray menu. The app asks GitHub for the latest release and says one of:

- A newer version is out. Click **Yes** to open its release page in your browser and download the zip from there.
- You have the latest version.
- It could not check, with the reason, for example when there is no network or GitHub does not answer.

Drafts and pre-releases are never offered.

To have it look on its own, check **Check for updates at start**. A minute after the app starts, it looks once. It shows a notification only when a newer version is out; it stays silent when you have the latest, or when it could not check. The setting is off at first and is kept in `config\updates.json`.

The app never downloads or installs anything itself, and there is no setting migration. To update:

1. Choose **Exit** from the tray menu.
2. Replace the exe and the `licenses` and `docs` folders with the new ones in the same folder.
3. Start the new exe.

The new version reads your existing `config` folder. Because the config files are read with the current rules, a line that the new version rejects appears as a problem. The JSON settings files are tolerant: a missing or unreadable one simply means defaults.

If you keep **Start with Windows** on and put the exe in the same place, nothing more is needed. If the exe is at a new path, click **Start with Windows** once (see [Start with Windows](01-getting-started.md#start-with-windows)).

### Uninstalling

There is no uninstaller. To remove My Tools:

1. Right-click the tray icon. If **Start with Windows** is checked, click it to turn it off. This removes the startup entries. **Exit** alone does not.
2. Choose **Exit**.
3. Delete the folder that holds the exe, including its `config` folder.

**Leftovers.** The app may leave these behind, and nothing removes them for you:

- The startup entries in the Windows registry, if you exited without turning **Start with Windows** off. The entry is the value `MyTools`, under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run`.
- The Roboto font file `%LocalAppData%\Microsoft\Windows\Fonts\Roboto.ttf` and the registry value `Roboto (TrueType)` under `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts`. They are created when the diagram editor first opens, if Roboto was not installed. Leaving them is harmless.

---

← Previous: [Code Review: Check and Fix a Folder](09-code-review.md) | [Contents](README.md) | Next: [Troubleshooting](11-troubleshooting.md) →
