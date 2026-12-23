# Flow: place nodes and nest regions (breakdown 4, 4.5, 4.5.1, 4.6, 4.7, 5, 6.3.1)

```mermaid
flowchart TB
  Caller([Desktop or CLI]) --> Chk
  Caller -.->|while dragging| Tg
  subgraph Api[ApiAdapters]
    Tg[RegionTargetsFor: a reason or none, per region]
    Chk[MoveToRegionCheckFor] --> D[Refusal, placements dropped, connections dropped]
    W[MoveToRegion] --> P{plan open?}
  end
  subgraph Systems
    WD[SoftwareSystem.WhatMoveDrops] --> Nest[RegionNesting]
    M[SoftwareSystem.MoveToRegion]
  end
  Chk --> WD
  Tg --> WD
  D -->|refused| Stop([Show why])
  D -->|drops something: desktop asks, CLI reports| W
  D -->|drops nothing| W
  subgraph Editing
    P -- no --> Ch[MoveToRegionChange]
  end
  subgraph Planning
    P -- yes --> En["One step: a RegionPlacementEntry per node, a RegionEntry per region, plus entries for what's dropped"]
  end
  Ch --> M --> WD
  En --> M
  M --> Done[Changed]
```

- `items` can mix nodes and regions, so one drag or one menu pick is one change.
- A sub-region moved to another region, or out, becomes an ordinary region. A surrounded region moved to
  another region, or out, leaves the middle and takes what it surrounds with it.
- Moving a hollow region moves the one it surrounds, since that one's parent is worked out from it.
- `RegionTargetsFor` also gives a reason, or none, for each hollow region's middle.
- A package box names a version; the placement keeps only the package's name.
- `regionId` null takes items out. What a node belongs to in the system never changes.

## Moving a placed node into a parent that's in a region (breakdown 4.5.1)

```mermaid
flowchart LR
  Caller([Desktop or CLI: move code, move build units, join a package group]) --> R[PlacementsDroppedByMove]
  R -->|some: desktop asks, CLI reports| W[MoveCodeNode, MoveBuildUnits or MovePackagesToGroup, as today]
  R -->|none| W
  subgraph Systems
    W --> S[Existing move rule] --> F[Drop the placements inside the new region's node]
  end
```
