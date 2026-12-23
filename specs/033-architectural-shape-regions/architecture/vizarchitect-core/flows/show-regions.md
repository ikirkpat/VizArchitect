# Flow: show regions on a level (breakdown 2, 3.2, 10, 10.1, 15.1)

```mermaid
flowchart LR
  Caller([Desktop level or CLI map show]) --> A
  subgraph Api[ApiAdapters]
    A[CodeMapFor: scope, ShowsRegions] --> Snap[ReadSnapshot]
  end
  subgraph CodeMaps
    Snap --> B[CodeMapBuilder: the level's boxes, as today]
    B --> Q{ShowsRegions?}
    Q -- no --> Out[CodeMapDto, exactly as today]
    Q -- yes --> S["RegionPlacer.ShownOn: holds a box drawn here directly, or a shown region is nested in it, or nothing in it can be shown and this is its home level, or another layer of its onion is shown"]
    S --> N[RegionPlacer.InRegions: move those boxes out of their parents, nest the regions]
    N --> L{line ends inside a closed region?}
    L -- yes --> R[End it at the region]
    L -- no --> K[Keep the line]
    R --> U
  end
  subgraph Systems
    U[IntegrationCatalog.RollUpFor: depends on] 
  end
  U --> T[LineTally: join with a saved depends on, same two boxes and way] --> Out
  K --> Out
```

- **World** (`BuildWorldLevel`): the open system, the external systems, and the lines between them.
- **An opened region** (`BuildRegionLevel`): all its placed nodes, whichever level they're usually on,
  and its nested regions. The opened region itself isn't drawn.
- **Onions:** every layer shows if one does. Layers are side by side in the box list, never inside each
  other; `RegionLookDto.MiddleRegionId` says which goes in which middle.
- **Sub-regions:** they follow the ordinary rules, so those with nothing to show are left out. The outer
  region's box holds the rest, in order.
- **An opened region** shows what's in it, so what it surrounds isn't shown there.
- `RollUpFor` answers "depends on" whenever either end is a region, without asking `CanJoin`. So the
  other end can be any box, and the region points stay on regions only.
- `LineTally` already joins a rolled-up line with a saved link of the same pattern. The breakdown
  names the links' own patterns, so the hand-made part stays apart.
- A placed node inside a closed parent box isn't drawn there today, so it doesn't bring its region
  onto that level until the parent is opened.
- A region whose nodes this machine doesn't have counts as empty, so it still shows on its home level.
