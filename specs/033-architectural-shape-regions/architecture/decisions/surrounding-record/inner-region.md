# D6 option A: The inner region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `SurroundedById` |
| Core / Systems | `RegionArrangement.cs` [NEW] | `MiddleSize`, used only while the middle is empty |
| Core / Systems | `SoftwareSystem.Regions.cs` [NEW] | `SurroundRegion`; taking a region out copies its size to the outer one's `MiddleSize` |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | `surroundedBy` field; `PlannedSystem` also marks the outer region modified |
| Core / Storage | `RegionFileDocument.cs` [NEW] | `surroundedBy?` |

## Example

```json
{ "id": "domain", "surroundedBy": "application",
  "arrangements": [ { "level": "system", "width": 300, "height": 300 } ] }
```

Dragging Application's inner edge writes Domain's size.

## Trade-offs

- ✅ The shared edge is one number, so it can't disagree with itself.
- ✅ Reads like nesting: the inner region names the one around it.
- ⚠️ Dragging the outer region's inner edge marks the inner region as modified.
- ⚠️ After a bad Git merge, two regions could name the same outer one. Opening has to check for that.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    ParentId
    SurroundedById
  }
  class RegionArrangement {
    [NEW]
    Size
    MiddleSize: only while empty
  }
  Region *-- RegionArrangement
  Region --> Region : surrounded by
```

## Flow: resize either region

```mermaid
flowchart LR
  A([Drag the inner region's outer edge]) --> S
  B([Drag the outer region's inner edge]) --> S
  S[ArrangeRegions: the inner region's size] --> C[Changed: both redraw]
```
