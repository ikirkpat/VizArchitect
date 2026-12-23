# D1 option A: In the code map

## Changes

| Layer | File | Change |
|---|---|---|
| Core / CodeMaps | `CodeScope.cs` [CHANGED] | `ForWorld()`; a region's scope is `ForBox` on the region's box |
| Core / CodeMaps | `CodeMapQuery.cs` [CHANGED] | `ShowsRegions` |
| Core / CodeMaps | `RegionPlacer.cs` [NEW] | which regions show on a level; moves placed boxes into them |
| Core / CodeMaps | `CodeMapBuilder.cs` [CHANGED] | `BuildWorldLevel`, `BuildRegionLevel`; ends lines at closed regions; region connections as saved lines |
| Core.Api | `CodeScopeRef`, `CodeMapRequest`, `CodeBoxDto` [CHANGED] | the same additions |
| Desktop | `WorldLevelViewModel`, `SystemLevelViewModel` [CHANGED] | take nesting and lines from the code map while the view is on |
| Desktop | `RegionLevelViewModel` [NEW] | an opened region |

## API contract change

| Member | Change |
|---|---|
| `CodeMapRequest` | `+ bool ShowsRegions = false` |
| `CodeScopeRef` | `+ World` |
| `CodeOwnerRef` | `+ ForRegion(ItemId)`, `ForExternalSystem(ItemId)`, `ForSystem(ItemId)` |
| `CodeBoxDto` | `+ RegionLookDto? Region` (shape, color, arrangement on this level) |

## Trade-offs

- ✅ One place decides which box a node is drawn in and where its lines end.
- ✅ `map show`, Show Only Diffs marks and roll-ups work on regions with no second code path.
- ✅ Regions follow the way package groups were built.
- ⚠️ The world level starts to need a code map; it reads one only while the view is on.
- ⚠️ `CodeMapBuilder` is already 1,300 lines, so the region work goes in its own class.

## Class diagram

```mermaid
classDiagram
  class CodeMapBuilder {
    [CHANGED]
    Build()
  }
  class RegionPlacer {
    [NEW]
    ShownOn(level)
    InRegions(boxes)
    InClosedRegion(boxKey)
  }
  class CodeMapQuery {
    [CHANGED]
    ShowsRegions
  }
  class CodeScope {
    [CHANGED]
    ForWorld()
  }
  CodeMapBuilder --> RegionPlacer
  CodeMapBuilder --> CodeMapQuery
  CodeMapQuery --> CodeScope
```

## Flow: show regions on a level

```mermaid
flowchart LR
  subgraph Callers
    L[Any map level]
    M[map show]
  end
  subgraph Api
    F[CodeMapFor: scope, ShowsRegions]
  end
  subgraph CodeMaps
    B[CodeMapBuilder: boxes for the level] --> P[RegionPlacer: nest placed boxes]
    P --> E[End lines at closed regions]
  end
  L --> F
  M --> F
  F --> B
  E -->|CodeMapDto with region boxes| F
```
