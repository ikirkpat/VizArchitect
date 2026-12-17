# D1 option A: One list method

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `MoveBuildUnit` [REMOVED]; `MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)` [NEW] |
| Core | `OpenSystemApi.cs` | `MoveBuildUnits`: no plan → `MoveBuildUnitsChange`; plan → check on a copy, then `SetPlanEntryChange` with one edit per moved build unit |
| Core | `Editing/Changes/MoveBuildUnitsChange.cs` [NEW] | applies the domain move; files to write and delete, like an ID change |
| Core | `Systems/SoftwareSystem.cs` | `MoveBuildUnits` [NEW]: skip ones already there, check all, then move each |
| Desktop | `BuildUnitDialogViewModel.cs` | calls `MoveBuildUnits([one], to)` |
| CLI | `BuildUnitCommands.cs` | calls `MoveBuildUnits([one], to)` |
| Tests | fakes and tests that name `MoveBuildUnit` | renamed to `MoveBuildUnits` |

## API contract change

```text
void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)            [REMOVED]
void MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)  [NEW]
     with or without a plan; build units already in toComponentId are skipped
     throws DomainRuleException  no such build unit or component; an ID or name taken in the
                                 target (or by two moved ones); nothing moved
     throws EditLockedException
```

## Trade-offs

- ✅ One move rule, one way in.
- ✅ Edit dialog and command-line move follow the exact same rule as the new ways.
- ⚠️ Every caller and test of `MoveBuildUnit` changes (4 callers, about 6 tests).

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    MoveBuildUnits(buildUnits, toComponentId) [NEW]
  }
  class OpenSystemApi
  class MoveBuildUnitsChange { [NEW] ApplyTo(system) }
  class SoftwareSystem { MoveBuildUnits(keys, to) [NEW] MoveBuildUnit(...) }
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi --> MoveBuildUnitsChange : no plan
  OpenSystemApi --> SetPlanEntryChange : plan
  MoveBuildUnitsChange --> SoftwareSystem
  BuildUnitDialogViewModel --> IOpenSystem
  BuildUnitCommands --> IOpenSystem
  MoveToComponentDialogViewModel --> IOpenSystem
```

## Flow

```mermaid
flowchart LR
  Caller([Edit dialog / Move dialog / drag / CLI]) --> API[IOpenSystem.MoveBuildUnits list, to]
  API --> Plan{plan open?}
  Plan -- no --> Change[MoveBuildUnitsChange → SoftwareSystem.MoveBuildUnits]
  Plan -- yes --> Copy[SoftwareSystem.MoveBuildUnits on a copy] --> Entry[SetPlanEntryChange: one edit per moved unit]
  Change --> Changed[Changed → reload, toast]
  Entry --> Changed
```
