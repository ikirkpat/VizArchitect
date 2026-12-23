# Flow: set a region's color (breakdown 7)

```mermaid
flowchart LR
  U([Color… in the menu, or the Edit dialog]) --> D
  subgraph ViewModels
    D[RegionColorDialogViewModel or RegionDialogViewModel] --> F[RegionColorFieldViewModel]
  end
  subgraph Views
    F --> V[RegionColorField: pastels, ring, brightness slider]
    V -->|RegionColor| F
  end
  subgraph Api[Core.Api]
    P[RegionPastels] --> F
    F -->|OK, Color…| S[SetRegionColor]
    F -->|OK, Edit| E[EditRegion]
  end
  subgraph Map
    S --> T[RegionTones: lighter fill, darker border]
    E --> T
  end
```

Under a plan, the canvas keeps the region's fill and draws the dashed border in its plan color.
