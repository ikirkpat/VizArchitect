# Option: Lock file in the folder

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IFolderLock.cs` [NEW], `FileFolderLock.cs` [NEW] | Opens `<system folder>/.vizarchitect.lock` with `FileShare.None` |
| Core `Storage/` | `JsonSystemFolderStore.cs` [CHANGED] | Ignores the lock file when checking a folder is empty, and when stamping |
| Others | as the app-data lock file option | stamp, `FolderChangedException` |

Trade-offs:
- ✅ Also guards two machines writing one network folder.
- ⚠️ A machine-specific file in the shared folder, against the System Folder rule; teams must
  ignore it in git.
- ⚠️ A folder on a read-only share can't be opened even to read.

```mermaid
flowchart LR
  A[Save] --> L[Open folder/.vizarchitect.lock exclusively] --> W[Check stamp, write]
```
