# Flow: show groups and roll lines up to them (request 6, 7)

```mermaid
flowchart LR
  Caller([Desktop level or CLI map show]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.CodeMapFor request] --> Snap[ReadSnapshot: shown or planned system, CodeIndex]
  end
  subgraph CodeMaps
    Snap --> B[CodeMapBuilder.Build]
    B --> L[AddLines: far end in a package] --> G{package in a closed group?}
    G -- yes --> GB[end at the group box]
    G -- no --> PB[end at the package or its node]
    GB --> K[KindOf = PackageGroup; RollUpFor picks package reference or references]
    B --> W[InPackageGroupBoxes: wrap shown packages in their group; closed unless Expanded; empty group only on its home scope; no shown packages = not shown]
  end
  subgraph Systems
    K -. CanJoin .-> Cat[IntegrationCatalog: points allowed on PackageGroup]
  end
  W --> Map[CodeMapDto: group boxes, lines, PlanStatus] --> Caller
```

A rolled-up "package reference" line into a group never carries the missing-reference mark, as for
a package. Plan colors come from `PlannedSystem.StatusOf(PlanItemRef.ForPackageGroup(id))`.
