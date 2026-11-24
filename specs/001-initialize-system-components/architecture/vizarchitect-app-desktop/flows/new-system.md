# Flow: Start a new system (request breakdown 1, 1.1, 1.3)

```mermaid
flowchart TB
  U((Architect)) -->|File → New system| MW

  subgraph App["App: view models"]
    MW[MainWindowViewModel.NewSystem]
    G{UnsavedWorkGuard.ConfirmLeave}
    D[NewSystemDialogViewModel<br/>ID, name, description]
    MAP[SystemMapViewModel<br/>empty map, title has *,<br/>status: Never refreshed]
  end

  subgraph Core
    SS[SystemSessions.CreateNew]
    OS[OpenSystem<br/>pending: CreateSystemChange]
  end

  MW --> G
  G -->|cancel| X[stay as is]
  G -->|ok| D
  D -->|cancel| X
  D -->|ok| SS
  SS -->|ID or name rule broken| ERR[dialog shows the reason]
  SS --> OS --> MAP
```

Nothing is written to disk. The folder is picked at the first save (see
[save-system.md](save-system.md)). `ConfirmLeave` is described in
[leave-with-unsaved-work.md](leave-with-unsaved-work.md).
