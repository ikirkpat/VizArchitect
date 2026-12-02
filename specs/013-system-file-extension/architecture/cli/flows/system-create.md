# CLI flow: `system create <folder>` (request 1.2, 7)

```mermaid
flowchart LR
  subgraph Commands
    C[SystemCommands.Create folder, id, name]
  end
  subgraph CoreApi[Core.Api]
    K[ISystemSessions.CheckFolder folder]
    N[ISystemSessions.CreateNew]
    S[IOpenSystem.Save folder]
  end
  subgraph Disk[New folder]
    V[(id.vas  CHANGED)]
  end
  C --> K
  K -- "NotUsable: holds a .vas / not empty" --> X[DomainRuleException → rule]
  K -- Usable --> N --> S --> V
```

- No code change in the command; the file name comes from Core's store
  ([save-system-file](../../core/flows/save-system-file.md)).
