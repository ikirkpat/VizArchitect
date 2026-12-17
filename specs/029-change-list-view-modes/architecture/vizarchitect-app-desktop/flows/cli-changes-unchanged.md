# Flow: Command-line app's change list (action 6, unchanged)

```mermaid
flowchart LR
  subgraph Cli[VizArchitect.App.Cli]
    S[system show: changes] --> O[PlanChangeOutput]
  end
  subgraph CoreApi[Core.Api]
    A[IOpenSystem.PlanChanges]
  end
  S --> A
```

The new `IsOwnChange` field is not written by the command-line app.
