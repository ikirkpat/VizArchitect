# Flow: make a package group (request 3)

```mermaid
flowchart LR
  Caller([Desktop or CLI]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.AddPackageGroup] --> P{plan open?}
    P -- no --> C[AddPackageGroupChange]
    P -- yes --> E[ApplyEdit: PackageGroupEntry Added + one PackageMembershipEntry per name]
  end
  subgraph Editing
    C --> Apply[OpenSystem.Apply: take edit lock]
    E --> Fold[SetPlanEntryChange: PlanEditor.Fold, refuse if flagged] --> Apply
  end
  subgraph Systems
    Apply --> S[SoftwareSystem.AddPackageGroup: rules, MovePackagesToGroup steals names, set home]
  end
  S --> Ch[Changed] --> Caller
  Apply -. at save .-> W[(package-groups/&lt;id&gt;.json + old groups' files, or plans/&lt;plan&gt;.vap)]
```

`AddPackageGroupChange.FilesToWrite` is the new group's file plus the files of groups that lost a
package, worked out in `ApplyTo`.
