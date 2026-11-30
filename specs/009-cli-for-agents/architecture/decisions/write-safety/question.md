# D3: How are writes kept safe when both apps write at once?

## Decision (2026-11-30)

Decided: Lock file in the folder ([folder-lock-file.md](folder-lock-file.md)). Carried into the edit lock: the request now locks *editing* across commands, not just a save, so `.vizarchitect.lock` holds the edit lock's record. What it holds and how a stale one is spotted is D7. Ignored when checking a folder is empty and when stamping; the System Folder rule gets it as a stated exception.

## What this decision is solving

The request says a save is never left half written and never wipes out the other app's changes,
even if both write at the same moment. One file is safe today; a save of several files isn't.

| Today | Where |
|---|---|
| Each file is written to `<file>.saving` and moved over | `src/Core/VizArchitect.Core/Storage/SafeFileWriter.cs` |
| A save writes and deletes several files in a row, with no lock | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:110-131` |
| A save doesn't check whether the folder changed since it was read | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:234` |

## Fixed whatever is picked

- Core records a **stamp** of the folder (each file's name, size and last write time) when it reads
  or writes it. A save first checks the folder's stamp against it; if it differs, the save stops
  with a new `FolderChangedException` (Domain.Common). The desktop then merges (D1) and saves
  again; the command-line app re-runs its command on the fresh folder.
- Check-and-write, and the command-line app's read, happen while holding one lock per system folder.

## The question

> "What lock keeps one app from reading or writing a system folder while the other is writing it?"

## Why it matters

Core's module doc puts everything touching disk behind its ports, and the system folder is shared
between people (git), so nothing machine-specific may be saved in it (`docs/domain/storage/system-folder.md`).

## Options

| Option | File | Summary |
|---|---|---|
| Lock file in app-data | [app-data-lock-file.md](app-data-lock-file.md) | Open `<app-data>/VizArchitect/locks/<hash of folder path>.lock` exclusively while reading or writing |
| Named mutex | [named-mutex.md](named-mutex.md) | An OS-wide named mutex keyed by the folder path's hash |
| Lock file in the folder | [folder-lock-file.md](folder-lock-file.md) | Open `.vizarchitect.lock` inside the system folder exclusively |

## Recommendation

**Lock file in app-data.** The OS releases it if an app crashes, it works the same on Windows,
macOS and Linux, and nothing new lands in the shared folder. A lock file in the folder would also
guard two machines sharing a network folder, but it puts a machine-specific file where the domain
says none may go.
