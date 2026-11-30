# Option: Lock file in app-data

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IFolderLock.cs` [NEW] | Port: `Hold(folderPath)` → an `IAsyncDisposable` held until disposed; waits (with a time limit) while the other app holds it |
| | `FileFolderLock.cs` [NEW] | Opens `<locks folder>/<SHA-256 of the full folder path>.lock` with `FileShare.None`, retrying briefly |
| | `FolderStamp.cs` [NEW]; `ISystemFolderStore.StampOf` [CHANGED] | The folder's stamp |
| Core `Editing/` | `OpenSystem.cs`, `SystemSessions.cs` [CHANGED] | Hold the lock around load + stamp and around check + save |
| Core `ApiAdapters/` | `VizArchitectCoreOptions` [CHANGED] | `LocksFolderPath`, next to the settings file path |
| Domain.Common | `FolderChangedException.cs` [NEW] | The folder changed since it was read |

Trade-offs:
- ✅ Released by the OS when a process dies; no stale locks.
- ✅ Nothing machine-specific in the shared folder.
- ⚠️ Guards only apps on the same machine (two machines on one network folder aren't guarded; that
  isn't a case the request names).

```mermaid
classDiagram
  class IFolderLock { <<interface>> +Hold(path) }
  class ISystemFolderStore { <<interface>> +Load() +Save() +StampOf() }
  class OpenSystem
  OpenSystem --> IFolderLock
  OpenSystem --> ISystemFolderStore
```

```mermaid
flowchart LR
  subgraph Core
    A[Save] --> L[Hold lock]
    L --> S{Stamp = base?}
    S -- no --> X[FolderChangedException]
    S -- yes --> W[Write files]
    W --> N[New base + stamp]
  end
  subgraph Store
    W --> F[(System folder)]
    L --> K[(locks/hash.lock)]
  end
```
