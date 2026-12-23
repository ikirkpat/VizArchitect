# D2 option C: Placements and arrangements on their own

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` [CHANGED] | `Region`, `RegionPlacement`, `RegionArrangement` |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | ID, name, description, shape, color, parent |
| Core / Planning | `Entries/RegionPlacementEntry.cs` [NEW] | as in option A |
| Core / Planning | `Entries/RegionArrangementEntry.cs` [NEW] | item = region + level; position, rotation, size |
| Core / Planning | `PlanItemRef.cs`, `PlanFields.cs`, `PlanChangeTree.cs` [CHANGED] | three kinds; the last two listed under the region |

## Trade-offs

- ✅ A move on one level can be taken back without losing the region's new name or color.
- ✅ The change list says apart what changed in the architecture and what only moved.
- ⚠️ A second kind of "item" that isn't a box. The change list, revert, comments and the command-line
  app's change tree all have to learn it.
- ⚠️ Rearranging a level lists one line per region moved, which can crowd out the changes that matter.

## Class diagram

```mermaid
classDiagram
  class PlanEntry {
    <<abstract>>
  }
  class RegionEntry {
    [NEW]
  }
  class RegionPlacementEntry {
    [NEW]
    regionId
  }
  class RegionArrangementEntry {
    [NEW]
    level, position, rotation, size
  }
  PlanEntry <|-- RegionEntry
  PlanEntry <|-- RegionPlacementEntry
  PlanEntry <|-- RegionArrangementEntry
```

## Flow: place nodes and move a region under a plan

```mermaid
flowchart LR
  subgraph Api
    P[PlaceInRegion] --> E1[One edit per node]
    A[ArrangeRegions] --> E2[One edit per region and level]
  end
  subgraph Planning
    F[PlanEditor.Fold] --> O[OverlayMerge: regions, arrangements, placements]
  end
  E1 --> F
  E2 --> F
```
