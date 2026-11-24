# Flow: Open a system (request breakdown 5, 5.4)

```mermaid
flowchart TB
  U((Architect)) -->|File → Open system| MW

  subgraph App["App: view models"]
    MW[MainWindowViewModel.OpenSystem]
    G{UnsavedWorkGuard.ConfirmLeave}
    P[IDialogService.PickFolderToOpen]
    MAP[SystemMapViewModel<br/>boxes, title without *,<br/>status: last refreshed or Never refreshed]
  end

  subgraph Core
    SS[SystemSessions.Open]
    ST[ISystemFolderStore.Load]
    CS[ICodeLocationSettings.Get]
  end

  subgraph Disk
    F[(system folder<br/>system.json, components/*.json)]
    S[(app-data code-locations.json)]
  end

  MW --> G
  G -->|cancel| X[stay as is]
  G -->|ok| P
  P -->|cancel| X
  P --> SS --> ST --> F
  ST -->|not a system folder,<br/>or unreadable| ERR[ShowError; nothing opened]
  SS -->|by folder path| CS --> S
  SS -->|OpenSystem, no pending changes| MAP
```

The app always starts with no system open; it never reopens the last one by itself. Opening reads
only the folder and the settings file, never the code (Q21).
