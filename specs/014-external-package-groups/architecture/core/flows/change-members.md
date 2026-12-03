# Flow: move packages into or out of a group (request 4.1, 4.2, 8.3)

```mermaid
flowchart LR
  Caller([Desktop drop or CLI join/leave]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.MovePackagesToGroup names, groupId or null, home] --> P{plan open?}
    P -- no --> C[MovePackagesToGroupChange]
    P -- yes --> E[ApplyEdit: one PackageMembershipEntry per name, field groupId]
  end
  subgraph Editing
    C --> Apply[OpenSystem.Apply]
    E --> Fold[SetPlanEntryChange] --> Apply
  end
  subgraph Systems
    Apply --> S[SoftwareSystem.MovePackagesToGroup: group exists, take names out of old groups, add, set home]
  end
  S --> Ch[Changed] --> Caller
  Apply -. at save .-> W[(every touched group's file, or the plan file)]
```

A group left empty by hand stays. Under a plan, a membership entry whose group is gone is flagged.
