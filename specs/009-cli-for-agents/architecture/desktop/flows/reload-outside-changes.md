# Flow: the desktop shows changes saved by the command-line app (request 5.4)

```mermaid
flowchart LR
  subgraph Store
    SF[(System folder)]
  end
  subgraph Core
    W[IFolderWatcher.Touched] --> S{Stamp differs from loaded?}
    S -- no --> N[Nothing]
    S -- yes --> U{Unsaved work?}
    U -- yes --> K[Keep: this app holds the lock, so nobody else saved]
    U -- no --> RL[Reload system, new stamp] --> FC[raise FolderChanged]
  end
  subgraph Desktop
    FC --> RV[SystemMapViewModel reloads levels, keeps positions]
    RV --> UP{Level's item gone?}
    UP -- yes --> GO[Go up to nearest level that exists]
  end
  SF --> W
  RL --> SF
```
