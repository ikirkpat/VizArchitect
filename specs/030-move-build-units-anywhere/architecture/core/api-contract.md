# API contract: VizArchitect.Core.Api

## Shapes

```text
BuildUnitMoveTargetsDto [NEW] sealed record (
                          IReadOnlyDictionary<ItemId, string?> RefusedReasons)  one entry per component;
                                                                                null when allowed
FindRequest [CHANGED] + IReadOnlyList<ItemKind>? Kinds = null   null: every kind (as today)
```

## `IOpenSystem`

```text
void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)            [REMOVED]

void MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)  [NEW]
     with or without a plan
     build units already in toComponentId are skipped; none left → no change, no Changed
     throws DomainRuleException  no such build unit or component; an ID or name taken in the
                                 target, or shared by two moved build units; nothing moved
     throws EditLockedException

BuildUnitMoveTargetsFor(IReadOnlyList<BuildUnitRef> buildUnits) → BuildUnitMoveTargetsDto  [NEW]
     read; changes nothing; safe from any thread (the snapshot of the last Changed)
     with or without a plan (the planned view when one is open)
     throws DomainRuleException  no such build unit

Find(FindRequest) → IReadOnlyList<FoundItemDto>                                     [CHANGED]
     only items whose kind is in request.Kinds, when set; otherwise as today
```

`ChangeSummaryDto` for a move: action "moved", kind build unit, the moved build units' names, the
target component's name.

## Unchanged, used by these flows

`RemoveBuildUnit(componentId, id)` and `RemoveItems(items)` (remove a visiting build unit),
`RevertPlanItem` (take back a planned move), `CodeMapFor` (the component level's boxes): same
shapes.
