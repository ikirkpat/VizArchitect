# Class diagram: VizArchitect.Core

```mermaid
classDiagram
  class SoftwareSystem {
    -components
    -externalPackages
    -ownerCode : Lazy~owner to code~ [NEW]
    +CodeNodeOf(owner, key) [CHANGED]
    +CodeNodesOf(owner) [CHANGED]
    +Copy() [CHANGED]
    +Snapshot() [CHANGED]
    -SetComponent(index, component) / AddComponent… / RemoveComponentAt… [NEW]
    -SetPackage(index, package) / ReplacePackages… / AddPackage… [NEW]
  }
  class OwnerCode {
    <<NEW, private to Systems>>
    +NodesOf(owner)
    +NodeOf(owner, key)
  }
  class Component {
    +BuildUnits
  }
  class BuildUnit {
    +Code
  }
  class BuildUnitCode {
    +Nodes
    -nodesByKey : Lazy [NEW]
    +NodeOf(key) [NEW]
  }
  class ExternalPackage {
    +Key
    +Nodes
    -nodesByKey : Lazy [NEW]
    +NodeOf(key) [NEW]
  }
  class CodeNodeLookup {
    <<NEW, static>>
    +FirstByKey(nodes)
  }
  class Integration
  class PlanItemRef {
    +ParentOf(system)
  }
  class PlannedSystem {
    +StatusOf(place)
  }
  SoftwareSystem --> OwnerCode : builds on first use, drops on write
  OwnerCode --> BuildUnitCode
  OwnerCode --> ExternalPackage
  SoftwareSystem o-- Component
  Component o-- BuildUnit
  BuildUnit --> BuildUnitCode
  SoftwareSystem o-- ExternalPackage
  SoftwareSystem o-- Integration
  BuildUnitCode ..> CodeNodeLookup
  ExternalPackage ..> CodeNodeLookup
  PlannedSystem ..> PlanItemRef : walks parents
  PlanItemRef ..> SoftwareSystem : CodeNodeOf
```

- `OwnerCode` maps `CodeOwner` (a record) to a build unit's code or a package. It's built from the
  lists in order with first-wins adds, and only for build units and packages. Other owners (a
  component, a package group) keep answering "no code".
- `CodeNodeLookup.FirstByKey` holds the first-wins rule once for both owners.
- `CodeNodeOf` and `CodeNodesOf` keep their signatures. No caller changes.
