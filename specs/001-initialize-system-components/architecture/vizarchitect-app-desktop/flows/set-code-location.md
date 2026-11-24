# Flow: Set the code location (request breakdown 2, 2.4 to 2.6.1)

```mermaid
flowchart TB
  U((Architect)) -->|set code location| VM

  subgraph App["App: view models"]
    VM[SystemMapViewModel.SetCodeLocation]
    D[CodeLocationDialogViewModel<br/>folder, keep on: machine or shared,<br/>use: machine or shared]
    P[IDialogService.PickCodeFolder]
    R[reload from Changed]
  end

  subgraph Core
    OSM[OpenSystem.SetMachineCodeLocation]
    OSS[OpenSystem.Apply<br/>SetSharedCodeLocationChange<br/>path made relative to folder]
    PICK[OpenSystem.PickCodeLocationSource]
    CS[ICodeLocationSettings]
  end

  subgraph Disk
    F[(app-data code-locations.json)]
  end

  VM --> D --> P
  D -->|cancel| X[no change]
  D -->|keep on machine| OSM
  D -->|keep shared| OSS
  D -->|switch which is used| PICK
  OSM -->|saved before: keyed by folder path| CS --> F
  OSM -->|never saved: held until first save| R
  PICK -->|saved before| CS
  CS --> R
  OSS -->|pending, written at next save| R
```

- Keeping it shared needs the system to have a folder, to make the path relative. For a never-saved
  system, the dialog says to save first and offers only "keep on machine".
- Setting either one also makes it the picked one.
