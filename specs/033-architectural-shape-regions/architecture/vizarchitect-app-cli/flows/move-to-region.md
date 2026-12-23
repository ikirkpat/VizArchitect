# Flow: place nodes in a region, or take them out (breakdown 16, 16.2)

```mermaid
flowchart LR
  A([Agent]) --> C[region place, region take-out]
  A --> D[code move, build-unit move, package-group join]
  subgraph Running
    C --> T[ScopeText: boxes] --> R[SystemFolderRunner.Change]
    D --> R
  end
  subgraph Api[Core.Api]
    R --> K[MoveToRegionCheckFor, or PlacementsDroppedByMove]
    K --> W[MoveToRegion, or the existing move]
    W --> S[Save]
  end
  S --> P[Print the region and dropped placements]
  W -- refused --> E[rule failure naming the node to take out first]
```
