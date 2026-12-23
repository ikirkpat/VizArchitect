# Core, Core.Api and Domain.Common: class diagram

One diagram for every action. Only new and changed types are shown, with the existing ones they join.

```mermaid
classDiagram
  direction LR

  class IOpenSystem {
    <<interface, CHANGED>>
    AddRegion() NEW
    AddSubRegion() NEW
    MakeSubRegion() NEW
    MoveSubRegion() NEW
    ShareRegionEqually() NEW
    SurroundRegion() NEW
    SurroundCheckFor() NEW
    EditRegion() NEW
    SetRegionColor() NEW
    RemoveRegion() NEW
    MoveToRegion() NEW
    ArrangeRegions() NEW
    ResetRegions() NEW
    MoveToRegionCheckFor() NEW
    RegionTargetsFor() NEW
    RegionRemovalCheckFor() NEW
    PlacementsDroppedByMove() NEW
    RegionColorFor() NEW
    RegionPastels NEW
  }
  class OpenSystemApi {
    <<CHANGED>>
    OpenSystemApi.Regions.cs NEW
  }

  class SoftwareSystem {
    <<CHANGED>>
    Regions NEW
    SoftwareSystem.Regions.cs NEW
    AddRegion, EditRegion, RemoveRegion
    MoveToRegion, ArrangeRegions, ResetRegions
    SurroundRegion
    AddSubRegion, MakeSubRegion
    MoveSubRegion, ShareEqually
    WhatMoveDrops()
    PruneRegionPlacements(before)
    RePointRegions()
  }
  class Region {
    <<NEW>>
    Id, Name, Description
    Shape?, IsHollow, Color
    ParentId
    MiddleRegionId
    SubRegionNumber?
    Nodes
    Arrangements
    Home
  }
  class PlacedNode {
    <<NEW>>
    ForComponent, ForBuildUnit
    ForExternalSystem
    ForPackage(name), ForPackageGroup
    ForCode
  }
  class RegionArrangement {
    <<NEW>>
    Level
    Center?
    Rotation
    Size?
    MiddleSize?
    Place?, Share?
  }
  class MapLevelKey {
    <<CHANGED, was GroupHome>>
    ForWorld NEW
    ForSystem, ForComponent, ForBox
  }
  class RegionNesting {
    <<NEW>>
    IsInside(region, other)
    ParentOf(region): through what surrounds it
    ConnectionsBrokenBy(move)
  }
  class RegionSurrounding {
    <<NEW>>
    OuterOf(region)
    LayersOf(region)
    WhyRefused(inner, outer)
  }
  class RegionDivision {
    <<NEW>>
    OrderOn(level)
    PlaceAfter(sibling)
    EqualShares()
  }
  class RegionPastelPicker {
    <<NEW>>
    Pastels
    PickFor(usedColors)
  }
  class CodeOwner {
    <<CHANGED>>
    ForRegion NEW
    ForExternalSystem NEW
    ForSystem NEW
  }
  class LinkEnd {
    <<CHANGED>>
    ForRegion NEW
  }
  class Integration
  class Component
  class BuildUnit
  class CodeNode {
    namespace, folder, file, type, member
  }
  class ExternalSystem
  class ExternalPackage
  class PackageGroup
  class OpenSystem {
    Apply(): takes the edit lock
    Save()
  }
  class EditLock
  class Plan
  class ThreadResolver {
    <<CHANGED>>
    comments on regions NEW
  }
  class IntegrationCatalog {
    <<CHANGED>>
    depends on NEW
    results in calls to NEW
    RollUpFor: a region end gives depends on
  }

  class RegionColor {
    <<NEW, Domain.Common>>
    Parse("#RRGGBB")
  }
  class RegionShape {
    <<NEW, Domain.Common>>
    Rectangle, Circle, Oval
    Triangle, Hexagon, Octagon
  }
  class ItemKind {
    <<CHANGED, Domain.Common>>
    Region NEW
    RegionPlacement NEW
  }

  class ISystemChange {
    <<interface>>
  }
  class AddRegionChange {
    <<NEW>>
  }
  class EditRegionChange {
    <<NEW>>
  }
  class RemoveRegionChange {
    <<NEW>>
  }
  class MoveToRegionChange {
    <<NEW>>
  }
  class ArrangeRegionsChange {
    <<NEW>>
  }
  class SurroundRegionChange {
    <<NEW>>
  }
  class AddSubRegionChange {
    <<NEW>>
  }
  class MakeSubRegionChange {
    <<NEW>>
  }
  class MoveSubRegionChange {
    <<NEW>>
  }
  class ShareRegionEquallyChange {
    <<NEW>>
  }
  class GenerateCodeChange {
    <<CHANGED>>
    PruneRegionPlacements after merge
  }

  class PlanEntry {
    <<abstract>>
  }
  class RegionEntry {
    <<NEW>>
    details, hollow, parent
    middle, subRegionNumber
    arrangement.part.level
  }
  class RegionPlacementEntry {
    <<NEW>>
    regionId
  }
  class PlanItemRef {
    <<CHANGED>>
    ForRegion NEW
    ForRegionPlacement NEW
  }
  class PlannedSystem {
    <<CHANGED>>
    a region is modified by its placements
    and by going in or out of a middle
    a place alone is no change
  }

  class CodeMapBuilder {
    <<CHANGED>>
    BuildWorldLevel NEW
    BuildRegionLevel NEW
  }
  class RegionPlacer {
    <<NEW>>
    ShownOn(level): whole onions
    InRegions(boxes)
    InClosedRegion(boxKey)
  }
  class CodeMapQuery {
    <<CHANGED>>
    ShowsRegions NEW
  }
  class CodeScope {
    <<CHANGED>>
    ForWorld NEW
  }

  class ISystemFolderStore {
    <<interface>>
    format version 12
  }
  class RegionFiles {
    <<NEW>>
  }
  class RegionFileDocument {
    <<NEW>>
  }

  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi ..> ISystemChange
  OpenSystemApi ..> PlanEntry
  OpenSystemApi ..> RegionPastelPicker
  OpenSystemApi ..> CodeMapBuilder
  SoftwareSystem o-- Region
  SoftwareSystem ..> RegionNesting
  SoftwareSystem ..> RegionSurrounding
  SoftwareSystem ..> RegionDivision
  RegionNesting ..> RegionSurrounding
  RegionPlacer ..> RegionSurrounding
  Region --> Region : surrounds
  SoftwareSystem o-- Integration
  Region *-- PlacedNode
  PlacedNode ..> Component : names
  PlacedNode ..> BuildUnit : names
  PlacedNode ..> CodeNode : names
  PlacedNode ..> ExternalSystem : names
  PlacedNode ..> ExternalPackage : names
  PlacedNode ..> PackageGroup : names
  OpenSystemApi ..> OpenSystem
  OpenSystem --> EditLock
  OpenSystem --> SoftwareSystem
  OpenSystem ..> ISystemFolderStore
  Plan o-- PlanEntry
  ThreadResolver ..> PlanItemRef
  Region *-- RegionArrangement
  Region ..> RegionColor
  Region ..> RegionShape
  Region ..> MapLevelKey
  RegionArrangement ..> MapLevelKey
  PlacedNode ..> CodeOwner
  Integration *-- LinkEnd
  ISystemChange <|.. AddRegionChange
  ISystemChange <|.. EditRegionChange
  ISystemChange <|.. RemoveRegionChange
  ISystemChange <|.. MoveToRegionChange
  ISystemChange <|.. ArrangeRegionsChange
  ISystemChange <|.. SurroundRegionChange
  ISystemChange <|.. AddSubRegionChange
  ISystemChange <|.. MakeSubRegionChange
  ISystemChange <|.. MoveSubRegionChange
  ISystemChange <|.. ShareRegionEquallyChange
  ISystemChange <|.. GenerateCodeChange
  ISystemChange ..> SoftwareSystem
  PlanEntry <|-- RegionEntry
  PlanEntry <|-- RegionPlacementEntry
  PlanEntry ..> PlanItemRef
  PlanItemRef ..> ItemKind
  PlannedSystem o-- PlanEntry
  CodeMapBuilder --> RegionPlacer
  CodeMapBuilder --> CodeMapQuery
  CodeMapBuilder ..> IntegrationCatalog
  CodeMapQuery --> CodeScope
  ISystemFolderStore ..> RegionFiles
  RegionFiles ..> RegionFileDocument
```

**Rules in `SoftwareSystem.Regions.cs`** (each throws `DomainRuleException` with a message for the user):

- IDs and names are unique among regions, names ignoring capitals. A name can't be blank.
- A node is placed in at most one region; placing it again takes it out of the first.
- Nothing inside a placed node can be placed elsewhere. The refusal names the node to take out first.
  "Inside" covers both of a code item's parents (namespace, and folder or file), and a package's group.
- The open system can't be placed.
- A region can't go inside itself or a region nested in it.
- Two regions, one inside the other, can't be connected.
- `MoveToRegion` drops the inner placements and the connections it breaks. `WhatMoveDrops` lists them
  beforehand, so the check and the write can't disagree.
- `RemoveRegion` removes nested regions and all their connections. Nodes go to the region around it.
  What it surrounds is kept: the region around it, if any, now surrounds that one.
- Moving a region into another clears its saved arrangements, since they're measured from the region
  around it (D3).

**Surrounding** (D6: the outer region names the inner one):

- Only a hollow region can surround, and it surrounds at most one region. A region can't surround itself,
  one nested in it, one it's inside of, or go around in a circle.
- The two share one saved size: the outer one's `MiddleSize`. A surrounded region has no saved center or
  size of its own, only a rotation measured from the outer one's.
- The inner region's parent is the outer one's. `RegionNesting.ParentOf` works it out, so moving an onion
  into a region changes only its outermost layer. A middle can be refused, or drop connections, for the
  same reasons nesting is.
- Taking a region out gives it the shared size on every level. The outer one keeps its `MiddleSize`.
  Removing the outer one, or making it solid, does the same.

**Dividing** (D7: each sub-region holds its own place and share):

- A sub-region has a `SubRegionNumber` (the order added), a parent, no shape, and is never hollow.
- `RegionDivision.OrderOn` sorts by saved place, then the number, then the ID. A new one goes last.
  `MoveSubRegion` saves a place between its new neighbors, and only on the region moved.
- Taking one out, or moving it to another region, clears its number, places and shares, and makes it a
  solid rectangle. `MakeSubRegion` needs a parent; it clears the shape, hollowness, rotation and size,
  and ends any surrounding, either way round.
- A share is more than 0 and at most 1. `ShareEqually` gives each named sub-region 1 divided by how many.

**Notes**

- `GroupHome` is renamed `MapLevelKey`, since it now names any level, not only a package group's home.
- Loops, "already linked" and removal use today's rules in `SoftwareSystem.Integrations.cs`.
- A region's level is `ForBox` on the region, the way a package group's box is named today.
