# Option: Named mutex

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IFolderLock.cs` [NEW], `MutexFolderLock.cs` [NEW] | A named `Mutex` keyed by the folder path's hash |
| Others | as the app-data lock file option | stamp, `FolderChangedException` |

Trade-offs:
- ✅ No lock files at all.
- ⚠️ A mutex is owned by a thread, so it can't be held across `await`s; the async save needs a
  dedicated thread to hold it.
- ⚠️ Named mutexes behave differently across Windows and Unix (scope, abandoned mutexes).

```mermaid
classDiagram
  class IFolderLock { <<interface>> +Hold(path) }
  class MutexFolderLock
  MutexFolderLock ..|> IFolderLock
```

```mermaid
flowchart LR
  A[Save] --> M[Wait on named mutex] --> W[Check stamp, write] --> R[Release]
```
