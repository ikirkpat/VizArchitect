# D3 option B: From the map's origin

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `RegionArrangement.cs` [NEW] | level, optional map center, rotation, optional size |
| Core / Systems | `SoftwareSystem.Regions.cs` [NEW] | arranging a region also rewrites every region nested in it |
| Core / Systems | `RegionTurning.cs` [NEW] | works out nested regions' new centers when an outer one moves or turns |
| Desktop / Map | `RegionGeometry.cs` [NEW] | places outlines; no adding up |

## Example

"Domain" is nested in "Application", which sits at (400, 300) turned 90°.

| Region | Saved | Drawn at |
|---|---|---|
| Application | center (400, 300), rotation 90 | (400, 300) |
| Domain | center (400, 400), rotation 0 | (400, 400) |

## Trade-offs

- ✅ Each region's numbers say where it is, with nothing to add up. Easy for an agent to read and set.
- ✅ Nesting a region doesn't change what its numbers mean.
- ⚠️ Moving an onion's outer ring rewrites every ring, and a plan marks them all as modified.
- ⚠️ Taking back only the outer ring's move in a plan leaves the inner ones outside it.
- ⚠️ Rotation math is needed in Core as well as in the map.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    ParentId
    Arrangements
  }
  class RegionArrangement {
    [NEW]
    Level
    Center: from the map's origin
    Rotation
    Size
  }
  class RegionTurning {
    [NEW]
    NestedAfter(move)
  }
  Region *-- RegionArrangement
  RegionTurning ..> RegionArrangement
```

## Flow: move an outer region

```mermaid
flowchart LR
  subgraph Map
    D[Drag: outer region and all inside follow on screen] --> R[Release]
  end
  subgraph Core
    W[ArrangeRegions: the region] --> T[RegionTurning: every nested region] --> S[Changed]
  end
  R --> W
```
