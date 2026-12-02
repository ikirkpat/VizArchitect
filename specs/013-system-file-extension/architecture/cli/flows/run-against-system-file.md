# CLI flow: run a command against a system file (request 5.2, 6)

```mermaid
flowchart LR
  subgraph Commands
    P["any command --system file? (lock, unlock, reads, changes)"]
    O[CliOptions.CallFrom: CommandCall.SystemFilePath]
  end
  subgraph Running
    R[SystemFolderRunner.Run / Read / Change]
    F{SystemFilePathOf call}
  end
  subgraph CoreApi[Core.Api]
    I[ISystemSessions.SystemFileIn workingFolder]
    OP["ISystemSessions.Open file / StartEditSession file / EndEditSession file"]
  end
  subgraph Disk[System folder]
    V[(name.vas + item files)]
  end
  P --> O --> R --> F
  F -- --system given --> FP[FullPathOf it] --> OP
  F -- left out --> I --> OP
  OP --> V
  I -. none / several .-> X["SystemFolderException → error.kind folder"]
  OP -. not .vas / missing / several .-> X
```
