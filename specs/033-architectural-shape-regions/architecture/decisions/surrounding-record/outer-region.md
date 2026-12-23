# D6 option B: The outer region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `MiddleRegionId` |
| Core / Systems | `RegionArrangement.cs` [NEW] | `MiddleSize` always holds the shared edge |
| Core / Systems | `SoftwareSystem.Regions.cs` [NEW] | resizing a surrounded region writes the outer one's `MiddleSize` |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | `middle` field; `PlannedSystem` also marks the inner region modified |
| Core / Storage | `RegionFileDocument.cs` [NEW] | `middle?` |

## Example

```json
{ "id": "application", "middle": "domain",
  "arrangements": [ { "level": "system", "width": 600, "height": 600, "middleWidth": 300, "middleHeight": 300 } ] }
```

## Trade-offs

- ✅ One field can hold only one region, so "one per middle" can't be broken.
- ✅ The outer region's file shows the whole band: both edges and what's in it.
- ⚠️ A surrounded region has no size of its own, unlike every other region.
- ⚠️ Taking it out has to copy the size to the inner region, on every level.
- ⚠️ After a bad Git merge, two outer regions could name the same inner one.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    ParentId
    MiddleRegionId
  }
  class RegionArrangement {
    [NEW]
    Size: none while surrounded
    MiddleSize
  }
  Region *-- RegionArrangement
  Region --> Region : surrounds
```

## Flow: resize either region

```mermaid
flowchart LR
  A([Drag the inner region's outer edge]) --> S
  B([Drag the outer region's inner edge]) --> S
  S[ArrangeRegions: the outer region's middle size] --> C[Changed: both redraw]
```
