# Option: Desktop checks on a timer

| Layer | File | Change |
|---|---|---|
| Core `Editing/` | `OpenSystem.cs` [CHANGED] | `HasFolderChanged()`: compares the folder's stamp with the base |
| Core.Api | `IOpenSystem.cs` [CHANGED] | `bool HasFolderChanged()` |
| Desktop | `MainWindowViewModel.cs` [CHANGED] | A timer (every few seconds) and window activation call it, and run the merge when true |

Trade-offs:
- ✅ No watcher; works the same on every file system.
- ✅ Simple to test: no events.
- ⚠️ A delay of up to the timer's period.
- ⚠️ Reads every file's stamp on each tick, even when nothing changed.

```mermaid
flowchart LR
  subgraph Desktop
    T[Timer / activation] --> H[HasFolderChanged]
  end
  subgraph Core
    H --> S{Stamp differs?}
  end
  subgraph Store
    S --> F[(System folder)]
  end
  S -- yes --> M[Desktop runs merge]
```
