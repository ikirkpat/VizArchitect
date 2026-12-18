# Flow: `code generate` saves code artifacts where the choice says (breakdown 1.4, 2, 3)

```mermaid
flowchart LR
  Agent([Agent]) --> Cmd["code generate / code refresh-all"]
  subgraph Cli
    Run["SystemFolderRunner.Change (unchanged)"]
  end
  subgraph Api[Core.Api]
    O["ISystemSessions.Open (resolves places, default folder if none)"]
    G["IOpenSystem.GenerateCode / RefreshAllCode (unchanged)"]
    S["IOpenSystem.Save(null) → carryOver Leave"]
  end
  subgraph Disk
    AF[(Code artifacts folder or system folder)]
  end
  Cmd --> Run --> O --> G --> S --> AF
```

- The command-line app never changes the place, so `PendingCodeArtifactsMove` is always null and
  `Leave` is never acted on.
