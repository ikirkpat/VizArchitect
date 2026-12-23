# D2 option A: Placements on their own

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` [CHANGED] | `Region`, `RegionPlacement` |
| Core / Planning | `Entries/RegionEntry.cs` [NEW] | ID, name, description, shape, color, parent, `arrangement.<part>.<level>` fields |
| Core / Planning | `Entries/RegionPlacementEntry.cs` [NEW] | item = the placed node; field `regionId` (null = in no region); applies after additions |
| Core / Planning | `PlanItemRef.cs`, `PlanFields.cs`, `PlanChangeTree.cs` [CHANGED] | the two kinds; a placement is listed under its region |

## Example entries

```json
{ "change": "changed", "item": { "kind": "region", "id": "domain" },
  "fields": { "color": "#CDE7C9", "arrangement.x.system": "120", "arrangement.rotation.system": "30" } }
{ "change": "added", "item": { "kind": "regionPlacement", "placedKind": "component", "id": "orders" },
  "fields": { "regionId": "domain" } }
```

## Trade-offs

- ✅ One node's placement can be taken back alone.
- ✅ Moving a node from one region to another is one change.
- ✅ Same shape as package group memberships.
- ⚠️ Taking back a region's move also takes back its new name or color, since they're one entry.
- ⚠️ Placing many nodes gives many lines in the change list, grouped under the region.

## Class diagram

```mermaid
classDiagram
  class PlanEntry {
    <<abstract>>
  }
  class RegionEntry {
    [NEW]
    details, parent, arrangements
  }
  class RegionPlacementEntry {
    [NEW]
    regionId
  }
  PlanEntry <|-- RegionEntry
  PlanEntry <|-- RegionPlacementEntry
  RegionEntry ..> SoftwareSystem
  RegionPlacementEntry ..> SoftwareSystem
```

## Flow: place nodes and move a region under a plan

```mermaid
flowchart LR
  subgraph Api
    P[PlaceInRegion] --> E1[One edit per node]
    A[ArrangeRegions] --> E2[One edit per region]
  end
  subgraph Planning
    F[PlanEditor.Fold] --> O[OverlayMerge: regions, then placements]
  end
  E1 --> F
  E2 --> F
```
