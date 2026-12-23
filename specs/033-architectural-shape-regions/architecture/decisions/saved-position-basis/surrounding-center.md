# D3 option A: From the surrounding region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `RegionArrangement.cs` [NEW] | level, optional center offset, rotation, optional size |
| Core / Systems | `SoftwareSystem.Regions.cs` [NEW] | arranging writes one region; nesting one elsewhere clears its saved places |
| Desktop / Map | `RegionGeometry.cs` [NEW] | adds up offsets and turns, outer to inner, to get each region's place on the map |
| CLI | `region` commands [NEW] | print and take the offset; `parent` says what it's from |

## Example

"Domain" is nested in "Application", which sits at (400, 300) turned 90°.

| Region | Saved | Drawn at |
|---|---|---|
| Application | center (400, 300), rotation 90 | (400, 300) |
| Domain | center (100, 0), rotation 0 | (400, 400) |

## Trade-offs

- ✅ Moving or turning an outer region writes and marks only that region.
- ✅ Two people moving an outer and an inner region don't undo each other's work.
- ⚠️ An agent has to know the outer region's place to work out a nested one's spot on the map.
- ⚠️ Moving a region into another one changes what its numbers mean, so its saved places are cleared
  and the drop spot is saved for the level shown.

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
    Center: offset from the parent's center
    Rotation
    Size
  }
  class RegionGeometry {
    [NEW]
    PlaceOnMap(region, parents)
    OffsetFrom(mapSpot, parent)
  }
  Region *-- RegionArrangement
  RegionGeometry ..> RegionArrangement
```

## Flow: move an outer region

```mermaid
flowchart LR
  subgraph Map
    D[Drag: outer region and all inside follow on screen] --> R[Release] --> O[RegionGeometry.OffsetFrom]
  end
  subgraph Core
    W[ArrangeRegions: one region] --> S[Changed]
  end
  O --> W
```
