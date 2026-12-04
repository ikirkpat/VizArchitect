# Class diagram: VizArchitect.Core (bug 002)

```mermaid
classDiagram
  class PlannedSystem {
    Shown
    EntriesInside(shownPlace)
    StatusOf(shownPlace)
    GroupLeftBy(shownPlace) REMOVED
    -FindPlacesHoldingChanges() CHANGED
  }
  class PlanChangeTree {
    Build(planned, actual)
    -TreeParentOf(place, shown) CHANGED
  }
  class RevertPlanItemChange {
    ApplyTo(system)
  }
  class PlanItemRef {
    ParentOf(system)
    IsInside(place, system)
  }
  class SoftwareSystem {
    GroupOfPackage(name)
  }
  class PackageMembershipEntry
  class PlanEntry

  RevertPlanItemChange ..> PlannedSystem : EntriesInside
  PlanChangeTree ..> PlanItemRef : ParentOf
  PlannedSystem ..> PlanItemRef : ParentOf, IsInside
  PlanItemRef ..> SoftwareSystem : GroupOfPackage
  PlanEntry <|-- PackageMembershipEntry
  PlannedSystem --> PlanEntry
```

- `FindPlacesHoldingChanges` [CHANGED]: no longer adds the group a package left; a membership
  change marks only its parents in `Shown` (the group it's in now, then the system).
- `TreeParentOf` [CHANGED]: no special case for memberships; every item's tree parent is
  `ParentOf(shown)`, so a package in no group is listed under the system.
- `EntriesInside`: back to "the place itself or inside it in `Shown`".
- `GroupLeftBy` [REMOVED], with its tests.
