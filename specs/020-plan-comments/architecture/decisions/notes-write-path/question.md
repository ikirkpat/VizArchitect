# D1: How do notes get written, given they skip the edit lock and save straight away?

## Decision (2026-12-09)

Decided: A. Own write path.

## What this decision is solving

The request says notes don't need the edit lock (Q6) and are saved the moment they're added, apart
from any unsaved plan changes (Q7). Every other change today goes through `OpenSystem.Apply`, which
takes the edit lock, keeps the change as unsaved work and writes it only on `Save`.

| Today | Where |
|---|---|
| Every change goes through `Apply`, which takes the edit lock first | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:307`, `:541` |
| A change is unsaved work until `Save` writes the files it names | `OpenSystem.cs:398`; Core module doc, "Every change goes through `OpenSystem.Apply`" |
| The one exception: this machine's code location is written at once, outside `Apply` | `OpenSystem.cs:233`; Core module doc, same section |
| The command-line app has a runner mode that changes only machine settings, with no save and no lock (`ChangeThisMachine`) | CLI components doc, `SystemFolderRunner` |

## Fixed whatever is picked

- Threads are kept in the plan file (Q5), next to the plan's entries.
- Two apps writing the same plan file is handled by D2.
- A note never becomes a plan change: it never marks anything modified or shows in the change list.

## The question

> "Do notes get their own write path in Core, next to `OpenSystem.Apply` (like this machine's code
> location), or go through `Apply` as a new kind of change that skips the lock and saves at once?"

## Why it matters

The Core module doc says: "To add a new kind of edit, add a class in `Editing/Changes/`; don't add a
write path that skips `Apply`," and "Every write goes through `EditLock.Take` first." Notes must
skip the lock and the unsaved-work list, so **no option fully follows the conventions**. Each option
breaks one rule. Option A adds a second documented exception, like the one already made for the
machine code location. Option B bends `Apply` itself, so every change could skip the lock.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| A. Own write path | [own-write-path.md](own-write-path.md) | A `PlanNotes` service in Core, held by `OpenSystem`, writes threads at once through its own port, with no lock and no pending change. | "Don't add a write path that skips `Apply`" (a second named exception, like the machine code location) |
| B. Through `Apply` | [through-apply.md](through-apply.md) | Notes are `ISystemChange`s that say they need no lock and save at once; `Apply` checks those flags. | "Every write goes through `EditLock.Take` first" and "nothing writes until `Save`", for any change that sets the flags |

## Recommendation

**A.** It keeps `Apply`, the edit lock and unsaved work exactly as they are, and puts notes beside
them as one more named exception, the same shape as the machine code location. B would let any
future change opt out of the lock with a flag, which is easy to misuse. B would be the better choice
only if notes later had to join the unsaved-work model (undo, Discard).
