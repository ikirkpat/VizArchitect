# Core, Core.Api and Domain.Common: class diagram

One diagram for every action in Core. Ports are shown, not their adapters.

```mermaid
classDiagram
  direction LR

  class ItemKind {
    <<enum, CHANGED>>
    PackageGroup NEW
    PackageGroupMember NEW
  }
  class ChangeAction {
    <<enum, NEW>>
    Added, Edited, Renamed, Removed, Moved, Grouped, Ungrouped, JoinedGroup, LeftGroup, Reverted, Generated, Plan..., Saved, ...
  }
  class OpenSystemChangedEventArgs {
    <<CHANGED>>
    IdChange
    Summary NEW
  }
  class ChangeSummaryDto {
    <<NEW>>
    Action
    ItemKind
    ItemNames
    Count
    TargetName
    PlanId
    PlanTitle
    RefusedCount
  }
  class ChangeSummary {
    <<NEW>>
    Action
    ItemKind
    ItemNames
    Count
    TargetName
    RefusedCount
  }

  class IOpenSystem {
    <<interface, CHANGED>>
    AddPackageGroup(id, name, description, packageNames, home) NEW
    EditPackageGroup(currentId, id, name, description) NEW
    RemovePackageGroup(id) NEW
    MovePackagesToGroup(packageNames, groupId?, home) NEW
    RemoveItems(items) NEW
    CodeMapFor(request) CHANGED
  }
  class PackageGroupDto {
    <<NEW>>
    Id
    Name
    Description
    PackageNames
    PlanStatus
  }
  class SystemDto {
    <<CHANGED>>
    PackageGroups NEW
  }
  class ExternalPackageDto {
    <<CHANGED>>
    GroupId NEW
  }
  class CodeOwnerRef {
    <<CHANGED>>
    PackageGroupId NEW
    ForPackageGroup(id) NEW
  }
  class ApiPlanItemRef["PlanItemRef (Api)"] {
    <<CHANGED>>
    PackageName NEW
    ForPackageGroup(id) NEW
    ForPackageMembership(name) NEW
  }

  class OpenSystemApi {
    <<CHANGED>>
    group writes route to changes or plan edits
    raises Changed with summary + open plan NEW
    RemoveItems builds RemoveItemsChange
  }
  class SystemMapper {
    <<CHANGED>>
    groups, package GroupId
  }

  class SoftwareSystem {
    <<CHANGED>>
    PackageGroups NEW
    AddPackageGroup() NEW
    EditPackageGroup() NEW
    RemovePackageGroup() NEW
    MovePackagesToGroup() NEW
    PrunePackageGroups() NEW
    GroupOfPackage(name) NEW
  }
  class PackageGroup {
    <<NEW>>
    Id
    Name
    Description
    PackageNames
    Home
  }
  class GroupHome {
    <<NEW>>
    ComponentId?
    Owner?
    Key?
  }
  class CodeOwner {
    <<CHANGED>>
    PackageGroupId NEW
    ForPackageGroup(id) NEW
    IsPackageGroup NEW
  }
  class IntegrationCatalog {
    <<CHANGED>>
    referrer, referenced, package allowed on PackageGroup
  }

  class OpenSystem {
    Apply(change): takes the edit lock
    Save()
    PlannedView
  }
  class ISystemChange {
    <<interface, CHANGED>>
    ApplyTo(system)
    Summary NEW
    FilesToWrite
    FilesToDelete
  }
  class AddPackageGroupChange {
    <<NEW>>
  }
  class EditPackageGroupChange {
    <<NEW>>
  }
  class RemovePackageGroupChange {
    <<NEW>>
  }
  class MovePackagesToGroupChange {
    <<NEW>>
  }
  class RemoveItemsChange {
    <<NEW>>
    wraps per-kind removals
  }
  class GenerateCodeChange {
    <<CHANGED>>
    PrunePackageGroups after merge
  }

  class PlanEntry {
    <<abstract>>
  }
  class PackageGroupEntry {
    <<NEW>>
    id, name, description
  }
  class PackageMembershipEntry {
    <<NEW>>
    groupId
  }
  class PlanItemRef {
    <<CHANGED>>
    ForPackageGroup(id) NEW
    ForPackageMembership(name) NEW
  }
  class PlanChangeTree {
    <<CHANGED>>
    groups, memberships under groups
  }
  class PlannedSystem {
    <<CHANGED>>
    StatusOf: group modified by its memberships
  }

  class CodeMapBuilder {
    <<CHANGED>>
    InPackageGroupBoxes() NEW
    InClosedGroup(placed) NEW
    KindOf: PackageGroup
  }
  class ISystemFolderStore {
    <<interface>>
  }
  class JsonSystemFolderStore {
    <<CHANGED>>
    package-groups/ folder, format 7
  }
  class PackageGroupFileDocument {
    <<NEW>>
  }
  class ItemRef {
    <<CHANGED>>
    ForPackageGroup(id) NEW
  }

  IOpenSystem ..> PackageGroupDto
  SystemDto o-- PackageGroupDto
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi ..> ISystemChange
  OpenSystemApi ..> SystemMapper
  SoftwareSystem o-- PackageGroup
  PackageGroup *-- GroupHome
  GroupHome ..> CodeOwner
  ISystemChange <|.. AddPackageGroupChange
  ISystemChange <|.. EditPackageGroupChange
  ISystemChange <|.. RemovePackageGroupChange
  ISystemChange <|.. MovePackagesToGroupChange
  ISystemChange <|.. RemoveItemsChange
  ISystemChange <|.. GenerateCodeChange
  RemoveItemsChange o-- ISystemChange
  OpenSystemApi ..> OpenSystem
  ISystemChange o-- ChangeSummary
  OpenSystemApi ..> OpenSystemChangedEventArgs
  OpenSystemChangedEventArgs o-- ChangeSummaryDto
  ChangeSummaryDto ..> ChangeAction
  ChangeSummary ..> ChangeAction
  OpenSystem ..> ISystemChange
  OpenSystem ..> SoftwareSystem
  AddPackageGroupChange ..> SoftwareSystem
  MovePackagesToGroupChange ..> SoftwareSystem
  GenerateCodeChange ..> SoftwareSystem
  PlanEntry <|-- PackageGroupEntry
  PlanEntry <|-- PackageMembershipEntry
  PackageGroupEntry ..> SoftwareSystem
  PackageMembershipEntry ..> SoftwareSystem
  PlanEntry ..> PlanItemRef
  CodeMapBuilder ..> SoftwareSystem
  CodeMapBuilder ..> IntegrationCatalog
  CodeMapBuilder ..> CodeOwner
  JsonSystemFolderStore ..|> ISystemFolderStore
  JsonSystemFolderStore ..> PackageGroupFileDocument
  ISystemChange ..> ItemRef
```

**Rules in `SoftwareSystem`** (each throws `DomainRuleException` with a user message):

- ID follows `ItemId`; IDs unique among groups; names unique ignoring capitals (`ItemName.IsSame`).
- A name can't be blank. A group made with no packages is refused; one emptied later is kept.
- A package name is in at most one group; `MovePackagesToGroup` takes it out of its old group first.
- `PrunePackageGroups` drops names with no package in the system, and removes a group only when
  that pruning empties it.
- `GroupHome` is replaced on every map-made change (`home` not null); the CLI passes null and keeps it.
  A component or build unit ID change re-points homes; a removed one leaves the home pointing at
  nothing, so an empty group shows on no level.
