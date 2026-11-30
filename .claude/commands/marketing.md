---
description: Brings the marketing material up to date with the app - the main README reviewed as a whole, screenshots for every window and tutorial, release overview, demo storyboard - so people can see what MyTools does without installing it.
argument-hint: "[feature to focus on, e.g. JSON editor]"
---

Update MyTools' marketing material to match the current source. Focus: `$ARGUMENTS` (everything when empty).
Follow the rules in `docs/marketing/README.md`; they win over anything here. Don't commit or push: the user does.

## 1. Find what's missing

- The baseline: the last commit that touched the material,
  `git log -1 --format=%h -- docs/marketing README.md docs/user-guide/images scripts/MarketingCapture`.
- What users got since: `git log <baseline>..HEAD --oneline`, and for `common` the range from
  `git diff <baseline> HEAD -- common`, then `git -C common log <old>..<new> --oneline`. Read a commit's diff when
  its message doesn't say what a user sees. Leave out refactors, tests and fixes nobody would notice.
- What the material shows: the main `README.md` (all of it: opening, first two minutes, "What would you like to do?",
  the tour, the gallery, "Make it your own"), `docs/marketing/release-overview.md`, `docs/marketing/demo-storyboard.md`,
  the table in `docs/marketing/README.md`, `docs/user-guide/16-tutorials.md`, and the screenshots in
  `docs/user-guide/images` with the methods of `scripts/MarketingCapture/Program.cs` that make them.
- Where pictures are missing: count them per guide page, with the command in `docs/marketing/README.md` ("How many
  pictures"), and compare with its aims. A page about a window with none, a part of a window people look for (a panel,
  suggestions, a menu, the dark look) with none, or a tutorial whose result has none, is a gap; so is a window with no
  tour section and no place in the README's gallery.
- Make a list: features with no mention, mentions that are now wrong (names, menus, shortcuts), and the picture gaps,
  each as a screenshot to take or, when a screenshot can't show it, a recording for the storyboard. Tell the user the
  list in a few lines before changing much.

## 2. Screenshots

- Take every screenshot the list asks for, not only one per feature: a window's other parts, its suggestions while
  typing, its dark look, a tutorial's result.
- A new one is a method in `scripts/MarketingCapture/Program.cs`, as the others: the real form, with its presenter
  when it has one, filled with **sample data** (the weekend-trip theme of the others; never real names, paths,
  emails or accounts), passed to `Capture(form, "name", size)`. Never start the tray app, register hotkeys, read the
  clipboard, capture the desktop or write the user's config. Follow "How a capture stays on sample data" in
  `docs/marketing/README.md`: settings stores in memory, light colors unless the picture is about dark, and nothing
  that depends on the computer (keyboard layout, the date for time zones).
- Run `.\scripts\Capture-Marketing.ps1` from the repository root (PowerShell). It builds into
  `artifacts/marketing-capture`, so it doesn't touch a MyTools the user is running or debugging, and shows each window
  for a moment. If it can't run (no desktop session), say so and leave the images as they are.
- Look at **every** image it wrote (Read the PNG): text readable, tools as the app has them, only sample data, nothing
  cut off. Fix the fixture and run it again rather than describing a bad image as good.
- Put a new screenshot where people meet the feature:
  - In its user-guide page, under the first paragraph, or under the first paragraph of the section about the part it
    shows: `![description](images/name.png)`, with a blank line before and after, or Markdown joins it to the text or
    table above. The app's help window shows it.
  - Under a tutorial's "You should see" line, when it shows that result.
  - In the README: in its tour section (`![description](docs/user-guide/images/name.png)`), or else in the gallery
    under "More to see", with a short caption and a link to its guide page.
  - Descriptions say what's in the picture, for someone who can't see it.

## 3. Words

- README: the lists and the tour cover what users can do now, each with its shortcut or tray item and a link to its
  guide page. Lead with everyday tasks; scripts and code tools come after.
- Then read the whole README again, top to bottom, as a first-time visitor: does the opening say what MyTools is in a
  line or two, with its picture? Do the first two minutes still work as written? Does each tour section say what a
  person can do, its shortcut, show a picture, and link its tutorial or guide? Improve what doesn't: cut repetition
  and long lists of options, fix wording that has drifted from the app, keep sentences short. Keep its structure
  unless something in it no longer serves; say what you changed and why.
- Tutorials (`16-tutorials.md`): each still works as written with the app as it is now, step by step.
- `release-overview.md`: the "Try these first" list still names the most useful things, with shortcuts that exist.
- `demo-storyboard.md`: a small demo for each new feature worth a recording, linking its guide page.
- `docs/marketing/README.md`: its table and the number of screenshots match the files.
- Shortcuts: check each one against the action's `DefaultShortcut` and `docs/user-guide/12-quick-reference.md`. Claim
  only what the code does; no speed, size, security or compatibility claims nobody measured.

## 4. Check

Visual Studio may be running the app and locking `bin`, so build the tests elsewhere:
`dotnet build src/CincoVertice.MyTools.Ui.Tests --artifacts-path <scratchpad>/art`, then run that exe with
`-class "*MarkdownParserTests"`. It checks that every link of the guide goes to a page and heading, and every image
is a file. Check the README's links and images by hand, the gallery's `src` and `href` too: each `docs/...` path
exists. Count the pictures per page again and compare with the count before.

## 5. Reply

- What changed, by file, in a few lines; the screenshots added or retaken, each as a link to the PNG; the pictures per
  page before and after, for the pages that changed.
- What you couldn't do (an image you couldn't capture, a feature that needs a recording rather than a picture).
- A commit message.
