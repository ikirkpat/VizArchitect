# Flow: pick a system folder, or create a system (request 2)

```mermaid
flowchart LR
  subgraph Caller
    A([command --folder f, or none])
    C([system create f --id --name])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    A --> F{--folder given?}
    F -- no --> CWD[Use current folder]
    F -- yes --> G[Use f]
    CWD --> R[SystemFolderRunner]
    G --> R
    C --> K[SystemCommands.create]
  end
  subgraph CoreApi["Core.Api / Core"]
    R --> O[ISystemSessions.Open: load, stamp]
    K --> CF[CheckFolder] --> N[CreateNew] --> S[Save f: take lock as one-off command, write, let go]
  end
  subgraph Store
    O --> SF[(System folder)]
    S --> SF
  end
  O -->|SystemFolderException| E([error kind folder])
  CF -->|not usable| E2([error kind rule])
```
