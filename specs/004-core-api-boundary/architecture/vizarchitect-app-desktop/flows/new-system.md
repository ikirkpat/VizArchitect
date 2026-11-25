# Flow: Start a new system (request breakdown 1)

```mermaid
flowchart TB
  U((Architect)) -->|File → New system, Ctrl/Cmd+N| N

  subgraph VM["App view models"]
    N[MainWindowViewModel.NewSystem:<br/>UnsavedWorkGuard.ConfirmLeave]
    D[NewSystemDialogViewModel.Accept]
    ERR[dialog shows ErrorMessage]
    M[Show: new SystemMapViewModel IOpenSystem]
  end

  subgraph Api["Core.Api"]
    C[ISystemSessions.CreateNew idText, name, description]
  end

  subgraph Core
    A[SystemSessionsApi → SystemSessions.CreateNew<br/>ItemId.Parse, new SoftwareSystem, Apply CreateSystemChange]
    W[wrap in OpenSystemApi]
  end

  N --> D --> C --> A --> W -->|IOpenSystem| M
  A -->|DomainRuleException| ERR
```
