# Option: Core watches the folder

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IFolderWatcher.cs` [NEW] | Port: `Watch(folderPath)` → raises `Touched` |
| | `FileSystemFolderWatcher.cs` [NEW] | Wraps `FileSystemWatcher` on the folder and its subfolders; waits until writes settle (a short quiet period) |
| Core `Editing/` | `OpenSystem.cs` [CHANGED] | On `Touched`, checks the folder against the base stamp (D3); if it differs, raises `FolderChanged` |
| Core.Api | `IOpenSystem.cs` [CHANGED] | `event FolderChanged` |
| Desktop | `MainWindowViewModel.cs` [CHANGED] | On `FolderChanged`, runs the merge (when not generating and no dialog is open) |

Trade-offs:
- ✅ Changes are seen within about a second; no work while the folder is quiet.
- ✅ Same shape as `Changed`: the app reacts to an event.
- ⚠️ Watcher events can be missed on some network file systems.
- ⚠️ Raised on a worker thread; the desktop must move to the UI thread.

```mermaid
classDiagram
  class IFolderWatcher { <<interface>> +Watch(path) +Touched }
  class OpenSystem { +FolderChanged }
  class IOpenSystem { <<interface>> +FolderChanged }
  OpenSystem --> IFolderWatcher
```

```mermaid
flowchart LR
  subgraph Store
    F[(System folder)] --> W[IFolderWatcher]
  end
  subgraph Core
    W --> S{Stamp differs from base?}
    S -- yes --> E[FolderChanged]
  end
  subgraph Desktop
    E --> M[Run merge]
  end
```
