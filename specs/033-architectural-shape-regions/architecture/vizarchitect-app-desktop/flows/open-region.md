# Flow: open a region (breakdown 2.5)

```mermaid
flowchart LR
  U([Double-click, Open, Open in New Tab, Split to New Window]) --> O
  subgraph ViewModels
    O[Level.OpenBox with an OpenWay] --> N[MapNavigator.Open: MapPlace.ForRegion]
    N --> L[SystemMapViewModel.LevelFor: RegionLevelViewModel, one per region visited]
  end
  subgraph Api[Core.Api]
    L --> C[CodeMapFor: scope is the region's box]
  end
  C --> B[All its nodes and nested regions]
  B --> Gone{region removed?}
  Gone -- yes --> Up[Tab goes to the nearest level above]
```

Breadcrumbs are World, the system, each surrounding region, then this one. Node menus come from
`NodeMenus` and the code levels' helpers, chosen by the kind of box.
