# Class diagram: VizArchitect.Core (bug 002)

```mermaid
classDiagram
  class PlannedSystem {
    Shown
    ShownPlaceOf(actualPlace)
    EntriesInside(shownPlace) CHANGED
    StatusOf(shownPlace)
    GroupLeftBy(shownPlace) NEW
    -FindPlacesHoldingChanges() CHANGED
  }
  class PlanChangeTree {
    Build(planned, actual)
    -TreeParentOf(place, planned) CHANGED
  }
  class RevertPlanItemChange {
    ApplyTo(system)
  }
  class PlanItemRef {
    ParentOf(system)
    IsInside(place, system)
  }
  class ShownPlaces {
    ShownOf(actualPlace)
  }
  class SoftwareSystem {
    GroupOfPackage(name)
    PackageGroups
  }
  class PackageGroup
  class PackageMembershipEntry
  class PlanEntry

  RevertPlanItemChange ..> PlannedSystem : EntriesInside
  PlanChangeTree ..> PlannedSystem : GroupLeftBy
  PlannedSystem --> ShownPlaces
  PlannedSystem ..> PlanItemRef : ParentOf, IsInside
  PlannedSystem ..> SoftwareSystem : actual.GroupOfPackage
  SoftwareSystem *-- PackageGroup
  PlanEntry <|-- PackageMembershipEntry
  PlannedSystem --> PlanEntry
```

**`GroupLeftBy(shownPlace)` [NEW]**: for a `PackageGroupMember` place only. Let `left` be
`actual.GroupOfPackage(name)`. Returns `ShownPlaceOf(ForPackageGroup(left.Id))` when `left` exists,
that place is a group in `Shown`, and `Shown.GroupOfPackage(name)` isn't that group; else null.

- `EntriesInside`: a pair also matches when `GroupLeftBy(pair.Place) == shownPlace`.
- `FindPlacesHoldingChanges`: adds `GroupLeftBy(changedPlace)` instead of the actual-ID group ref.
- `TreeParentOf`: a membership whose package is in no group in `Shown` takes `GroupLeftBy` as its
  parent; otherwise as today. It receives the `PlannedSystem` instead of comparing actual IDs itself.
