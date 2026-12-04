# Flow: see a package taken out of a group (request action 2)

```mermaid
flowchart LR
  User([Planner opens the change list or the map]) --> A
  subgraph Apps["Desktop or CLI (unchanged)"]
    A[PlanChanges / box plan status]
  end
  subgraph Planning
    A --> T["PlanChangeTree.TreeParentOf CHANGED: ParentOf(shown): the group it's in now, else the system"]
    A --> S["StatusOf → FindPlacesHoldingChanges CHANGED: marks only the group it's in now"]
  end
  T --> User
  S --> User
```

The group a package left gets no status or listing from that package.
