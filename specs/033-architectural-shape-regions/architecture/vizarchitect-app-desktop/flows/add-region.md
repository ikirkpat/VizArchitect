# Flow: add a region (breakdown 1.1, 1.2, 1.3)

```mermaid
flowchart LR
  U1([Right-click empty space or a region]) --> M
  U2([Drag Region from the palette, plan open]) --> P
  subgraph ViewModels
    M[RegionMenu: Add Region…] --> D[RegionDialogViewModel.ForAdd]
    P[DropFromPalette: PlanDraftPlace] --> Dr[PlanItemDetailsViewModel: region draft]
  end
  subgraph Map
    S[BoxPlacements: the right-click or drop spot] --> G[RegionGeometry.OffsetFrom]
  end
  subgraph Api[Core.Api]
    C[RegionColorFor level]
    A[AddRegion: level, parent, spot]
  end
  D --> C
  Dr --> C
  D -->|OK| A
  Dr -->|Add| A
  M --> S
  P --> S
  G --> A
  A -- broken rule --> E[Shown in the dialog or panel]
  A --> R[Changed: level reloads]
```

The canvas gives the spot with the menu or drop (`MapDropSpot`), already measured from the surrounding
region's center, so the view model does no map math.
