# Flow: revert a package group's change (request action 1)

```mermaid
flowchart LR
  User([Planner: Revert Change on a group]) --> A
  subgraph Apps["Desktop or CLI (unchanged)"]
    A[RevertPlanItem ForPackageGroup shown id]
  end
  subgraph Api["OpenSystemApi (unchanged)"]
    A --> R[RevertPlanItemChange]
  end
  subgraph Planning
    R --> M[OverlayMerge.Build]
    M --> E["EntriesInside(group) CHANGED: group's own entry + memberships of packages in it + memberships of packages that left it (GroupLeftBy)"]
  end
  E --> K[keep the other entries]
  K --> S[(SetPlanEntries, saved to plans/id.vap)]
  S --> Ch[Changed] --> User
```

Nothing to revert only when the group has no own change and no package went in or out.
