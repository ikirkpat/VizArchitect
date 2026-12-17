# D1 option B: List beside single

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `MoveBuildUnit` [CHANGED]: no longer plan only; `MoveBuildUnits(IReadOnlyList<BuildUnitRef>, ItemId)` [NEW] |
| Core | `OpenSystemApi.cs` | `MoveBuildUnit` calls `MoveBuildUnits` with a list of one; `MoveBuildUnits` as in option A |
| Core | `MoveBuildUnitsChange.cs` [NEW], `SoftwareSystem.cs` | as in option A |
| Desktop | `BuildUnitDialogViewModel.cs` | unchanged call |
| CLI | `BuildUnitCommands.cs` | unchanged call |

## API contract change

```text
void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)            [CHANGED]
     now with or without a plan; same as MoveBuildUnits with one build unit
void MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)  [NEW]
     as in option A
```

## Trade-offs

- ✅ Existing callers and their tests don't change.
- ⚠️ Two methods on `IOpenSystem` (and the test fake) for one rule.
- ⚠️ The single method is only a thin wrapper, which the hygiene rules discourage.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    MoveBuildUnit(componentId, id, to) [CHANGED]
    MoveBuildUnits(buildUnits, to) [NEW]
  }
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi --> MoveBuildUnitsChange : no plan
  OpenSystemApi --> SetPlanEntryChange : plan
  BuildUnitDialogViewModel --> IOpenSystem : MoveBuildUnit
  BuildUnitCommands --> IOpenSystem : MoveBuildUnit
  MoveToComponentDialogViewModel --> IOpenSystem : MoveBuildUnits
```

## Flow

```mermaid
flowchart LR
  Edit([Edit dialog / CLI]) --> Single[IOpenSystem.MoveBuildUnit] --> List
  New([Move dialog / drag]) --> List[IOpenSystem.MoveBuildUnits]
  List --> Plan{plan open?}
  Plan -- no --> Change[MoveBuildUnitsChange]
  Plan -- yes --> Entry[SetPlanEntryChange]
```
