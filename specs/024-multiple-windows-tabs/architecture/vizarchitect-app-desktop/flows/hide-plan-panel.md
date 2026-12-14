# Flow: hide the plan changes panel (action 15)

```mermaid
flowchart TB
  subgraph Views
    HIDE["PlanChangesPanel: hide button"]
    STRIP["thin strip at the map's edge"]
    CLICK["click the strip"]
  end
  subgraph VM["View models"]
    PC["PlanChangesViewModel.IsHidden (per window)"]
  end
  HIDE --> PC --> STRIP
  CLICK --> PC --> SHOWN["panel shows again at its kept Width"]
```

Separate from the change list's and comments list's own Collapse toggles, which stay as they are.
