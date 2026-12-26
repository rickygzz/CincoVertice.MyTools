# Regex Tester

A window to write a regular expression and see at once what it matches in a text of yours: each match colored, its groups in their own colors, a list of the matches and groups, and the text with a replacement. Open it from the tray menu, **Regex tester**; each time opens another window. It has no hotkey at first: to give it one, add a line to `hotkeys.cfg`, as `OpenRegexTester = Ctrl+Alt+Shift+X` (see [Hotkeys](02-hotkeys.md)).

![The regex tester matching the times in a sample plan: each match and its hour and minute groups colored, and listed on the right](images/regex-tester.png)

## The window

- **Pattern**, at the top: the regular expression, as .NET writes them, the same as scripts' `text.match` and `text.regexreplace` take, but with each backslash written once: `\d+`, not `"\\d+"`.
- Under it, three options:
  - **Ignore case**: letters match in either case.
  - **^ and $ at each line**: `^` and `$` match at the start and end of each line, not only of the whole text.
  - **. matches new lines too**: `.` matches any character, a new line included.
- **Check for VS Code**, beside them: tells whether the pattern works in Visual Studio Code too (see [Patterns for VS Code](#patterns-for-vs-code)).
- **Replace with**, under the options: what each match becomes. `$1` is group 1, `${name}` a named group, `$0` the whole match, and `$$` a `$`.
- The **copy icon** beside the pattern, and the one beside the replacement, copy what that box has, as written, to paste into another program.
- **Text to try it on**, on the left: paste or type a sample. Each match is colored yellow, the next one orange, and so on, so two matches side by side are told apart. Each group has a color of its own over its match: group 1 blue, group 2 green, group 3 pink, group 4 lavender, group 5 teal, then blue again.
- **Matches**, a tab on the right: a row per match, `Match 1`, `Match 2`..., with what it matched and where, then a row per group under it, gray, by its number or its name. A new line in a value shows as `↵` and a tab as `→`. Choose a row to select that part of the text and scroll to it.
- **Result**, the tab beside it: the whole text with every match replaced, beside your text and as tall. What each match became is colored yellow or orange, as its match is. **Copy result** copies all of it. Writing a replacement shows this tab, and emptying it goes back to **Matches**.
- **In words**, the third tab: the pattern and the replacement told in plain English (see [In words](#in-words)).
- **Quick reference**, the last tab: the parts of a pattern and what each means (see [Quick reference](#quick-reference)).
- The status bar says how many matches there are, or why the pattern can't run. With no match, **In words** says why (see [When it finds nothing](#when-it-finds-nothing)).

Each tab shows its number: **Ctrl+1** to **Ctrl+4** choose it, and what you were typing keeps the caret, so you can look at a tab and go on.

Drag the divider between the text and the tabs to give either more room.

![The Result tab beside the sample plan: each time rewritten with an h, as 09h00, and colored](images/regex-tester-result.png)

Everything is run again once you pause typing, a quarter of a second after the last key.

## In words

The **In words** tab reads the pattern and the replacement back to you, a line per part, and follows as you type.

![The In words tab telling a pattern for dates: the edge of a word, the day as 1 or 2 digits, May or June, and an optional time](images/regex-tester-words.png)

- Each line has the part as you wrote it, then what it means: `\d{1,2}` is *1 or 2 digits*. A space at its start or end shows as `␣`.
- The steps are numbered, in the order they're matched. What's inside a group is under it, as 3.1 and 3.2 inside step 3, or beside it when it's one simple thing. A group says how the replacement can use it, as *kept as $1*.
- Under the pattern comes the replacement, numbered from 1 again: `$1` is *what group 1 matched*.
- **Click a line** to select that part in the pattern, or in the replacement, ready to change.
- It follows the options: `^` is *the start of the text*, or *the start of a line* with **^ and $ at each line** ticked.

It says what each part matches, not what the whole pattern is for. Once you choose this tab it stays: writing a replacement doesn't switch to **Result**.

### When it finds nothing

When the status bar says **No match**, the **In words** tab (**Ctrl+3**) starts with why:

![The In words tab telling why a pattern finds nothing: the hour of a departure is found on line 2, but the h after it isn't, since the text goes on with a colon](images/regex-tester-why.png)

- **A small change that makes it match**, when there is one: an option to tick, a space left at the pattern's end, `\n` instead of `\r\n`, or a text whose `(`, `.` or `$` need a `\`.
- **How far it gets**, when there is none: the part of the pattern that is found and the first place it is, then the part that isn't right after it and what the text has there instead. The step number is the one in the list below. With choices (`cat|dog`), each of the first five is told.

When the pattern has a **mistake**, as a `(` never closed, the tab shows the part with it and what to write instead. Click a line to select that part.

## Patterns for VS Code

Visual Studio Code reads patterns by other rules than .NET, so one that works here may be refused there. Tick **Check for VS Code** and the status bar says whether yours works there, both in the search in all files and in the find in one file. When it doesn't, the **In words** tab (**Ctrl+3**) starts with why: a line per part, with what to write instead. Click a line to select that part.

![Check for VS Code ticked: the In words tab says VS Code can't use the pattern, with a look behind that needs a limit and a backslash that isn't needed, each with what to write](images/regex-tester-vscode.png)

What it finds most often:

| Part | In VS Code |
|---|---|
| `(?<=name:\s*)` | its search needs a limit to what comes before: `(?<=name:\s{0,20})` |
| `\-`, `\"`, `\#` | a backslash that isn't needed is refused: write `-`, `"`, `#` |
| `{`, `}` or `]` as text | needs a backslash: `\{` |
| `(?i)` at the start | the **Aa** button of its search does it |
| `\A`, `\Z`, `(?>…)`, `(?#…)` | it doesn't have them |
| `${name}` in the replacement | only text: write the group's number, as `$1` |
| `$1` with named groups before it | may be another group: VS Code counts named groups in order with the rest, .NET after them |
| `\n` in the replacement | a line break there, two characters here |

It also says when a pattern runs there but does something else, as `^`, which is the start of any line there. The check knows the rules, but doesn't run VS Code: a new version may change them. VS Code ignores case unless its **Aa** button is on.

## Quick reference

The **Quick reference** tab, the last one on the right, lists the parts of a pattern and what each means. **Basics** has the ones used most (`.`, `\d`, `\w`, `\s`, `[abc]`, `^` and `$`, `*` `+` `?`, `{n,m}`, groups and `a|b`); **More** has their opposites, ranges, word boundaries, escaping, lazy counts, named groups and back references, lookarounds, and `$1`, `${name}` and `$0` for the replacement. Point at a row to read the whole of a description that is cut. As with **In words**, writing a replacement leaves this tab shown.

![The Quick reference tab beside the sample plan: the basic parts of a pattern, then more, each with its meaning](images/regex-tester-reference.png)

## Examples

**Examples**, beside **Add**, has ready-made patterns to use as they are or start from; pointing at one says what it matches. Choosing one writes its pattern, its options and, for some, a replacement, and runs it on your text. If the text box is empty, the example's own sample goes in too, so you see it work, including what it doesn't match.

| Submenu | Examples |
|---|---|
| Contacts and the web | email address, web address (URL), phone number |
| Dates, times and numbers | date year first (`2026-11-26`, replaced as `26/11/2026`), date day first (`21/09/2015`), time (`17:30`, `23:59:59`), number, amount of money (`$3,332,000.00`, replaced by the digits), percentage |
| Codes | IP address, GUID, color (`#fff`, `#1E90FF`), HTML tag with its content |
| Text and lines | repeated word (`is is`, replaced by one), text in quotes, `name = value` lines (as the app's config files), spaces at the end of lines, blank lines, a line starting with ERROR or WARNING |

Most of them name their groups, so the matches list shows what each part is (`year`, `amount`, `name`...), and the replacement shows how to use them.

## Building a pattern with Add

You don't need to know the syntax to start: **Add**, beside the pattern, writes a part of one for you. Each line of its menu shows what it writes, and pointing at it says what it matches.

- If part of the pattern is selected, the new part goes **around it**: select `error`, choose **Line containing…**, and the pattern becomes `^.*error.*$`.
- If nothing is selected, the part is written at the caret with a placeholder, as `text`, selected: type over it.

At the top of the menu:

| Choice | Writes | Matches |
|---|---|---|
| Starts with… | `^text` | the text, or a line, starting with it |
| Ends with… | `text$` | the text, or a line, ending with it |
| Is exactly… | `^text$` | a whole text, or line, that is just it |
| Line containing… | `^.*text.*$` | each whole line that has it; ticks **^ and $ at each line** |
| Line not containing… | `^(?!.*text).*$` | each whole line that doesn't; ticks it too |
| Whole word… | `\bword\b` | it, but not inside a longer word |
| Text selected in the sample | the text, escaped | exactly the text you selected on the left: `.`, `(`, `$` and the like get a backslash, so they stand for themselves |

**Starts with**, **Ends with** and **Is exactly** go by the whole text, or by each line once **^ and $ at each line** is ticked.

What you type over a placeholder is a pattern too: in `a.b` the `.` is any character. To match a text exactly as it is, select it in the sample and choose **Text selected in the sample**.

The submenus have the smaller parts:

- **Characters**: a digit `\d`, a letter `\p{L}` (accented ones too), a letter, digit or `_` `\w`, a space `\s`, any character `.`, their opposites, and one of (or none of) a set of characters, as `[abc]` or `[a-z]`.
- **How many times**: one or more `+`, zero or more `*`, optional `?`, exactly `{3}`, between `{2,5}`, at least `{2,}`. These go after what's before the caret, or after the part selected; a selected part longer than one character gets a group around it first, so `ab` becomes `(?:ab)+`, the whole of it repeated, not only the `b`. The number is selected, to type over.
- **Groups and choices**: a group `(…)` (`$1` in the replacement), a named group `(?<name>…)` (`${name}`), and either…or `(?:this|other)`.
- **Before or after**: followed by, not followed by, preceded by, not preceded by. These check what's around a match without making it part of it: `\d+(?= kg)` matches `12` in `12 kg`.
- **Edges**: the start `^` and end `$` of the text (or of each line), and the edge of a word `\b`.

## Things to know

- Positions in the list count from 0, as .NET does: `at 5, 3 long` is the 6th to 8th characters.
- Named groups are numbered after the unnamed ones, as .NET does: in `(?<first>\w+) (\w+)`, group 1 is the second word and `first` is group 2.
- A group that took no part in a match, as an optional `(x)?`, shows `(took no part)`.
- At most 1000 matches are shown; the status bar says when there are more.
- A pattern that takes more than a second on the text is stopped, with a message: a part that repeats inside another part that repeats, as `(a+)+`, can try without end on a text that almost matches.
- Other programs have their own rules, so a pattern that works here may not run there. For Visual Studio Code, tick **Check for VS Code**.
- The text keeps its own undo: **Ctrl+Z** and **Ctrl+Y** undo and redo what you typed, never the colors.
- The pattern, the options, the text and the replacement are kept, in `config\regextester.json`, so the next window starts with them, even after a restart. So are the window's size and where its divider is, as soon as you change them.

---

← Previous: [Hotstrings](19-hotstrings.md) | [Contents](README.md)
