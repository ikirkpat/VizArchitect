# D7 option A: Place and share on each sub-region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `SubRegionNumber`: set when it's a sub-region, and gives the order they were added in |
| Core / Systems | `RegionArrangement.cs` [NEW] | `Place?`, `Share?` |
| Core / Systems | `RegionDivision.cs` [NEW] | the order on a level; a place between two neighbors; equal shares |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | `subRegionNumber`, `arrangement.place.<level>`, `arrangement.share.<level>` |
| Desktop / Map | `RegionSlicer.cs` [NEW] | turns order, shares and needs into slices |

## Example

A place is a number to sort by. Putting "Orders" between places 1 and 2 saves 1.5, and nothing else
changes.

| Sub-region | Place | Share |
|---|---|---|
| Users | 1 | 0.25 |
| Orders | 1.5 | none: what it needs |
| Billing | 2 | 0.4 |

## Trade-offs

- ✅ Moving one writes one file and marks one region as modified.
- ✅ Two people adding or moving different sub-regions merge cleanly.
- ⚠️ Place numbers mean nothing by themselves; an agent sets the order with "after this one" instead.
- ⚠️ Two people can pick the same place. The order they were added in then decides, and last the ID.
- ⚠️ Dragging the border between two sub-regions writes both shares.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    ParentId
    SubRegionNumber
  }
  class RegionArrangement {
    [NEW]
    Place
    Share
  }
  class RegionDivision {
    [NEW]
    OrderOn(level)
    PlaceAfter(sibling)
    EqualShares()
  }
  Region *-- RegionArrangement
  RegionDivision ..> Region
```

## Flow: reorder a sub-region

```mermaid
flowchart LR
  D([Drag Orders between Users and Billing]) --> M[MoveSubRegion: after Users]
  M --> P[RegionDivision.PlaceAfter: 1.5] --> S[Changed: one region]
```
