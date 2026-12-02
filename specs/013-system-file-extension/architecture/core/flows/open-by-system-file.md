# Core flow: open a system by its file (request 5.1, 5.2, 5.3, 5.4, 6)

```mermaid
flowchart LR
  subgraph Api
    A[ISystemSessions.Open systemFile, editorId]
    B[ISystemSessions.StartEditSession / EndEditSession systemFile]
    D[ISystemSessions.SystemFileIn folder]
  end
  subgraph ApiAdapters
    SA[SystemSessionsApi]
  end
  subgraph Editing
    S[SystemSessions.Open / StartEditSession / EndEditSession]
    L[LoadSteady folder]
    OS[new OpenSystem keyed by folder]
  end
  subgraph Storage
    F["store.FolderOf file: .vas? exists? the folder's only .vas?  NEW"]
    I["store.SystemFileIn folder: exactly one *.vas  NEW"]
    LD[store.Load folder: reads the one .vas + item files]
  end
  subgraph Disk[System folder]
    V[(name.vas + item files)]
  end
  A --> SA
  B --> SA
  D --> SA
  SA --> S --> F --> I
  F --> L --> LD --> I
  LD --> V
  L --> OS
  SA -- SystemFileIn --> I
  F -. not .vas / no such file .-> X[SystemFolderException]
  I -. none, e.g. only system.json / several .-> X
```

- `StartEditSession` and `EndEditSession` go through `FolderOf` too, then take or let go of the
  lock in that folder as today.
- A folder with only `system.json` (5.4) fails in `SystemFileIn` with "no `.vas` file", like any
  folder without a system file.
- Messages name what's wrong (6): the file isn't a `.vas` file; there's no such file; the folder has
  no `.vas` file; the folder has more than one (naming them).
