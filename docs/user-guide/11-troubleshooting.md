# Troubleshooting

| Problem | What to try |
|---|---|
| **No tray icon after starting** | The icon is created visible. Look in the hidden icons area of the taskbar. If another copy is already running, the new one exits silently. |
| **Starting the app again does nothing** | Only one copy runs. The second start exits silently. Any other program with the same process name also blocks the start. |
| **A hotkey does nothing** | Look for the balloon "My Tools: some hotkeys are off", or click **Hotkey problems (N)...** in the tray menu. Check that the line in `hotkeys.cfg` is not a comment, and that you saved the file. If the file changes did not apply, choose **Reload hotkeys**. |
| **`... is not available. <Windows error text>`** | Another program already owns that shortcut. Change it in `hotkeys.cfg` or in the other program, then choose **Reload hotkeys**. Hotkeys are not retried automatically. |
| **A hotkey with a character such as @ or € is refused** | The message reads `'<c>' is typed with AltGr, which a hotkey can't have; write its key instead, e.g. Ctrl+Alt+2.` Write the character's key instead of the character, as `Ctrl+Alt+2`, or pick another key. |
| **AltGr and a key types a character instead of running the hotkey** | Windows sees AltGr as Ctrl+Alt, so where your layout types a character with AltGr, as @ on 2 in a Spanish one, My Tools lets AltGr type it. Press Ctrl with the left Alt to run the hotkey. If nothing is typed, the program in front runs as administrator and takes no keys from My Tools. |
| **A script types the wrong characters, or none** | `keyboard.type` sends each character as itself, so the keyboard layout doesn't matter. If a program still gets nothing, it reads only real keys, as some games and remote desktop or virtual machine windows do: use `clipboard.paste(text)` instead. If `keyboard.press` types the wrong character, that key types something else on the window's layout; use `keyboard.type` to write characters. |
| **Only some hotkeys work** | A bad line is skipped; the rest still work. Open **Edit hotkeys...** and read the problem list at the bottom. |
| **Everything after one line in hotkeys.cfg is ignored** | A value starting with `["` was never closed with `"]`. Fix or remove that line. |
| **Settings do not save, or "Could not use <path>..." appears** | The `config` folder is not writable. Move the app to a folder you can write to. |
| **The mouse mover seems not to react to my moves** | It notices only moves that change both the horizontal and vertical position between checks. See [Mouse Mover](06-mouse-mover.md#mouse-mover-and-keep-awake). |
| **I changed activity.cfg but nothing changed** | Edits apply the next time you turn the mover on. Turn it off and on with Ctrl+Alt+M. |
| **My startup actions did not run** | They run only when Windows starts My Tools at sign-in, with **Start with Windows** on; starting it yourself does not run them. A line that could not be used was shown in a notification titled "My Tools: some startup actions are off", and is squiggled in `startup.cfg` in the config editor. |
| **Did I leave the mouse mover on?** | The tray icon is red while it is on. The tray icon's tooltip, and the ticks in the tray menu, also say whether the computer is kept awake. |
| **My clipboard content disappeared after a snip** | `SnipAndEdit` and `SnipRegion` replace the clipboard with the snip. The snip editor does so again after every change. |
| **Copy text or Ctrl+Alt+T says Windows can't read text in my languages** | Add a language with its **Optical character recognition** feature in **Settings > Time & language > Language & region**. See [Copying the text in a snip](04-snipping.md#copying-the-text-in-a-snip). |
| **The copied text has mistakes** | Small text is hard to read. Zoom in on it before you snip it. |
| **Shift+drag shows no zones** | Press Shift, or right-click, once you've started dragging by the title bar; a press while they show hides them again. A window being resized shows none. For a program run as administrator, My Tools must run as administrator too. |
| **A window sticks out of its zone** | The program has a minimum size larger than the zone. Use fewer, larger zones in `zones.cfg`. |
| **The snip editor ignores my keys** | While you are typing a text, keys belong to the text. Press Esc or Enter to end it. |
| **A script does nothing or shows an error** | The error box is titled `My Tools: <Action>` and gives file, line and column. Scripts are only checked when they run, so open the script in the config editor to see its first syntax error. |
| **A script is stuck waiting** | There is no cancel command. Press Cancel in its dialog, or choose **Exit** from the tray menu. |
| **A diagram will not open** | Only SVG files saved by the diagram editor can be opened. |
| **The Code Review window is empty and titled "CodeReviewForm"** | That is **File > Code review** in the main window, which starts nothing. Use **Check folder for standard...** or **Fix folder for standard > Fix a folder...** from the tray menu. |
| **A folder fix changed files I did not want changed** | Fix has no undo. Restore your files from your commit or backup. |
| **The app shows "Application error"** | An unexpected error occurred. The box shows the error text, or "Unknown error." Note the text if you need to ask for help. |

The app writes no log files, so when asking for help include a screenshot of the message you see.

---

← Previous: [Files and Updates](10-files-and-updates.md) | [Contents](README.md) | Next: [Quick Reference: Default Shortcuts](12-quick-reference.md) →
