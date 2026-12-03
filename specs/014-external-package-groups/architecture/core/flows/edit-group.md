# Flow: edit or rename a group (request 4.4)

```mermaid
flowchart LR
  Caller([Desktop Edit/Rename or CLI edit --new-id]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.EditPackageGroup] --> P{plan open?}
    P -- no --> C[EditPackageGroupChange]
    P -- yes --> E[ApplyEdit: PackageGroupEntry Changed, new id = renamed]
  end
  subgraph Editing
    C --> Apply[OpenSystem.Apply]
    E --> Fold[SetPlanEntryChange] --> Apply
  end
  subgraph Systems
    Apply --> S[SoftwareSystem.EditPackageGroup: ID format, unique ID and name]
  end
  S --> Ch[Changed: ItemIdChange of kind PackageGroup] --> Caller
  Apply -. at save .-> W[(write new id file, delete old one; or the plan file)]
```
