# Flow: Open a system (request breakdown 2, 10)

```mermaid
flowchart TB
  U((Architect)) -->|File → Open system, Ctrl/Cmd+O| O

  subgraph VM["App view models"]
    O[MainWindowViewModel.OpenSystem:<br/>ConfirmLeave, PickFolderToOpen]
    ERR[IDialogService.ShowError message]
    M[Show: new SystemMapViewModel]
  end

  subgraph Api["Core.Api"]
    I[ISystemSessions.Open folderPath]
  end

  subgraph Core
    S[SystemSessionsApi → SystemSessions.Open:<br/>store.Load, settings.Get]
    W[wrap in OpenSystemApi]
  end

  DISK[(System folder,<br/>machine settings)]

  O --> I --> S --> DISK
  S --> W -->|IOpenSystem| M
  S -->|SystemFolderException, IOException| ERR
```
