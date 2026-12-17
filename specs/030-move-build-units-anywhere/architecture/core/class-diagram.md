# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    MoveBuildUnit(componentId, id, to) [REMOVED]
    MoveBuildUnits(buildUnits, toComponentId) [NEW]
    BuildUnitMoveTargetsFor(buildUnits) BuildUnitMoveTargetsDto [NEW]
    Find(FindRequest) FoundItemDto[]
    RemoveBuildUnit(componentId, id)
    RemoveItems(items)
  }
  class FindRequest {
    Search, Scope, SearchesEntireSystem, Grouping
    Kinds ItemKind[]? [NEW]
  }
  class BuildUnitMoveTargetsDto {
    [NEW]
    RefusedReasons ItemId→string?
  }
  class BuildUnitRef { ComponentId, Id }

  class OpenSystemApi {
    MoveBuildUnits() [NEW]
    BuildUnitMoveTargetsFor() [NEW]
    Find() [CHANGED: passes Kinds]
  }
  class MoveBuildUnitsChange {
    [NEW] ISystemChange
    ApplyTo(system)
    FilesToWrite / FilesToDelete
    Summary: Moved, BuildUnit, names, target name
  }
  class SetPlanEntryChange { one Edit per moved build unit (ComponentId field) }
  class SoftwareSystem {
    MovesNeeded(keys, to) BuildUnitKey[] [NEW]
    MoveRefusalFor(keys, to) string? [NEW]
    MoveBuildUnits(keys, to) [NEW]
    MoveBuildUnit(componentId, id, to) [CHANGED: + RePointGroupHomes]
  }
  class BuildUnitEntry { overlay: shown.MoveBuildUnit (unchanged) }
  class ItemFinder { Find(..., kinds) [CHANGED] }
  class Integration { ends re-pointed to the new component }
  class PackageGroup { home level follows the build unit }

  OpenSystemApi ..|> IOpenSystem
  IOpenSystem --> BuildUnitMoveTargetsDto
  IOpenSystem --> FindRequest
  IOpenSystem --> BuildUnitRef
  OpenSystemApi --> MoveBuildUnitsChange : no plan
  OpenSystemApi --> SetPlanEntryChange : plan open
  OpenSystemApi --> SoftwareSystem : MoveRefusalFor, MovesNeeded (snapshot)
  OpenSystemApi --> ItemFinder
  MoveBuildUnitsChange --> SoftwareSystem
  SetPlanEntryChange --> BuildUnitEntry
  BuildUnitEntry --> SoftwareSystem
  SoftwareSystem --> Integration
  SoftwareSystem --> PackageGroup
```

Notes:

- `MoveRefusalFor` is the one rule check: no such component or build unit; an ID or name taken in
  the target by a build unit that stays, or by two moved build units. `MoveBuildUnits` calls it
  first and throws its reason, so nothing changes on a refusal. Build units already in the target
  are left out by `MovesNeeded` before either runs.
- `MoveBuildUnitsChange` files, per moved build unit, like `EditBuildUnitChange`'s ID change:
  write `ItemRef.ForBuildUnit(to, id)`, delete `ItemRef.ForBuildUnit(from, id)`; with code, write
  its code file under the new component and delete the old one; also the link files of build units
  linking to it, the code files whose code links end in it, and the package group files that
  changed.
- Under a plan, `OpenSystemApi` checks with `MoveRefusalFor` on the shown system, then records one
  `PlanEditKind.Edit` per build unit from `MovesNeeded`, as `MoveBuildUnit` did for one. An empty
  `MovesNeeded` changes nothing and raises no `Changed`.
