# CLI flow: `system edit --id <new-id>` (request 3)

```mermaid
flowchart LR
  subgraph Commands
    E[SystemCommands edit: --system old.vas --id new-id]
  end
  subgraph Running
    R[SystemFolderRunner.Change]
  end
  subgraph CoreApi[Core.Api]
    O[ISystemSessions.Open old.vas]
    D[IOpenSystem.EditSystemDetails]
    S[IOpenSystem.Save]
  end
  subgraph Disk[System folder]
    N[(new-id.vas written)]
    X[(old.vas deleted)]
  end
  E --> R --> O --> D --> S
  S --> N --> X
```

- The next command must name `new-id.vas` with `--system`, or leave it out in the folder.
