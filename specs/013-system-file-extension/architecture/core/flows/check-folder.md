# Core flow: check a folder before a new system is saved into it (request 7)

```mermaid
flowchart LR
  subgraph Api
    A[ISystemSessions.CheckFolder folder]
  end
  subgraph Editing
    S[SystemSessions.CheckFolder]
  end
  subgraph Storage
    C{JsonSystemFolderStore.CheckFolder}
  end
  subgraph Disk[Picked folder]
    D[(folder entries)]
  end
  A --> S --> C --> D
  C -- not there --> U[FolderCheck.Usable]
  C -- "any *.vas at top  CHANGED" --> H[NotUsable: already holds a system]
  C -- other entries besides .vizarchitect.lock --> E[NotUsable: isn't empty]
  C -- empty --> U
```
