# Flow: the map shows plan status tags on code boxes and links (actions 1, 1.1)

```mermaid
flowchart TB
  subgraph App
    M[Map asks for a code map]
  end
  subgraph ApiAdapters
    A[OpenSystemApi.CodeMapFor on ReadSnapshot]
  end
  subgraph CodeMaps
    B[CodeMapBuilder: StatusOf per box and link]
  end
  subgraph Planning
    S["PlannedSystem.StatusOf (remembered per item)"] --> W[WholeStatusOf: walk up parents]
    W --> P[PlanItemRef.ParentOf → CodeParentOf]
  end
  subgraph Systems
    N["SoftwareSystem.CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf key [NEW]"]
  end
  M --> A --> B --> S
  P --> N
  K -->|node, parent key| P
  W -->|New / Removed / null| S --> B --> A --> M
```
