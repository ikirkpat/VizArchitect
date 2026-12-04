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
    M --> E["EntriesInside(group): its own entry + memberships of packages in it now"]
  end
  E --> K["keep the rest, including packages taken out of the group"]
  K --> S[(SetPlanEntries, saved to plans/id.vap)]
  S --> Ch[Changed] --> User
```
