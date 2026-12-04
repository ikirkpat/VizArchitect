# Flow: double-click a class box to scope to its type (request 3.10)

```mermaid
flowchart LR
  subgraph View[Map]
    Dbl[double-click / Open on a class box] --> Canvas[MapCanvas: OpenBoxCommand]
  end
  subgraph VM[View models]
    Cls[MethodFlowLevelViewModel.OpenClassBox NEW]
    Cls -->|type's owner is a build unit| Code[SystemMapViewModel.OpenCode: CodeScopeRef.ForBox type]
    Cls -->|external package| Why[IDialogService.ShowError: MapText.ExternalClassBoxReason]
    Code --> Lvl[CodeLevelViewModel for the type: its members]
  end
  subgraph Api[Core.Api]
    Map[IOpenSystem.CodeMapFor]
  end
  Canvas --> Cls
  Lvl --> Map
```

`OpenBoxCommand` on a flow level now runs `OpenClassBox`. It can run only for a class box, so
double-clicking other nodes still does nothing. The flow level gets `OpenCode` from the map, as
code levels do. Showing the type's level is a change of level, so it goes into the history.
