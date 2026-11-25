# Flow: Drill into a component (request breakdown 1, 1.1, 1.5, 1.6, 1.8, 1.9)

```mermaid
flowchart TB
  U((Architect)) -->|double-click a component box| DC
  U -->|right-click box, Open| MO

  subgraph View
    DC[MapCanvas: box under pointer<br/>→ BoxOpenCommand box]
    MO[BoxMenu item Open<br/>→ Level.OpenBoxCommand]
    LC[MapCanvas.Level changed:<br/>deeper → this level's LevelScreenState,<br/>Viewport.Reset, layout unplaced boxes]
    SV[SystemMapView: menus, keys,<br/>hint and breadcrumbs follow Level]
  end

  subgraph VM["View models"]
    OB[SystemLevelViewModel.OpenBox box]
    OC[SystemMapViewModel.OpenComponent id:<br/>cached ComponentLevelViewModel or new one]
    RL[ComponentLevelViewModel.Reload:<br/>one MapBoxViewModel per build unit]
    BC[Breadcrumbs = system, component]
    NO[ComponentLevelViewModel.OpenBox:<br/>CanExecute false, nothing happens]
  end

  subgraph Core
    RD[OpenSystem.System.Components<br/>→ component.BuildUnits]
  end

  DC --> OB
  MO --> OB
  OB --> OC --> RL --> RD
  OC --> BC
  OC -->|Level = component level| LC --> SV
  U -.->|double-click a build unit box| NO
```

Drilling in never calls `OpenSystem.Apply`, so it's never unsaved work (1.8).
