# D2: How does the desktop notice that the folder changed?

## Decision (2026-11-30)

Decided: Core watches the folder ([core-watches.md](core-watches.md)).

## What this decision is solving

The desktop must notice outside changes on its own (request OQ3) and merge them. Today it reads the
folder only when it opens it.

| Today | Where |
|---|---|
| The folder is read once, at Open | `src/Core/VizArchitect.Core/Editing/SystemSessions.cs` (`Open`) |
| The app never touches files itself; Core owns them | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` ("Files") |
| Screens learn about changes only through `IOpenSystem.Changed` | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:15` |

## Fixed whatever is picked

- Whether the folder really changed is decided by comparing it with the base (D1), so the desktop's
  own saves, and touches that change nothing, never cause a merge.
- A merge waits while code is generating or a dialog is open, then runs.

## The question

> "What tells the desktop that the system folder changed?"

## Why it matters

The desktop conventions say the app never reads files itself, so whatever watches the folder must
sit in Core behind Core.Api, and Core's module doc puts anything touching disk behind a port.

## Options

| Option | File | Summary |
|---|---|---|
| Core watches the folder | [core-watches.md](core-watches.md) | A Core port watches the folder's files and `IOpenSystem` raises `FolderChanged` (after the writes settle) |
| Desktop checks on a timer | [desktop-polls.md](desktop-polls.md) | The desktop asks `IOpenSystem.HasFolderChanged()` every few seconds and when the window is activated |

## Recommendation

**Core watches the folder.** Changes show up within a moment, nothing runs while the folder is
quiet, and the desktop just reacts to an event, like it does to `Changed`. Checking on a timer is
simpler and immune to missed watcher events on network drives; it's the better choice if the
system folders often live on shared or network drives.
