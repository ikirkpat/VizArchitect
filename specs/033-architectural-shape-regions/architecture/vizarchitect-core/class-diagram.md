# Core, Core.Api and Domain.Common: class diagram

One diagram for every action. Only new and changed types are shown, with the existing ones they join.

```mermaid
classDiagram
  direction LR

  class IOpenSystem {
    <<interface, CHANGED>>
    AddRegion() NEW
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
    WhatMoveDrops()
    PruneRegionPlacements(before)
    RePointRegions()
  }
  class Region {
    <<NEW>>
    Id, Name, Description
    Shape, Color
    ParentId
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
  }
  class MapLevelKey {
    <<CHANGED, was GroupHome>>
    ForWorld NEW
    ForSystem, ForComponent, ForBox
  }
  class RegionNesting {
    <<NEW>>
    IsInside(region, other)
    ConnectionsBrokenBy(move)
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
    Rectangle, Circle, Hexagon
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
  class GenerateCodeChange {
    <<CHANGED>>
    PruneRegionPlacements after merge
  }

  class PlanEntry {
    <<abstract>>
  }
  class RegionEntry {
    <<NEW>>
    details, parent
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
  }

  class CodeMapBuilder {
    <<CHANGED>>
    BuildWorldLevel NEW
    BuildRegionLevel NEW
  }
  class RegionPlacer {
    <<NEW>>
    ShownOn(level)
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
- Moving a region into another clears its saved arrangements, since they're measured from the region
  around it (D3).

**Notes**

- `GroupHome` is renamed `MapLevelKey`, since it now names any level, not only a package group's home.
- Loops, "already linked" and removal use today's rules in `SoftwareSystem.Integrations.cs`.
- A region's level is `ForBox` on the region, the way a package group's box is named today.
