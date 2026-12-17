# D2 option A: All targets on drag start

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `BuildUnitMoveTargetsFor(IReadOnlyList<BuildUnitRef>)` [NEW] |
| Core.Api | `BuildUnitMoveTargetsDto.cs` [NEW] | `RefusedReasons: IReadOnlyDictionary<ItemId, string?>` per component |
| Core | `OpenSystemApi.cs` | runs `SoftwareSystem.MoveBuildUnits` on a copy of the snapshot for each component |
| Desktop | `ComponentLevelViewModel.cs` | `StartBuildUnitDrag(keys)`: reads the targets in the background; `MoveVerdictFor(componentId)` |
| Desktop | `Map/MapCanvas.Dragging.cs` | asks for targets when the drag passes its threshold; draws highlight or not-allowed |

## API contract change

```text
BuildUnitMoveTargetsDto [NEW] sealed record (IReadOnlyDictionary<ItemId, string?> RefusedReasons)
                         one entry per component; null when the move there is allowed
BuildUnitMoveTargetsFor(IReadOnlyList<BuildUnitRef> buildUnits) → BuildUnitMoveTargetsDto   [NEW]
     read; changes nothing; safe from any thread (the snapshot of the last Changed)
     throws DomainRuleException  no such build unit
```

## Trade-offs

- ✅ Same pattern as `LinkTargetsFor` and `CodeMoveTargetsFor`.
- ✅ The hover look never waits once the answer is in.
- ⚠️ Until the answer arrives (a few ms), a hovered component shows only the highlight; the drop
  still checks.
- ⚠️ Works out every component, even ones the pointer never reaches.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { <<interface>> BuildUnitMoveTargetsFor(buildUnits) [NEW] }
  class BuildUnitMoveTargetsDto { [NEW] RefusedReasons }
  class ComponentLevelViewModel { StartBuildUnitDrag(keys) [NEW] MoveVerdictFor(componentId) [NEW] }
  class MapCanvas
  class BuildUnitMoveDrop { [NEW] TargetOf(dragged, point, placements, boxes) }
  MapCanvas --> BuildUnitMoveDrop
  MapCanvas --> ComponentLevelViewModel
  ComponentLevelViewModel --> IOpenSystem
  IOpenSystem --> BuildUnitMoveTargetsDto
```

## Flow

```mermaid
flowchart LR
  User([Architect]) -->|drag past threshold| Canvas[MapCanvas]
  Canvas --> Start[ComponentLevelViewModel.StartBuildUnitDrag]
  subgraph BG[background: MapActivity.RunAside]
    Targets[IOpenSystem.BuildUnitMoveTargetsFor]
  end
  Start --> Targets --> Keep[keep RefusedReasons]
  Canvas -->|pointer move| Drop[BuildUnitMoveDrop.TargetOf] --> Look{reason?}
  Look -- none --> High[highlight component]
  Look -- reason --> No[not-allowed look]
```
