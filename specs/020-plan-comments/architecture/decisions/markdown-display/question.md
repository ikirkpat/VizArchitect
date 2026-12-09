# D5: How does the desktop show a note's Markdown?

## Decision (2026-12-09)

Decided: A. Ready-made Avalonia control.

## What this decision is solving

Notes are Markdown of any length, shown formatted in the desktop (Q10). The command-line app prints
the text as written, so only the desktop needs to draw it.

| Today | Where |
|---|---|
| The desktop's only UI packages are Avalonia 12.2 and CommunityToolkit.Mvvm | `Directory.Packages.props` |
| No Markdown package is used anywhere | `Directory.Packages.props` |
| Views hold no product logic; drawing helpers are plain classes | Desktop conventions, Views |

## Fixed whatever is picked

- Notes are stored and sent as raw Markdown text; only the desktop's thread view formats it.
- Typing a note stays a plain multi-line text box.

## The question

> "Does the desktop draw Markdown with a ready-made Avalonia Markdown control, with a Markdown
> parser plus our own small drawing of its result, with our own parser and drawing for a subset,
> or not format it yet?"

## Why it matters

The service architecture conventions limit new projects, not NuGet packages, so all options are
allowed. A ready-made Avalonia control must support Avalonia 12, which is new; a version that lags
Avalonia would hold back every Avalonia upgrade. A pure .NET parser has no UI tie.

## Options

| Option | File | Summary |
|---|---|---|
| A. Ready-made Avalonia control | [avalonia-control.md](avalonia-control.md) | Add a Markdown control package and bind it to the note's text. |
| B. Parser plus our own drawing | [markdig-own-drawing.md](markdig-own-drawing.md) | Add Markdig (pure .NET) to parse; `NoteMarkdownView` turns its result into Avalonia text blocks. |
| C. Our own subset | [own-subset.md](own-subset.md) | Our own parser and drawing for paragraphs, bold, italic, code, lists and links. |
| D. Plain text for now | [plain-text.md](plain-text.md) | Show the Markdown as typed; format in a later request. |

## Recommendation

**B.** Markdig is the standard .NET Markdown parser with no UI tie, so Avalonia upgrades never wait
on it, and turning its result into Avalonia text is small, plain code we control and can unit test.
A is the better choice if a maintained control already supports Avalonia 12.2 at implementation
time; check that first.
