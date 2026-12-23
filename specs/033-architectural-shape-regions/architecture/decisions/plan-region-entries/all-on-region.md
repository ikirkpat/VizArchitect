# D2 option B: All on the region

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` [CHANGED] | `Region` |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | details, parent, `arrangement.<part>.<level>` and `node.<ref>` fields |
| Core / Planning | `PlanItemRef.cs`, `PlanFields.cs`, `PlanChangeTree.cs` [CHANGED] | the one kind |

## Example entry

```json
{ "change": "changed", "item": { "kind": "region", "id": "domain" },
  "fields": { "node.component:orders": "present", "arrangement.x.system": "120" } }
```

## Trade-offs

- ✅ One line per region in the change list; the smallest change to the planning code.
- ✅ No item kind that isn't a box on the map.
- ⚠️ One node's placement can't be taken back alone.
- ⚠️ Moving a node between regions changes two entries. Taking back only one leaves the node in both
  or neither until the other is taken back.
- ⚠️ A node that's gone flags the whole region's entry, so its other changes leave the planned view too.

## Class diagram

```mermaid
classDiagram
  class PlanEntry {
    <<abstract>>
  }
  class RegionEntry {
    [NEW]
    details, parent, arrangements, nodes
  }
  PlanEntry <|-- RegionEntry
  RegionEntry ..> SoftwareSystem
```

## Flow: place nodes and move a region under a plan

```mermaid
flowchart LR
  subgraph Api
    P[PlaceInRegion] --> E1[One edit per region touched]
    A[ArrangeRegions] --> E2[One edit per region]
  end
  subgraph Planning
    F[PlanEditor.Fold into RegionEntry] --> O[OverlayMerge]
  end
  E1 --> F
  E2 --> F
```
