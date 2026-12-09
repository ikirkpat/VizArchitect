# D2: How do two apps write the same plan file without losing each other's notes?

## Decision (2026-12-09)

Decided: B. Check and retry.

## What this decision is solving

Notes skip the edit lock (Q6), so the desktop and the command-line app can both write a plan file
at the same moment: one adding a note while the other adds a note or saves plan changes. Neither
side's notes may be lost, and the architect's unsaved plan changes must stay safe (request
non-functional requirements).

| Today | Where |
|---|---|
| A plan save writes the whole `.vap` from memory, through a temp file and a move | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:892`; `Storage/SafeFileWriter.cs:15` |
| Only the edit lock holder writes, so two writers never meet | Core module doc, "Only the edit lock's holder writes" |
| The lock file and `*.saving` files are left out of folder stamps | `JsonSystemFolderStore.cs:33`, `:407` |
| Plan files are stamped, so a note write makes the other app see a folder change | `JsonSystemFolderStore.cs:416` |

## Fixed whatever is picked

- Threads live in the plan file's new `threads` list (Q5).
- Every write of a plan file, by a note or by a plan save, rereads the file's current `threads` and
  writes them back with its own change. A plan save never writes threads from memory.
- Notes have their own write path (D1).

## The question

> "While a note write or a plan save rereads and rewrites a plan file's threads, how is the other
> app kept from writing in between: a short lock file beside the plan, a check-and-retry with no
> lock, or an OS lock on the plan file itself?"

## Why it matters

Every write in the module goes through `SafeFileWriter` (temp file, then move), and the edit lock
is the module's only way of taking turns (Core module doc). Without a guard, two read-change-write
steps that overlap make the slower one overwrite the faster one's note. The guard also must not
leave the folder looking changed, or broken, if an app crashes mid-write.

## Options

| Option | File | Summary |
|---|---|---|
| A. Lock file beside the plan | [lock-file.md](lock-file.md) | `<plan>.vap.notes-lock`, made only if missing, held for the few milliseconds of one read-change-write, retried briefly, broken when stale. |
| B. Check and retry | [check-and-retry.md](check-and-retry.md) | No lock: reread, change, then write only if the file's stamp hasn't moved since the read; otherwise start again. |
| C. OS lock on the plan file | [os-file-lock.md](os-file-lock.md) | Open the `.vap` with no sharing for the read-change-write, then write in place. |

## Recommendation

**A.** It closes the gap fully, works the same on every OS, and copies a pattern the module already
trusts (the edit lock: a record made only if missing, broken when stale). B leaves a small window
between the stamp check and the move. C fights `SafeFileWriter`'s move on Windows and would mean
writing the plan file in place. B would be the better choice if a second lock file next to plans
kept outside the system folder turns out to bother people.
