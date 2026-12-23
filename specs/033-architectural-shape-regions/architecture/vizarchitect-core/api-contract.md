# Core.Api contract changes

`IOpenSystem` is an in-process interface, not HTTP. Writes return `void` and raise `Changed`.
"Change errors" means `DomainRuleException` and `EditLockedException`. Under a plan, every write here
goes into the plan.

## `IOpenSystem` [CHANGED]

| Member | Kind | Takes | Returns | Throws |
|---|---|---|---|---|
| `AddRegion` [NEW] | write | `ItemId id, string name, string? description, RegionShape shape, bool isHollow, RegionColor? color, ItemId? parentId, ItemId? surroundedById, CodeScopeRef level, RegionArrangementDto? arrangement` (a parent or a surrounding region, not both) | `void` | change errors |
| `AddSubRegion` [NEW] | write | `ItemId id, string name, string? description, RegionColor? color, ItemId parentId, CodeScopeRef level` | `void` | change errors |
| `MakeSubRegion` [NEW] | write | `ItemId id` | `void` | change errors |
| `MoveSubRegion` [NEW] | write | `ItemId id, ItemId? afterId` (null = first)`, CodeScopeRef level` | `void` | change errors |
| `ShareRegionEqually` [NEW] | write | `ItemId id, CodeScopeRef level, IReadOnlyList<ItemId>? subRegionIds` (null = all on the level) | `void` | change errors |
| `SurroundRegion` [NEW] | write | `ItemId id, ItemId? outerId` (null = out of the middle)`, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places` | `void` | change errors |
| `SurroundCheckFor` [NEW] | read | `ItemId id, ItemId? outerId` | `MoveToRegionCheckDto` | `DomainRuleException` |
| `EditRegion` [NEW] | write | `ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color` (null shape for a sub-region) | `void` | change errors |
| `SetRegionColor` [NEW] | write | `ItemId id, RegionColor color` | `void` | change errors |
| `RemoveRegion` [NEW] | write | `ItemId id` | `void` | change errors |
| `MoveToRegion` [NEW] | write | `IReadOnlyList<CodeBoxRef> items, ItemId? regionId` (null = out), `CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places` | `void` | change errors |
| `ArrangeRegions` [NEW] | write | `CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places` | `void` | change errors |
| `ResetRegions` [NEW] | write | `CodeScopeRef level, IReadOnlyList<ItemId>? regionIds` (null = all on the level) | `void` | change errors |
| `MoveToRegionCheckFor` [NEW] | read | `IReadOnlyList<CodeBoxRef> items, ItemId? regionId` | `MoveToRegionCheckDto` | `DomainRuleException` |
| `RegionTargetsFor` [NEW] | read | `IReadOnlyList<CodeBoxRef> items` | `RegionTargetsDto` | `DomainRuleException` |
| `RegionRemovalCheckFor` [NEW] | read | `IReadOnlyList<ItemId> regionIds` | `RegionRemovalCheckDto` | `DomainRuleException` |
| `PlacementsDroppedByMove` [NEW] | read | `IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent` | `IReadOnlyList<PlacementDto>` | `DomainRuleException` |
| `RegionColorFor` [NEW] | read | `CodeScopeRef level` | `RegionColor` | — |
| `RegionPastels` [NEW] | read | — | `IReadOnlyList<RegionColor>` | — |
| `CodeMapFor` [CHANGED] | read | request gains regions and two scopes | `CodeMapDto`, with region boxes and lines | unchanged |
| `SourcePointsOn`, `LinkTargetsFor`, `AddIntegration`, `RemoveIntegration` [CHANGED] | — | also take region ends | unchanged | unchanged |
| `RemoveItems`, `RevertPlanItem` [CHANGED] | write | also take region and placement refs | `void` | unchanged |
| `Find` [CHANGED] | read | request gains regions | unchanged | unchanged |
| `Current`, `PlanChanges` [CHANGED] | read | — | now with regions | — |

`Save`, `Changed`, `ThreadsOn` and `StartThread` keep their shapes and now cover regions.

## DTOs and refs

| Type | Change | Fields |
|---|---|---|
| `RegionDto` | NEW | `ItemId Id, string Name, string? Description, RegionShape? Shape, bool IsHollow, bool IsSubRegion, RegionColor Color, ItemId? ParentId, ItemId? SurroundedById, ItemId? MiddleRegionId, IReadOnlyList<PlacementDto> Placements, IReadOnlyList<RegionPlacementOnLevelDto> Levels, PlanStatusDto? PlanStatus` |
| `RegionPlacementOnLevelDto` | NEW | `CodeScopeRef Level, RegionArrangementDto Arrangement, int? Order` (a sub-region's, from 1) |
| `RegionArrangementDto` | NEW | `double? X, double? Y, double? Rotation, double? Width, double? Height, double? MiddleWidth, double? MiddleHeight, double? Share` |
| `RegionPlaceDto` | NEW | `ItemId RegionId, RegionArrangementDto Arrangement` |
| `PlacementDto` | NEW | `CodeBoxRef Node, string Name, string KindLabel, ItemId RegionId, string RegionName, bool IsOnThisMachine` |
| `MoveToRegionCheckDto` | NEW | `string? RefusedReason, IReadOnlyList<PlacementDto> PlacementsDropped, IReadOnlyList<IntegrationDto> ConnectionsDropped` |
| `RegionTargetsDto` | NEW | `IReadOnlyDictionary<ItemId, string?> RefusedReasons, IReadOnlyDictionary<ItemId, string?> MiddleRefusedReasons` |
| `RegionRemovalCheckDto` | NEW | `IReadOnlyList<RegionDto> NestedRegions, IReadOnlyList<IntegrationDto> Connections` |
| `RegionLookDto` | NEW | `RegionShape? Shape, bool IsHollow, RegionColor Color, RegionArrangementDto Arrangement, int? SubRegionOrder, ItemId? MiddleRegionId` |
| `SystemDto` | CHANGED | `+ IReadOnlyList<RegionDto> Regions` |
| `CodeBoxDto` | CHANGED | `+ RegionLookDto? Region` |
| `CodeMapRequest` | CHANGED | `+ bool ShowsRegions = false` |
| `FindRequest` | CHANGED | `+ bool ShowsRegions = false` |
| `CodeScopeRef` | CHANGED | `+ bool IsWorld`; `World` |
| `CodeOwnerRef` | CHANGED | `+ ItemId? RegionId, ItemId? ExternalSystemId, ItemId? SystemId`; `ForRegion`, `ForExternalSystem`, `ForSystem` |
| `LinkEndRef` | CHANGED | `ForRegion(ItemId)` |
| `PlanItemRef` | CHANGED | `ForRegion(ItemId)`, `ForRegionPlacement(CodeBoxRef)` |

In `ArrangeRegions` and `MoveToRegion`, an arrangement replaces the region's saved one for that level.
A null field means "automatic": placed by the layout, not turned, or fitted to its contents. For a
surrounded region, `Width` and `Height` are saved as the middle size of the one around it (D6), and
giving it an `X` and `Y` takes it out of the middle. `Share` is only for sub-regions, from 0 to 1. A
sub-region takes no position, rotation or size, and its order is only changed with `MoveSubRegion`.

## Domain.Common

| Type | Change |
|---|---|
| `RegionColor` [NEW] | value type; `Parse("#RRGGBB")` |
| `RegionShape` [NEW] | `Rectangle, Circle, Oval, Triangle, Hexagon, Octagon` |
| `ItemKind` | `+ Region, RegionPlacement` |
| `ChangeAction` | `+ PlacedInRegion, TakenOutOfRegion, PutInMiddle, TakenOutOfMiddle, MadeSubRegion, Reordered, SharedEqually, Arranged, LayoutReset` |
| `IntegrationIcon` | `+ DependsOn, ResultsInCalls` |

## Integration catalog

| Pattern | Source point | Target point | Blocks loops |
|---|---|---|---|
| `depends-on` [NEW] | `dependent-region` | `needed-region` | yes |
| `results-in-calls-to` [NEW] | `calling-region` | `called-region` | no |

All four points are on regions only, automatically.
