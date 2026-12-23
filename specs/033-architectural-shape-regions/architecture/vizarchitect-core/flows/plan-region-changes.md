# Flow: plan, show and take back region changes (breakdown 13)

```mermaid
flowchart LR
  W([Any region write with a plan open]) --> E
  subgraph Api[ApiAdapters]
    E[ApplyEdit: SetPlanEntryChange, one step]
    PC[PlanChanges]
    RV[RevertPlanItem: region, placement or link]
  end
  subgraph Planning
    E --> F[PlanEditor.Fold into RegionEntry, RegionPlacementEntry or link entry]
    F --> O[OverlayMerge: regions, then placements last]
    O --> Fit{fits the actual state?}
    Fit -- no --> Flag[Flagged with a reason, left out]
    Fit -- yes --> PS[PlannedSystem.StatusOf: region modified, node not]
    PS --> Tree[PlanChangeTree: placements under their region]
    Flag --> Tree
    RV --> F
  end
  Tree --> PC
```

- Moving a node from one region to another marks both regions modified.
- **Middles:** the outer region's entry holds the `middle` field. `PlannedSystem` marks both regions
  modified, though only the outer one has an entry. Reverting it puts both back.
- **Reordering isn't a change** (D7): the new place is a field on the sub-region's entry, so it's saved
  and shown. `PlannedSystem` leaves places out of its statuses, and an entry holding nothing else out of
  `ChangedPlaces`, so the change list, colors and Show Only Diffs all skip it. Reverting the region's
  other changes keeps the place.
- A new region ID in the plan carries the placement entries that name it, as package groups do.
- Reverting a region's entry also takes back its placements, as for a package group.
- `PlanChangeDto.Level` for a region is a level it shows on: its home level if it shows there, or the
  first level showing one of its nodes.
- Comments on a region use `PlanItemRef.ForRegion`; `ThreadResolver` learns the new kind.
