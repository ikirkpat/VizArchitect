# D4: Where does each machine remember a system's code location?

## Decision (2026-11-24)

**App settings, keyed by system ID, amended** (now keyed by folder path; see below). In the user's words: like option 1, but also allow an
optional setting in `system.json` (tracked by git) holding a relative path. Both are optional. When
setting it, the user picks where it goes: `system.json` saves a relative path, app-data saves an
absolute path. Follow-ups: the shared one is written at File → Save; when both exist, the user
picks which is used.

How this is read:

| | Machine code location | Shared code location |
|---|---|---|
| Where | `<app-data>/VizArchitect/code-locations.json`, keyed by the system folder's path on this machine | `codeLocation` in `system.json` |
| Path | Absolute | Relative to the system folder |
| Written | Right away (OQ10); for a never-saved system, at its first save | At File → Save, like other system details |
| Counts as unsaved work | No | Yes |

- **Which one is used:** the machine settings also remember, per system, which source the user
  picked. Setting one makes it the picked one; the user can switch between them when both exist.
  With no pick remembered, whichever one exists is used.
- A shared path is not machine-specific: it's relative to the system folder, so it works on any
  machine where the repository sits in the same place relative to the folder. This is how it fits
  Q24.
- **Amended again (2026-11-24, after design):** system IDs are now typed by the user (request
  OQ12), so two systems on one machine can share an ID, for example two clones of the same repo.
  The machine settings are keyed by the system folder's path instead, which is unique on a
  machine. Moving the folder loses the machine setting; the shared one moves with the folder.
- The port grows to cover both: `ICodeLocationSettings` stays the machine side; the shared path is
  a field on the system, saved by the folder store.

## What this decision is solving

The code location is set per machine, never in the system folder (Q24), and remembered right away
(OQ10). For a system never saved, it waits until the first save gives the system a folder (request
breakdown 2.5.1). The app needs a place to keep it and a way to find it again when the system is
reopened.

| Current state | Where |
|---|---|
| Each user sets where the code is; nothing machine-specific in the folder | `docs/product/discovery/general.md:172` |
| One code location per system in v1 | `docs/product/discovery/general.md:174` |
| Remembered right away, not on save | `request.md` OQ10 |
| No code exists yet | — |

## What's fixed

- A `ICodeLocationSettings` port in Core with `Get(systemId)` and `Set(systemId, path)`. `OpenSystem`
  calls `Set` when the code location changes (or at the first save, for a new system).
- The settings are JSON.

## The question

> "Where on the machine is the code location kept, and how is it matched to its system?"

## Why it matters

Teams share the system folder through git (Q13), so anything written into it ends up in other
people's copies. The same system can sit at a different path on each machine, and can be moved, so
the key used to find the setting has to survive that.

## Options

| Option | File | Summary | Breaks |
|---|---|---|---|
| App settings, keyed by system ID | [app-settings-by-system-id.md](app-settings-by-system-id.md) | A settings file in the user's app-data folder; each system's ID is in `system.json`. | — |
| App settings, keyed by folder path | [app-settings-by-folder-path.md](app-settings-by-folder-path.md) | Same file, keyed by where the system folder is on this machine. | — |
| Local file in the system folder | [local-file-in-folder.md](local-file-in-folder.md) | A git-ignored file inside the system folder. | Q24 and the "shareable folder" requirement |

## Recommendation

**App settings, keyed by system ID.** It keeps the folder free of anything machine-specific, and
the setting survives moving or re-cloning the folder. Keying by folder path is simpler (no ID), and
would do if folders were never moved, but a fresh clone in a new place would lose the setting.
