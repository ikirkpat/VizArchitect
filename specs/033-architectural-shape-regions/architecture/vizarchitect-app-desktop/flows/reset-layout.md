# Flow: reset the layout (breakdown 8.4)

```mermaid
flowchart LR
  U([View → Reset Layout]) --> Q[Confirm, as today]
  subgraph ViewModels
    Q --> E{can edit, and regions show?}
    E -- yes --> R[Level.ResetRegions]
    E -- no --> N
    R --> N[RequestResetLayout]
  end
  subgraph Api[Core.Api]
    R --> W[ResetRegions: this level]
  end
  subgraph Map
    N --> C[BoxPlacements.Clear, lay out again, fit to view]
  end
```

The question's text says regions are reset too, and that it's unsaved work, when that applies. If no
region on the level has a saved arrangement, nothing is written. Onions stay onions, and sub-regions stay
fitted, back in the order they were added and at the size they need.
