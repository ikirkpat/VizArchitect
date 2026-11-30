# Option: Replay pending changes

| Layer | File | Change |
|---|---|---|
| Core `Editing/` | `OpenSystem.cs` [CHANGED] | Keeps a stamp of each file as last read; on merge, loads the folder and re-applies each pending change to it |
| | `ChangeReplay.cs` [NEW] | A pending change whose `FilesToWrite` the folder also changed is a conflict; one that throws is a rule problem |
| Core.Api | `IOpenSystem.cs` [CHANGED] | Same two members as the other option |

Trade-offs:
- ✅ Reuses the change classes; no second copy of the system.
- ⚠️ Conflicts are per **file**: a build unit's file holds its links, so a link added outside and a
  rename made here clash, against OQ9.
- ⚠️ "Keep mine" for a conflict re-applies the whole change; "take theirs" drops it, even the parts
  that didn't clash.
- ⚠️ The change list (OQ12) needs a separate compare anyway.

```mermaid
classDiagram
  class OpenSystem { +PendingChanges +PreviewMerge() +ApplyMerge() }
  class ChangeReplay { +Replay(folderSystem, pending, picks) }
  class ISystemChange { +FilesToWrite +ApplyTo() }
  OpenSystem --> ChangeReplay
  ChangeReplay --> ISystemChange
```

```mermaid
flowchart LR
  subgraph Core
    A[Load folder system] --> B[For each pending change]
    B --> C{Its files changed in folder?}
    C -- yes --> D[Conflict]
    C -- no --> E[ApplyTo folder system]
  end
```
