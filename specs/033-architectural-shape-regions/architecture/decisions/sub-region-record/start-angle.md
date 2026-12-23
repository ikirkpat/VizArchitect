# D7 option C: Start angle and share on each sub-region

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `SubRegionNumber`: set when it's a sub-region, and gives the order they were added in |
| Core / Systems | `RegionArrangement.cs` [NEW] | `Start?` (where it begins, 0 to 1), `Share?` |
| Core / Systems | `RegionDivision.cs` [NEW] | refuses overlaps; finds free space for a new one |
| Desktop / Map | `RegionSlicer.cs` [NEW] | also pushes neighbors along when one needs more room |

## Example

| Sub-region | Start | Share |
|---|---|---|
| Users | 0 | 0.25 |
| Billing | 0.6 | 0.4 |

The space from 0.25 to 0.6 stays free between them.

## Trade-offs

- ✅ Gaps can sit anywhere, and removing one leaves the others exactly where they were.
- ⚠️ Reordering, or one growing to fit its contents, moves the starts of its neighbors too, so several
  regions are written and marked as modified.
- ⚠️ Two people's changes can overlap after a merge.
- ⚠️ More rules to work out: overlaps, pushing along, and free space in several pieces.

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
    Start
    Share
  }
  class RegionDivision {
    [NEW]
    FreeSpaces(level)
    PushAlong(change)
  }
  Region *-- RegionArrangement
  RegionDivision ..> Region
```

## Flow: reorder a sub-region

```mermaid
flowchart LR
  D([Drag Orders between Users and Billing]) --> M[MoveSubRegion: a start]
  M --> P[RegionDivision.PushAlong: neighbors' new starts] --> S[Changed: every region that moved]
```
