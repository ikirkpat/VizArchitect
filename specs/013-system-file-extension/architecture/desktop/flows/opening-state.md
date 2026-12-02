# Desktop flow: show "Opening {name}…" while a system opens (request 5.6, OQ8)

```mermaid
flowchart LR
  subgraph Views
    O["MainWindow: OpeningOverlay, bound to IsOpening / OpeningText  NEW"]
  end
  subgraph ViewModels
    F["OpenSystemFile (File → Open system, or the start-up file)"]
    N["IsOpening = true, OpeningText = Opening {name}…  NEW"]
    D["finally IsOpening = false  NEW"]
  end
  subgraph CoreApi[Core.Api]
    SN["ISystemSessions.SystemNameIn file  NEW"]
    S[ISystemSessions.Open file, null]
  end
  subgraph Core
    FO[store.FolderOf file]
    NI["store.SystemNameIn folder: reads the system file's name only  NEW"]
  end
  subgraph Disk[System folder]
    V[(name.vas)]
  end
  F --> SN --> FO --> NI --> V
  SN -- name --> N --> S --> V
  S -- IOpenSystem --> M[Show: new map] --> D
  SN -. SystemFolderException / IOException .-> E[ShowError] --> D
  S -. SystemFolderException / IOException .-> E
  N --> O
```

- The name read is quick (one small file); the overlay shows while `Open` reads the whole folder.
- A file whose name can't be read fails the same way `Open` would, so it goes straight to the
  error box, with no overlay.
- The overlay covers the whole window, menus too, so nothing else starts while it opens.
