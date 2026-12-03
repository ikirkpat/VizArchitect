# Option A: Member fields on the group entry

## Changes

| Layer | File | Change |
|---|---|---|
| Core / Planning | `PlanFields.cs` [CHANGED] | `PackagePrefix = "package."` |
| Core / Planning | `Entries/PackageGroupEntry.cs` [NEW] | fields `id`, `name`, `description`, `package.<name>` = name (present) or null (left); `Add`/`Edit` call `SoftwareSystem.AddPackageGroup` / `EditPackageGroup` / `MovePackagesToGroup` |
| Core / Planning | `PlanEntry.For` [CHANGED] | `ItemKind.PackageGroup` → `PackageGroupEntry` |
| Core / Planning | `PlanItemRef` [CHANGED] | `ForPackageGroup(id)` |
| Core / Planning | `PlanChangeTree` [CHANGED] | groups listed after packages |

## Example entry

```json
{ "change": "changed", "item": { "kind": "packageGroup", "id": "logging" },
  "fields": { "package.serilog": "Serilog", "package.nlog": null } }
```

## Trade-offs

- ✅ One change per group, as the request expects; Revert Change on the group restores its members.
- ✅ Same shape as `detail.<name>`; no new item kind.
- ⚠️ Moving a package from A to B changes two entries (A and B), and reverting only B leaves the
  package in no group until A is reverted too.

## Class diagram

```mermaid
classDiagram
  class PlanEntry {
    <<abstract>>
    Item
    Change
    Fields
  }
  class PackageGroupEntry {
    Add(shown)
    Edit(shown)
    FieldsIn(system)
  }
  class SoftwareSystem {
    AddPackageGroup()
    EditPackageGroup()
    RemovePackageGroup()
    MovePackagesToGroup()
  }
  PlanEntry <|-- PackageGroupEntry
  PackageGroupEntry ..> SoftwareSystem
```

## Flow: move a package into a group under a plan

```mermaid
flowchart LR
  subgraph Api[ApiAdapters]
    M[OpenSystemApi.MovePackagesToGroup] --> E[ApplyEdit: one PlanEdit per group touched]
  end
  subgraph Planning
    F[PlanEditor.Fold into PackageGroupEntry fields] --> O[OverlayMerge rebuilds shown system]
  end
  E --> F
```
