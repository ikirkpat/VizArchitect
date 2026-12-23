# D6 option C: Both

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Systems | `Region.cs` [NEW] | `SurroundedById` and `MiddleRegionId` |
| Core / Systems | `RegionArrangement.cs` [NEW] | `Size` and `MiddleSize`, both always saved |
| Core / Systems | `SoftwareSystem.Regions.cs` [NEW] | every write changes both regions |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | both fields; two entries per change |
| Core / Storage | `RegionFiles.cs` [NEW] | checks the two agree when opening |

## Trade-offs

- ✅ Either file tells the whole story.
- ✅ Both regions get a plan entry, so "both are modified" needs no special rule.
- ⚠️ The two can disagree after a Git merge, or when only one of them is reverted in a plan.
- ⚠️ Opening needs a rule for which one wins.

## Class diagram

```mermaid
classDiagram
  class Region {
    [NEW]
    SurroundedById
    MiddleRegionId
  }
  class RegionArrangement {
    [NEW]
    Size
    MiddleSize
  }
  Region *-- RegionArrangement
  Region --> Region : surrounded by
  Region --> Region : surrounds
```

## Flow: resize either region

```mermaid
flowchart LR
  A([Drag the shared edge]) --> S[ArrangeRegions: both regions, the same size] --> C[Changed]
  O([Open]) --> K{sizes agree?}
  K -- no --> X[SystemFolderException, or pick one]
```
