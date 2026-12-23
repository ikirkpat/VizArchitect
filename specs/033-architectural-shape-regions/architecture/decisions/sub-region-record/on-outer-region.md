# D7 option B: A list on the outer region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `SubRegions`, in the order added |
| Core / Systems | `RegionArrangement.cs` [NEW] | `Division`: an ordered list of region and share |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | the whole list as one field for each level |
| Desktop / Map | `RegionSlicer.cs` [NEW] | turns order, shares and needs into slices |

## Example

```json
{ "id": "application", "subRegions": [ "users", "orders", "billing" ],
  "arrangements": [ { "level": "system",
    "division": [ { "region": "users", "share": 0.25 }, { "region": "orders" }, { "region": "billing", "share": 0.4 } ] } ] }
```

## Trade-offs

- ✅ The order is easy to read, and one drag of a border is one write to one region.
- ⚠️ Every reorder or resize marks the outer region, not the sub-region the request says is modified.
- ⚠️ In a plan the list is one field, so taking back one sub-region's move takes back all of them.
- ⚠️ Two people dividing the same region conflict in Git.
- ⚠️ The list can name a region that's gone, so it needs cleaning up.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    SubRegions
  }
  class RegionArrangement {
    [NEW]
    Division
  }
  class DivisionPart {
    [NEW]
    RegionId
    Share
  }
  Region *-- RegionArrangement
  RegionArrangement *-- DivisionPart
```

## Flow: reorder a sub-region

```mermaid
flowchart LR
  D([Drag Orders between Users and Billing]) --> M[MoveSubRegion: after Users]
  M --> L[Rewrite the outer region's list] --> S[Changed: the outer region]
```
