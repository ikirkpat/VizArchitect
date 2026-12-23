# D1 option B: Separate region map

## Changes

| Layer | File | Change |
|---|---|---|
| Core / CodeMaps | `RegionMapBuilder.cs` [NEW] | regions on a level, and the keys of the boxes placed in each |
| Core.Api | `IOpenSystem.RegionMapFor`, `RegionMapDto` [NEW] | the new read |
| Desktop | `RegionLayer.cs` [NEW] | merges a region map with a level's boxes and lines |
| Desktop | `WorldLevelViewModel`, `SystemLevelViewModel`, `ComponentLevelViewModel`, `CodeLevelViewModel` [CHANGED] | read both maps, then merge |
| Desktop | `RegionLevelViewModel` [NEW] | an opened region |
| CLI | `MapCommands.cs`, `OutputMapper.cs` [CHANGED] | read both maps, then merge |

## API contract change

| Member | Takes | Returns |
|---|---|---|
| `RegionMapFor` [NEW] | `CodeMapRequest` | `RegionMapDto`: regions (with nested ones), box keys per region, region connections |

## Trade-offs

- ✅ `CodeMapBuilder` and the world level's boxes stay as they are.
- ✅ Turning the view on or off only adds or drops one read.
- ⚠️ Ending lines at a collapsed region, with a joined breakdown, has to be done outside the builder,
  in both apps. That's close to the roll-up work the conventions keep out of the levels.
- ⚠️ Show Only Diffs marks and Expand Diffs come from the code map, which wouldn't know about regions.
- ⚠️ Two reads per reload that must be of the same snapshot of the system.

## Class diagram

```mermaid
classDiagram
  class RegionMapBuilder {
    [NEW]
    Build(query)
  }
  class CodeMapBuilder {
    unchanged
  }
  class RegionLayer {
    [NEW]
    Merge(boxes, lines, regionMap)
  }
  class MapLevelViewModel {
    [CHANGED]
  }
  MapLevelViewModel --> RegionLayer
  RegionLayer ..> RegionMapBuilder : RegionMapDto
  MapLevelViewModel ..> CodeMapBuilder : CodeMapDto
```

## Flow: show regions on a level

```mermaid
flowchart LR
  subgraph Callers
    L[Any map level] --> G[RegionLayer.Merge: nest boxes, re-end lines]
    M[map show] --> G2[Same merge for output]
  end
  subgraph Api
    F[CodeMapFor]
    R[RegionMapFor]
  end
  L --> F
  L --> R
  M --> F
  M --> R
  F --> G
  R --> G
```
