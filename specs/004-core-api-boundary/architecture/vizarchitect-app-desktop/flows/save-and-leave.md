# Flow: Save, unsaved mark, and leaving with unsaved work (request breakdown 3, 3.1, 3.2, 10)

```mermaid
flowchart TB
  U((Architect)) -->|File → Save, Ctrl/Cmd+S| SV
  U -->|New / Open / Exit / close| LV

  subgraph VM["App view models"]
    SV[MainWindowViewModel.SaveOpenSystem]
    PF[PickFolderToSave loop:<br/>ISystemSessions.CheckFolder → FolderCheckDto]
    LV[UnsavedWorkGuard.ConfirmLeave IOpenSystem]
    T[Title: HasUnsavedChanges → '* '<br/>Save enabled only then]
    ERR[ShowError SaveFailedPrefix + message]
  end

  subgraph Api["Core.Api"]
    HS[IOpenSystem.HasUnsavedChanges / FolderPath]
    S[IOpenSystem.Save folderPath?]
    CH[IOpenSystem.Changed]
  end

  subgraph Core
    OS[OpenSystemApi → OpenSystem.Save:<br/>store.Save, RememberHeldMachineCodeLocation]
  end

  DISK[(System folder)]

  SV -->|FolderPath null| PF --> S
  SV --> S --> OS --> DISK
  OS -->|IOException, UnauthorizedAccessException| ERR
  OS --> CH --> T
  LV --> HS
  LV -->|Save chosen| SV
```
