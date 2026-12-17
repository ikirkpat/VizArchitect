# Flow: Drag build units into another component (request 4, 5, 5.1–5.7, 8)

```mermaid
flowchart LR
  User([Architect]) -->|press on build unit, drag| Canvas
  subgraph Views[Views / Map]
    Canvas[MapCanvas.StartMovingBoxes: selected boxes, build units in a component box move freely]
    Canvas -->|past threshold| Start
    Canvas -->|pointer move| Drop[BuildUnitMoveDrop.TargetOf]
    Drop --> Verdict[Level.MoveVerdictFor component]
    Verdict --> Look{verdict}
    Look -- Allowed / Unknown --> High[blue frame or blue outline]
    Look -- Refused --> No[not-allowed look]
    Look -- no target --> Plain[plain box drag]
    Canvas -->|release| Rel{BuildUnitMoveDrop target?}
    Rel -- none --> Settle[SettleFreeBoxes: only repositions]
  end
  subgraph VM[ViewModels: ComponentLevelViewModel]
    Start[StartBuildUnitDrag keys] --> Aside
    Rel -- component --> DropVM[DropBuildUnits keys, component]
    DropVM --> Write
    DropVM -- DomainRuleException --> Error[IDialogService.ShowError reason]
  end
  subgraph BG[background: MapActivity]
    Aside[RunAside: IOpenSystem.BuildUnitMoveTargetsFor] --> Keep[keep RefusedReasons]
    Write[WriteInBackground: IOpenSystem.MoveBuildUnits]
  end
  Write --> Changed[Changed → level reloads; moved units show as own boxes; toast]
```

The level only offers this while it can edit (`CanEdit()`, no linking). A drop on the System level,
or on a code level, only repositions boxes, as today. A moved build unit dropped on empty space
takes the spot it was dropped at (`BoxPlacements.PlaceNextNewAt`), as a package taken out of a
group does.
