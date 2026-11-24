# D3: How is unsaved work held in memory until File → Save?

## Decision (2026-11-24)

**Pending change list.** How it's built, so the app never holds two full copies:

- `OpenSystem` holds the system **with changes already applied**, which the map needs to draw, plus
  the list of pending changes since the last save. Reads use the system directly, so nothing has to
  apply the list on every read.
- Each change is a small object (`AddComponentChange`, `RenameComponentChange`, …) that applies
  itself to the system and says which item files it touches.
- Save writes only `system.json` (if touched) and the touched item files, deleting or renaming files
  as the changes say, then **empties the list**. That's the memory freed after a save.
- If a save fails, the list stays, so trying again writes the same files. Each file write is safe to
  repeat.
- `HasUnsavedChanges` means "the list isn't empty". A brand-new system starts with one
  `CreateSystemChange`, so it always counts as unsaved.

## What this decision is solving

Every change since the last save stays in the app until File → Save (request breakdown 6). The
window title shows a mark while there's unsaved work, and Save is greyed out when there's none
(OQ8). Design input: once saved, unsaved work that's no longer needed should be freed from memory,
unless the app needs it to run.

| Current state | Where |
|---|---|
| Changes are kept in the app until saved | `request.md` breakdown 6 |
| Title mark and greyed-out Save | `request.md` OQ8 |
| Write operations return nothing; the UI reloads after | `docs/conventions/code-style.md:13` |
| No code exists yet | — |

## What's fixed

- Core holds the open system in an `OpenSystem` class. The app never changes the system's files
  directly; every change goes through `OpenSystem`.
- Change methods return nothing; `OpenSystem` raises a `Changed` event, and the screens reload
  from it (`docs/conventions/code-style.md:13`).
- `HasUnsavedChanges` drives the title mark and Save's greyed-out state.
- A failed save leaves everything in memory as it was (OQ11).

## The question

> "What does the app keep in memory for unsaved work, and what does it free after a save?"

## Why it matters

This shapes every change method in Core, now and in later requests (build units, plans). Keeping
two copies of a large system doubles memory, which goes against the design input. A list of
pending changes is more code now, but makes undo and "save only what changed" possible later.

## Options

| Option | File | Summary |
|---|---|---|
| One working copy | [working-copy.md](working-copy.md) | One editable copy of the system plus a "has unsaved changes" flag. Save writes the copy and clears the flag. |
| Pending change list | [pending-change-list.md](pending-change-list.md) | The last-saved system plus a list of changes on top. Save writes the result and empties the list. |
| Saved copy and working copy | [saved-snapshot-and-copy.md](saved-snapshot-and-copy.md) | Keep the last-saved copy next to the working copy; unsaved means they differ. |

## Recommendation

**One working copy.** It keeps the least in memory: the open system is all the app holds, and it's
needed to show the map, so there's nothing left over to free after a save. That meets the design
input with the least code. A pending change list is the better choice if undo, or writing only
what changed to very large systems, becomes a near-term need.
