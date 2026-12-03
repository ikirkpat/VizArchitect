# Option B: One entry per membership

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `ItemKind.cs` [CHANGED] | `PackageGroup` and `PackageGroupMember` |
| Core / Planning | `Entries/PackageGroupEntry.cs` [NEW] | ID, name, description only |
| Core / Planning | `Entries/PackageMembershipEntry.cs` [NEW] | item = package name; field `groupId` (null = no group) |
| Core / Planning | `PlanItemRef` [CHANGED] | `ForPackageGroup(id)`, `ForPackageMembership(name)` |
| Core / Planning | `PlanChangeTree` [CHANGED] | membership entries listed under their group |
| Api / CLI / Desktop | `PlanItemRef` users [CHANGED] | a new item kind to show, color and revert |

## Trade-offs

- ✅ Each package's move can be reverted on its own.
- ⚠️ A new kind of "item" that isn't a box on the map; the change list, revert and the CLI's
  `changes` tree all learn it.
- ⚠️ The group is "modified" only by ripple-up from entries that aren't inside it in the domain tree.

## Class diagram

```mermaid
classDiagram
  class PlanEntry {
    <<abstract>>
  }
  class PackageGroupEntry
  class PackageMembershipEntry {
    GroupId
  }
  PlanEntry <|-- PackageGroupEntry
  PlanEntry <|-- PackageMembershipEntry
  PackageMembershipEntry ..> SoftwareSystem : MovePackagesToGroup
```

## Flow: move a package into a group under a plan

```mermaid
flowchart LR
  subgraph Api[ApiAdapters]
    M[OpenSystemApi.MovePackagesToGroup] --> E[ApplyEdit: one PlanEdit per package]
  end
  subgraph Planning
    F[PlanEditor.Fold into PackageMembershipEntry] --> O[OverlayMerge]
  end
  E --> F
```
