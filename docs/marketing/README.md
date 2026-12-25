# Marketing materials

These materials introduce MyTools to general Windows users, starting with GitHub and release pages.
They describe the current source. Check a release's actual contents before using the copy for that release.

## Ready to use

| Asset | Purpose |
|---|---|
| [Root README](../../README.md) | Download link, first two minutes, complete feature overview, a screenshot tour with one real app window per task, and a gallery of the other windows |
| [Nine tutorials](../user-guide/16-tutorials.md) | Beginner walkthroughs; automatically included in the app's bundled user guide |
| [Tutorial samples](../tutorials/README.md) | Two text files to compare, an editable SVG diagram, and a search script |
| [Release overview](release-overview.md) | Reusable introduction for a release description |
| [Demo storyboard](demo-storyboard.md) | A short screen-recording sequence and small feature-demo ideas |
| [Screenshot files](../user-guide/images) | PNGs to attach to GitHub releases or reuse in announcements |

## The message

**Name:** MyTools. The running application's tray label is **My Tools**.

**One line:** Everyday Windows tools, one shortcut away.

**Short description:** Capture and annotate screenshots, record quick how-tos, compare text, draw diagrams, and
organize your workspace from the Windows system tray. Free, open source, and no installer.

Lead with something a person wants to do. Show the result, give the shortcut, then link to a short tutorial.
Put scripting and code formatting after the everyday tools. Use real examples; avoid claims about speed, memory,
security, or compatibility that have not been measured or verified.

## Prepare a GitHub release description

1. Start with the actual changes in the release. The overview is product context, not a list of newly added features.
2. Use the introduction in [release-overview.md](release-overview.md) and add the release-specific changes below it.
3. Attach the Windows ZIP produced by the existing publishing workflow and include its SHA-256 hash.
4. Drag `snip-editor.png` and either `compare-files.png` or `diagram-editor.png` into GitHub's release-description
   editor. GitHub supplies image URLs; use those rather than a relative path from a release page.
5. Include the download, screenshot-tour, and tutorial links. Check them in Preview before publishing.
6. Recheck the default shortcuts against [the quick reference](../user-guide/12-quick-reference.md).

This folder prepares the content. It does not create tags, push commits, upload assets, or publish releases.

## Regenerate the screenshots

On Windows with the repository's .NET SDK and dependencies available, run from the repository root:

```powershell
.\scripts\Capture-Marketing.ps1
```

The helper builds into `artifacts/marketing-capture`, opens the real application forms with sample data, and saves
fifty-eight window-only PNGs in `docs/user-guide/images`, which the guide's pages and the app's help window show. It also
regenerates `docs/tutorials/samples/weekend-plan.svg`, the editable diagram shown in the capture. It briefly shows each demo window while Windows paints it, then disposes it.

To retake only some while working on them, name them without `.png`:

```powershell
.\scripts\Capture-Marketing.ps1 -Only file-explorer,file-explorer-dark
```

The capture does not start the tray application, register global shortcuts, capture desktop pixels, read the clipboard,
run scripts, write user configuration, or install fonts. It captures each demo window using Windows' `PrintWindow`,
with the form's own rendering as a fallback. No screenshots are AI-generated.

Run the helper from a normal, unlocked desktop session. Inspect every image after regenerating it: text must be
readable, tools must match the app, and all visible content must remain sample data. Windows theme and DPI settings
can affect the captures. The fixture uses 100% logical scaling for consistent dimensions.

The sample-data capture is separate from demonstrating real interactions. Use the storyboard for recording actual
hotkeys, dragging, OCR, and the recording bar.

## How many pictures

Images speak more than words: a reader decides in seconds whether a tool is for them. Aim for:

- **Each guide page about a window:** a screenshot under its first paragraph, and one for each part a reader would
  look for, such as a panel, a list that opens while typing, a menu of choices, or the dark look.
- **Each tutorial:** a picture of what "You should see" describes, under that line.
- **The README:** a picture in each tour section, at most two, and a gallery (an HTML table, two to a row, each
  image linking its guide page) for the windows that have no tour section.
- **What a screenshot can't show:** overlays that follow other programs (spotlights, window zones while dragging),
  the tray menu, and what happens in other programs (text transforms, hotstrings typed, OCR, recordings). These go
  in the [storyboard](demo-storyboard.md) as recordings to make.

To see where pictures are missing, count them per page from the repository root:

```bash
for f in docs/user-guide/[0-9]*.md; do printf "%s %s\n" "$(grep -c '!\[' "$f")" "$f"; done | sort -n
```

## How a capture stays on sample data

- Fill a form through its presenter where it has one, so it looks as the app makes it. Give the presenter stores
  that keep settings in memory (a small class in `Program.cs`), never the app's own, which write to `config`. The
  snip editor is the exception: its presenter copies the snip to the clipboard, so the fixture calls the form's
  view methods as the presenter would (`SnipEditor`).
- Show an overlay that covers the screen (a snip's selection, the color picker's magnifier, the recording frame) over
  the sample screen the fixture draws (`SampleScreen`), never over a capture of the desktop.
- A menu or drop-down list is a window of its own: open it in `Capture`'s `shown` step, and `Capture` draws it over
  the form.
- Choose light colors for windows that follow Windows' dark mode (`ShowTheme(false)`, or the settings store's
  `IsDark`), so the pictures match on any computer. Show dark colors only in a picture meant to show them.
- Write anything that depends on the computer into the fixture, such as the keyboard layout (a US layout) or the
  date for time-zone offsets, so the pictures come out the same everywhere.
- Give the file explorer a disk held in memory (`SampleDisk`), and leave out the menu commands of programs a computer
  may have or not (Code, Git Bash, 7-Zip, WinMerge). Choose file types whose names and icons rarely come from an
  installed program: `.png`, `.md`, `.json`, `.zip`.
- Use the weekend-trip theme of the other samples. No real names, paths, email addresses, or accounts.

## Keep the assets current

- When shortcuts change, update the README, tutorial, reference table, and demo captions together.
- When a screen changes, regenerate and visually check its screenshot.
- Keep examples free of real filenames, email addresses, private documents, and account details.
- Link feature claims to a user-guide chapter. Do not present planned features as available.
- Keep the README's opening focused, followed by its visual feature tour. Put detailed reference material in the guide.
- Review the README as a whole whenever the material is updated, as a first-time visitor reads it: the opening and its
  picture, the first two minutes, the task table, the tour, the gallery, and the links. Cut what repeats; keep each
  tour section to what a person can do, its shortcut, a picture, and its links.
