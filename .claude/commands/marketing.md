---
description: Brings the marketing material up to date with the app - screenshots, README tour, release overview, demo storyboard - so people can see what MyTools does without installing it.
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
- What the material shows: the README (its "What would you like to do?" list and "See it in action" tour),
  `docs/marketing/release-overview.md`, `docs/marketing/demo-storyboard.md`, the table in `docs/marketing/README.md`,
  `docs/user-guide/16-tutorials.md`, and the screenshots in `docs/user-guide/images` with the methods of
  `scripts/MarketingCapture/Program.cs` that make them.
- Make a list: features with no mention, mentions that are now wrong (names, menus, shortcuts), and windows a
  screenshot would show better than words, but have none. Tell the user the list in a few lines before changing much.

## 2. Screenshots

- A new one is a method in `scripts/MarketingCapture/Program.cs`, as the others: the real form, with its presenter
  when it has one, filled with **sample data** (the weekend-trip theme of the others; never real names, paths,
  emails or accounts), passed to `Capture(form, "name", size)`. Never start the tray app, register hotkeys, read the
  clipboard, capture the desktop or write the user's config. Keep it to windows that show a feature at a glance.
- Run `.\scripts\Capture-Marketing.ps1` from the repository root (PowerShell). It builds into
  `artifacts/marketing-capture`, so it doesn't touch a MyTools the user is running or debugging, and shows each window
  for a moment. If it can't run (no desktop session), say so and leave the images as they are.
- Look at **every** image it wrote (Read the PNG): text readable, tools as the app has them, only sample data, nothing
  cut off. Fix the fixture and run it again rather than describing a bad image as good.
- Put a new screenshot where people meet the feature:
  - In its user-guide page, under the first paragraph: `![description](images/name.png)`. The app's help window
    shows it.
  - In the README's tour: `![description](docs/user-guide/images/name.png)`.
  - Descriptions say what's in the picture, for someone who can't see it.

## 3. Words

- README: the lists and the tour cover what users can do now, each with its shortcut or tray item and a link to its
  guide page. Lead with everyday tasks; scripts and code tools come after.
- `release-overview.md`: the "Try these first" list still names the most useful things, with shortcuts that exist.
- `demo-storyboard.md`: a small demo for each new feature worth a recording, linking its guide page.
- `docs/marketing/README.md`: its table and the number of screenshots match the files.
- Shortcuts: check each one against the action's `DefaultShortcut` and `docs/user-guide/12-quick-reference.md`. Claim
  only what the code does; no speed, size, security or compatibility claims nobody measured.

## 4. Check

Visual Studio may be running the app and locking `bin`, so build the tests elsewhere:
`dotnet build src/CincoVertice.MyTools.Ui.Tests --artifacts-path <scratchpad>/art`, then run that exe with
`-class "*MarkdownParserTests"`. It checks that every link of the guide goes to a page and heading, and every image
is a file. Check the README's links and images by hand: each `docs/...` path exists.

## 5. Reply

- What changed, by file, in a few lines; the screenshots added or retaken, each as a link to the PNG.
- What you couldn't do (an image you couldn't capture, a feature that needs a recording rather than a picture).
- A commit message.
