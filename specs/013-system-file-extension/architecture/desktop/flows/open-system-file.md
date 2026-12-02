# Desktop flow: File → Open system (request 5.1, 6)

```mermaid
flowchart LR
  subgraph Views
    M[File → Open system]
  end
  subgraph ViewModels
    VM[MainWindowViewModel.OpenSystem: unsaved work guard]
  end
  subgraph Dialogs
    P["PickSystemFileToOpen: file picker, *.vas  CHANGED"]
    E[ShowError message]
  end
  subgraph CoreApi[Core.Api]
    O[ISystemSessions.Open systemFile, null]
  end
  subgraph Disk[System folder]
    V[(name.vas + item files)]
  end
  M --> VM --> P
  P -- backed out --> Z[nothing]
  P -- file --> O --> V
  O -- IOpenSystem --> S[Show: new map]
  O -. SystemFolderException / IOException .-> E
```
