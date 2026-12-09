# D1 option A: Own write path

Notes have their own service in Core. `OpenSystem` holds it and hands it the open plan's file;
it never goes through `Apply`, never takes the edit lock and never joins `PendingChanges`.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `IOpenSystem` | `StartThread`, `Reply`, `EditNote`, `RemoveNote` (writes, `Task`), `NotesChanged` event |
| Core ApiAdapters | `OpenSystemApi` | Calls `OpenSystem.Notes` straight, not `ApplyEdit`; maps refs to domain targets |
| Core Editing | `OpenSystem` | Holds `PlanNotes`; gives it the open plan's file; flushes held notes after the plan's first save |
| Core Editing | `PlanNotes` [NEW] | Adds, replies, edits, removes; holds notes for a never-saved plan; raises `NotesChanged` |
| Core Storage | `IPlanNoteStore` [NEW] | Reads and updates a plan file's threads |
| CLI Running | `SystemFolderRunner` | `ChangeNotes`: opens, runs, closes; no `Save`, no lock (like `ChangeThisMachine`) |
| Docs | Core module doc | Second exception under "Every change goes through `OpenSystem.Apply`" |

## Trade-offs

- ✅ `Apply`, the edit lock and unsaved work don't change at all.
- ✅ Same shape as an exception the module already has (machine code location).
- ✅ The desktop's read-only mode and `HasUnsavedChanges` stay right: a note never makes the window
  show `*`.
- ⚠️ A second write path to keep in mind; the module doc has to name it.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    +StartThread(place, text) Task
    +Reply(threadId, text) Task
    +EditNote(threadId, noteId, text) Task
    +RemoveNote(threadId, noteId) Task
    +NotesChanged event
  }
  class OpenSystemApi
  class OpenSystem {
    +Notes PlanNotes
    +Apply(change)
  }
  class PlanNotes {
    +Start(place, text) Task
    +Reply(threadId, text) Task
    +Edit(threadId, noteId, text) Task
    +Remove(threadId, noteId) Task
  }
  class IPlanNoteStore {
    <<interface>>
    +ThreadsIn(planFile) Task
    +Update(planFile, change) Task
  }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> OpenSystem
  OpenSystem --> PlanNotes
  PlanNotes --> IPlanNoteStore
```

## Flow: reply (either app)

```mermaid
flowchart LR
  subgraph App
    A[Reply]
  end
  subgraph CoreApi
    B[IOpenSystem.Reply]
  end
  subgraph Core
    C[OpenSystemApi] --> D[PlanNotes.Reply]
  end
  subgraph Store
    E[IPlanNoteStore.Update]
  end
  F[(plan .vap)]
  A --> B --> C
  D --> E --> F
  D -. NotesChanged .-> A
```
