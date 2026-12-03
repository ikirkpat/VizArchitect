# Flow: ungroup (request 5)

```mermaid
flowchart LR
  Caller([Desktop Ungroup or CLI remove]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.RemovePackageGroup] --> P{plan open?}
    P -- no --> C[RemovePackageGroupChange]
    P -- yes --> E[ApplyEdit: PackageGroupEntry Removed]
  end
  subgraph Editing
    C --> Apply[OpenSystem.Apply]
    E --> Fold[SetPlanEntryChange] --> Apply
  end
  subgraph Systems
    Apply --> S[SoftwareSystem.RemovePackageGroup: packages stay, ungrouped]
  end
  subgraph Planning
    Fold -. planned view .-> M[OverlayMerge marks group removed; it keeps its packages, drawn red]
  end
  S --> Ch[Changed] --> Caller
  Apply -. at save .-> W[(delete package-groups/&lt;id&gt;.json, or the plan file)]
```

Revert Change on the group (`RevertPlanItem(PlanItemRef.ForPackageGroup(id))`) drops its entry and
every membership entry under it, as reverting any box does.
