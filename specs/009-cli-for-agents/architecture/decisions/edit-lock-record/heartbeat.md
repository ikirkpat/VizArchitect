# Option: Heartbeat

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IEditLockStore.cs` [NEW] | `Read(folder)`, `TryTake(folder, record)`, `Touch(folder, holderId)`, `Release(folder, holderId)`, `Break(folder, holderId)` |
| | `JsonEditLockStore.cs` [NEW] | `.vizarchitect.lock` as JSON; create-new for taking |
| | `EditLockRecord.cs` [NEW] | holder, holderId, machine, since, lastActivity; `IsStale(now)` |
| Core `Editing/` | `EditLock.cs` [NEW] | Takes, refreshes (a 30-second heartbeat while held by the desktop), lets go and breaks; uses `IClock` |
| Core `Editing/` | `OpenSystem.cs` [CHANGED] | `Apply` takes the lock on the first unsaved change; `Save` lets go; `Close` lets go |

Trade-offs:
- ✅ One staleness rule for every holder; works on every OS and file system.
- ✅ Testable with a fake clock and a fake store.
- ⚠️ A small write to the folder every 30 seconds while the desktop has unsaved work.
- ⚠️ A desktop that hangs (not dies) for 2 minutes loses its claim; its next save re-checks.

```mermaid
classDiagram
  class IEditLockStore { <<interface>> +Read() +TryTake() +Touch() +Release() +Break() }
  class EditLock { +Take() +Refresh() +Release() +TakeOver() }
  class EditLockRecord { Holder; HolderId; Machine; Since; LastActivity; +IsStale(now) }
  class IClock { <<interface>> +Now }
  EditLock --> IEditLockStore
  EditLock --> IClock
  IEditLockStore --> EditLockRecord
```

```mermaid
flowchart LR
  subgraph Core
    T[TryTake] --> R{File exists?}
    R -- no --> C[Create file: record]
    R -- yes --> S{IsStale?}
    S -- yes --> B[Delete stale, then create]
    S -- no --> X[Locked by holder]
  end
  subgraph Store
    C --> F[(.vizarchitect.lock)]
  end
```
