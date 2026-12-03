# Flow: see a group's changes (request action 2)

```mermaid
flowchart LR
  User([Planner opens the change list or the map]) --> A
  subgraph Apps["Desktop or CLI (unchanged)"]
    A[PlanChanges / box plan status]
  end
  subgraph Planning
    A --> T["PlanChangeTree.TreeParentOf CHANGED: package in no group → GroupLeftBy"]
    A --> S["StatusOf → FindPlacesHoldingChanges CHANGED: GroupLeftBy marks the group modified"]
    T --> G["GroupLeftBy NEW: actual group → ShownPlaceOf (follows a new ID)"]
    S --> G
  end
  G --> User
```
