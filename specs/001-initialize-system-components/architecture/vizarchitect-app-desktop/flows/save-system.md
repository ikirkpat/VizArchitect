# Flow: Save (request breakdown 6, 1.2, 6.3)

```mermaid
flowchart TB
  U((Architect)) -->|"File → Save<br/>(greyed out if nothing pending)"| MW

  subgraph App["App: view models"]
    MW[MainWindowViewModel.Save]
    P[IDialogService.PickFolderToSave]
    ERR[ShowError; pending kept]
    R[reload: title without *]
  end

  subgraph Core
    CHK[ISystemFolderStore.CheckFolder<br/>empty or new?]
    OS[OpenSystem.Save]
    ST[ISystemFolderStore.Save<br/>files the pending changes<br/>write or delete]
    CS[ICodeLocationSettings.SetPath<br/>held machine path, first save only,<br/>keyed by the new folder path]
    CLR[empty pending list]
  end

  subgraph Disk
    F[(system folder)]
    S[(app-data code-locations.json)]
  end

  MW -->|never saved| P
  MW -->|has folder| OS
  P -->|cancel| X[nothing saved; pending kept]
  P --> CHK
  CHK -->|not usable| P2[told why; pick again] --> P
  CHK -->|usable| OS
  OS --> ST -->|"each file: temp, then move;<br/>delete files of removed or re-IDed items"| F
  ST -->|fails| ERR
  OS --> CS --> S
  ST -->|ok| CLR --> R
```

Emptying the pending list frees the unsaved work from memory. The open system stays loaded,
because the map needs it.
