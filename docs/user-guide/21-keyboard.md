# Keyboard

A window with a drawn keyboard, to see two things at a glance: which keys your My Tools hotkeys use, and what your keyboard layout types on each key. Open it from the tray menu, **Keyboard**; asking again while it's open brings it to the front. It has no hotkey at first: to give it one, add a line to `hotkeys.cfg`, as `ShowKeyboard = Ctrl+Alt+Shift+K` (see [Hotkeys](02-hotkeys.md)).

![The Keyboard window with Ctrl and Alt held: the keys of the default hotkeys in green, each with its action](images/keyboard.png)

The keyboard is drawn as yours is: with the key between left Shift and Z, and a tall Enter, when your layout has that key (ISO keyboards, as in Europe and Latin America), or with a wide left Shift and Enter (ANSI, as in the US). The layout's name is on the right of the toolbar. The window reads your layout and `hotkeys.cfg` again each time it comes to the front, and when you switch layouts (Win+Space), so it's never out of date.

Press **F1** in the window to open this page.

## Hotkeys

**Hotkeys**, on the toolbar, shows the My Tools actions on their keys. The **Ctrl**, **Alt**, **Shift** and **Win** buttons choose the keys held with them; at first Ctrl and Alt, as most of the default hotkeys use. Clicking Ctrl, Alt, Shift or Win on the drawn keyboard does the same.

- A **green** key runs an action with the keys held chosen: its name is written on the key, with the value after the shortcut for a script, as `PrTemplate (app1)`.
- A **blue dot** at the top right: the key runs something with other keys held. Click it to see what.
- The modifier keys chosen are **blue**.
- With Ctrl and Alt chosen, a key with an **orange** border types a character with **AltGr** in your layout, as € on E in a Spanish layout. Windows takes Ctrl+Alt as AltGr, so a hotkey there would take that character from your typing. These are the keys to leave alone.

Click a key to see, under the keyboard, every hotkey on it, with the ones of the keys held chosen first, or that the combination is free.

## Characters

**Characters**, on the toolbar, shows what each key types in your layout, as a printed key: what it types alone at the bottom left, with Shift at the top left, with AltGr at the bottom right and with Shift and AltGr at the top right. A letter shows once, as a capital.

A **dead key** is in red: it types nothing itself, but puts its accent on the next letter you type, as ´ then e for é.

Click a key to see, under the keyboard, each character it types with its Unicode number (`U+20AC` for €), which you can select and copy.

---

← Previous: [Regex Tester](20-regex-tester.md) | [Contents](README.md) | Next: [Video Editor](22-video-editor.md) →
