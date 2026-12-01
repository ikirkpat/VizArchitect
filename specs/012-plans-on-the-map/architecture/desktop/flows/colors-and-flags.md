# Desktop flow: colors and flags on the map and in Find (request 5, 7.1)

```mermaid
flowchart LR
  subgraph Api
    A[Current / CodeMapFor / Find: PlanStatus on each DTO]
  end
  subgraph ViewModels
    B[MapBoxViewModel / MapLineViewModel / FoundItemViewModel]
    K[PlanLook.Of statuses]
  end
  subgraph Views
    F{owned?}
    G[fill: green / red / yellow, dark in scope, light outside]
    H[fill gray, border green / red / yellow]
    L[line stroke by look, roll-ups as Core says]
    W[warning badge + tooltip with the problem]
    FR[Find result: color swatch + status label]
  end
  A --> B --> K --> F
  F -- yes --> G
  F -- external system or package --> H
  K --> L
  B -- Problem set --> W
  K --> FR
```

The selection look still changes only the border, and is drawn on top of the plan color.
