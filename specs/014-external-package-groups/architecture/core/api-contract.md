# Core.Api contract changes

`IOpenSystem` is an in-process interface, not HTTP. Writes return `void` and raise `Changed`;
rule failures throw `DomainRuleException`, a held lock throws `EditLockedException`.

## `IOpenSystem` [CHANGED]

| Member | Kind | Takes | Returns | Throws |
|---|---|---|---|---|
| `AddPackageGroup` [NEW] | write | `ItemId id, string name, string? description, IReadOnlyList<string> packageNames, CodeScopeRef? home` | `void` | `DomainRuleException`, `EditLockedException` |
| `EditPackageGroup` [NEW] | write | `ItemId currentId, ItemId id, string name, string? description` | `void` | same |
| `RemovePackageGroup` [NEW] | write | `ItemId id` | `void` | same |
| `MovePackagesToGroup` [NEW] | write | `IReadOnlyList<string> packageNames, ItemId? groupId` (null = out of their groups), `CodeScopeRef? home` | `void` | same |
| `RemoveItems` [NEW] | write | `IReadOnlyList<PlanItemRef> items` | `void` | `DomainRuleException` naming refused items (the others are removed), `EditLockedException` |
| `RevertPlanItem` [CHANGED] | write | unchanged; now also takes `PlanItemRef.ForPackageGroup(id)` (drops the group's entry and its membership entries) and `ForPackageMembership(name)` | `void` | unchanged |
| `CodeMapFor` [CHANGED] | read | unchanged (`Expanded` may hold a group box) | `CodeMapDto`, now with group boxes | unchanged |
| `Changed` [CHANGED] | event | — | `OpenSystemChangedEventArgs` `+ ChangeSummaryDto? Summary` | — |
| `FolderChanged` | event (unchanged) | — | `EventArgs` | — |
| `Current` [CHANGED] | read | — | `SystemDto` with `PackageGroups` | — |

Under a plan, every write above goes into the plan, as other writes do.

## DTOs and refs

| Type | Change | Fields |
|---|---|---|
| `PackageGroupDto` | NEW | `ItemId Id, string Name, string? Description, IReadOnlyList<string> PackageNames, PlanStatusDto? PlanStatus` |
| `SystemDto` | CHANGED | `+ IReadOnlyList<PackageGroupDto> PackageGroups` |
| `ExternalPackageDto` | CHANGED | `+ ItemId? GroupId` |
| `CodeOwnerRef` | CHANGED | `+ ItemId? PackageGroupId`; `ForPackageGroup(ItemId)` |
| `CodeBoxDto` | unchanged shape | a group box: `Ref.Owner.PackageGroupId` set, `Kind` null, `KindLabel` `«package group»`, `Ownership` `External`, `Children` = its shown packages when expanded |
| `PlanItemRef` | CHANGED | `+ string? PackageName`; `ForPackageGroup(ItemId)`, `ForPackageMembership(string name)` |
| `ChangeSummaryDto` | NEW | `ChangeAction Action, ItemKind? ItemKind, IReadOnlyList<string> ItemNames, int Count, string? TargetName, ItemId? PlanId, string? PlanTitle, int RefusedCount` |
| `PlanChangeDto` | unchanged shape | groups and memberships appear in the tree |

## Domain.Common

| Type | Change |
|---|---|
| `ItemKind` | `+ PackageGroup`, `+ PackageGroupMember` |
| `ChangeAction` [NEW] | `Added, Edited, Renamed, Removed, Moved, Linked, Unlinked, Grouped, Ungrouped, JoinedGroup, LeftGroup, Reverted, Generated, Refreshed, PlanStarted, PlanEdited, PlanDeleted, CodeLocationSet, GroupingSet, Saved` |
