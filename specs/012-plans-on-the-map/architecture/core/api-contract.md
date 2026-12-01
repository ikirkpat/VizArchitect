# Core.Api contract

The front ends' contract with Core (`VizArchitect.Core.Api`), plus the new port in
`VizArchitect.CodePort`. Writes return nothing (`void` / `Task`); front ends re-read on `Changed`.

## `IOpenSystem` [CHANGED]

All of today's members keep their shapes. While a plan is open, today's writes (`EditSystemDetails`,
`Add/Edit/RemoveExternalSystem`, `Add/Edit/RemoveComponent`, `Add/Edit/RemoveBuildUnit`,
`Add/RemoveIntegration`) change the plan, and `Current`, `CodeMapFor`, `Find` and `LinkTargetsFor`
read the shown system. `GenerateCode`, `RefreshAllCode`, `SetCodeGrouping` and the code location
members always act on the actual state.

| Member | Kind | Shape | Throws |
|---|---|---|---|
| `Plans` [NEW] | read | `IReadOnlyList<PlanDto>` | |
| `OpenPlanId` [NEW] | read | `ItemId?` | |
| `PlanChanges` [NEW] | read | `IReadOnlyList<PlanChangeDto>` (the open plan's tree; empty with none) | |
| `PlanningHelpFor(CodeOwnerRef owner)` [NEW] | read | `PlanningHelpDto` | `DomainRuleException` (no such owner) |
| `StartPlan(ItemId id, string title, string? description, IReadOnlyList<string> links)` [NEW] | write | `void`; opens it | `DomainRuleException`, `EditLockedException` |
| `EditPlan(ItemId currentId, ItemId id, string title, string? description, IReadOnlyList<string> links)` [NEW] | write | `void` | `DomainRuleException`, `EditLockedException` |
| `DeletePlan(ItemId id)` [NEW] | write | `void`; closes it if open | `DomainRuleException`, `EditLockedException` |
| `OpenPlan(ItemId id)` [NEW] | write (session) | `void` | `DomainRuleException` (no such plan) |
| `ClosePlan()` [NEW] | write (session) | `void` | |
| `DiscardUnsavedChanges()` [NEW] | write | `void`; drops every pending change, re-reads the system from its folder (keeping the open plan if it's still there), and lets go of the edit lock. Does nothing for a system never saved | `SystemFolderException`, `IOException` |
| `RevertPlanItem(PlanItemRef item)` [NEW] | write | `void`; also reverts everything inside it | `DomainRuleException` (no plan open, no change), `EditLockedException` |
| `MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)` [NEW] | write, plan only | `void` | `DomainRuleException`, `EditLockedException` |
| `AddCodeNode(CodeOwnerRef owner, CodeKey? parent, CodeNodeKind kind, string kindLabel, string name, string? description, IReadOnlyDictionary<string, string> details)` [NEW] | write, plan only | `void` | same |
| `EditCodeNode(CodeBoxRef node, string kindLabel, string name, string? description, IReadOnlyDictionary<string, string> details)` [NEW] | write, plan only | `void` | same |
| `MoveCodeNode(CodeBoxRef node, CodeKey? toParent)` [NEW] | write, plan only | `void` | same |
| `RemoveCodeNode(CodeBoxRef node)` [NEW] | write, plan only | `void` | same |
| `AddExternalPackage(string name, string version)` [NEW] | write, plan only | `void` | same |
| `EditExternalPackage(string key, string name, string version)` [NEW] | write, plan only | `void` | same |
| `RemoveExternalPackage(string key)` [NEW] | write, plan only | `void` | same |
| `AddIntegration` / `RemoveIntegration` [CHANGED] | write | under a plan, also take code ends ("calls", "inherits", "implements") | same |
| `LinkTargetsFor` [CHANGED] | read | under a plan, also answers for code ends | |

"Plan only" writes throw `DomainRuleException` ("Open a plan first…") with no plan open.

## DTOs

| DTO | Change | Fields |
|---|---|---|
| `PlanStatusDto` [NEW] | `readonly record struct` | `Statuses: IReadOnlyList<PlanStatus>`, `Problem: string?` |
| `PlanDto` [NEW] | `sealed record` | `Id: ItemId`, `Title: string`, `Description: string?`, `Links: IReadOnlyList<string>`, `CreatedAt: DateTimeOffset`, `UpdatedAt: DateTimeOffset` |
| `PlanChangeDto` [NEW] | `sealed record` | `Item: PlanItemRef`, `Name: string`, `KindLabel: string`, `Status: PlanStatusDto`, `What: string?` (e.g. "renamed from OrderService"), `Level: CodeScopeRef?` (where it's drawn), `Box: CodeBoxRef?`, `Children: IReadOnlyList<PlanChangeDto>` |
| `PlanItemRef` [NEW] | `readonly record struct` | `Kind: ItemKind`, `Id: ItemId?`, `ComponentId: ItemId?`, `Box: CodeBoxRef?`, `Link: IntegrationRef?`; factories `ForSystem`, `ForComponent`, `ForBuildUnit`, `ForExternalSystem`, `ForBox`, `ForLink` |
| `PlanningHelpDto` [NEW] | `sealed record` | `Kinds: IReadOnlyList<PlanningKindDto>` |
| `PlanningKindDto` [NEW] | `sealed record` | `Kind: CodeNodeKind`, `Labels: IReadOnlyList<string>`, `Details: IReadOnlyList<PlanningDetailDto>` |
| `PlanningDetailDto` [NEW] | `readonly record struct` | `Name: string`, `Label: string`, `IsList: bool` |
| `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto` [CHANGED] | | `+ PlanStatus: PlanStatusDto?` (null with no plan open) |
| `CodeBoxDto` [CHANGED] | | `+ Description: string?`, `+ Details: IReadOnlyDictionary<string, string>?` (planned code items) |

## `PlanStatus` (Domain.Common) [NEW]

`New`, `Removed`, `Modified`, `Renamed`, `Moved`, `Unchanged`.

## `ICodePlanningHelp` (CodePort) [NEW]

| Member | Shape |
|---|---|
| `AdapterId` | `ItemId` (matches an `ICodeAdapter.Id`) |
| `Help` | `CodePlanningInfo { Kinds: CodeKindHelp[] }`, `CodeKindHelp { Kind, Labels: string[], Details: CodeDetailField[] }`, `CodeDetailField { Name, Label, IsList }` |
| `KeyFor(CodeKey? parent, CodeNodeKind kind, string name, IReadOnlyDictionary<string, string> details)` | `CodeKey` |
