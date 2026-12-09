# D1 option B: Through `Apply`

Each note action is an `ISystemChange` (`AddNoteChange`, `EditNoteChange`, …). `ISystemChange`
gains `NeedsEditLock` and `SavesAtOnce`. `Apply` skips the lock for a change that doesn't need it
and writes a change that saves at once straight away, instead of adding it to `PendingChanges`.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | `IOpenSystem` | Same four writes and `NotesChanged` as option A |
| Core Editing | `ISystemChange` | `NeedsEditLock`, `SavesAtOnce` (default true / false) |
| Core Editing | `OpenSystem.Apply` | Branches on the two flags; writes at-once changes through the store |
| Core Editing/Changes | `StartThreadChange`, `ReplyChange`, `EditNoteChange`, `RemoveNoteChange` [NEW] | `ApplyTo` changes the threads; `FilesToWrite` is the plan file |
| Core Storage | `ISystemFolderStore` | A write that updates only a plan file's threads |
| CLI Running | `SystemFolderRunner` | `Change` must not call `Save` for at-once changes |
| Docs | Core module doc | `Apply` and "Only the edit lock's holder writes" rewritten with the flags |

## Trade-offs

- ✅ One write path for everything.
- ⚠️ Any change can skip the lock by setting a flag; the rule "only the lock holder writes" stops
  being true by construction.
- ⚠️ `Apply` raises `Changed`, so every note reloads every map level and makes the change list
  re-read, though nothing on the plan changed.
- ⚠️ `ApplyTo` changes a `SoftwareSystem`; threads would have to live on the in-memory plan, so a
  plan reload (needed to see the other app's notes) would clash with unsaved plan changes.

## Class diagram

```mermaid
classDiagram
  class ISystemChange {
    <<interface>>
    +NeedsEditLock bool
    +SavesAtOnce bool
    +ApplyTo(system)
  }
  class OpenSystem {
    +Apply(change)
  }
  class ReplyChange
  class ISystemFolderStore {
    <<interface>>
    +UpdatePlanThreads(plan) Task
  }
  ISystemChange <|.. ReplyChange
  OpenSystem --> ISystemChange
  OpenSystem --> ISystemFolderStore
```

## Flow: reply (either app)

```mermaid
flowchart LR
  subgraph App
    A[Reply]
  end
  subgraph Core
    B[OpenSystemApi] --> C[OpenSystem.Apply]
    C -->|SavesAtOnce| D[ISystemFolderStore.UpdatePlanThreads]
  end
  E[(plan .vap)]
  A --> B
  D --> E
  C -. Changed .-> A
```
