# Flow: edit, rename and ungroup a group (request 4.4, 5)

```mermaid
flowchart LR
  User([Architect]) --> Menu[Group box menu]
  subgraph ViewModels
    Menu --> E[Edit] --> ED[PackageGroupDialogViewModel.ForEdit] --> A1[Accept]
    Menu --> R[Rename] --> RD[RenamePackageGroupDialogViewModel] --> A2[Accept]
    Menu --> U[Ungroup: no question]
    Menu --> Rv[Revert Change, under a plan]
  end
  subgraph Core[Core.Api]
    A1 --> C1[IOpenSystem.EditPackageGroup]
    A2 --> C1
    U --> C2[IOpenSystem.RemovePackageGroup]
    Rv --> C3[IOpenSystem.RevertPlanItem: PlanItemRef.ForPackageGroup]
  end
  C1 --> Ch[Changed] --> Re[Level reloads; an ID change keeps the box's spot via ItemIdChange]
  C2 --> Ch
  C3 --> Ch
```

A membership change listed under its group in the change list is reverted with
`RevertPlanItem(PlanItemRef.ForPackageMembership(name))`.
