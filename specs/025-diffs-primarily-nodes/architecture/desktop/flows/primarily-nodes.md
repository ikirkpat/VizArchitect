# Flow: turn Primarily Nodes on or off (request 3, 3.1, 3.2, 3.3, 3.4)

```mermaid
flowchart TB
  User([Architect]) --> Menu[View → Diffs → Primarily Nodes check item NEW]
  subgraph VM[View models]
    MW[MainWindowViewModel.TogglePrimarilyNodes NEW]
    SM[SystemMapViewModel: flip IsPrimarilyNodes, set on every kept level NEW]
    On{IsDiffsOnly?}
    Idle[nothing on screen changes]
    LV[shown level reloads]
    Pick[hide DiffMarks.IsOutside IsPrimarilyNodes, IsShowingRemoved]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor / MethodFlowFor / Current, DiffMarks set]
  end
  Menu --> MW --> SM --> On
  On -- no --> Idle
  On -- yes --> LV --> Read --> Pick
```

- Starts off. Copied to a new window through `MapViewState`. Kept across plans, never saved.
- A level made later takes the map's value when it's made, like `IsDiffsOnly`.
