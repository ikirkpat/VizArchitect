# D2 option B: One check per hover

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `BuildUnitMoveCheckFor(IReadOnlyList<BuildUnitRef>, ItemId toComponentId)` [NEW] → `string?` refused reason |
| Core | `OpenSystemApi.cs` | runs `SoftwareSystem.MoveBuildUnits` on a copy of the snapshot |
| Desktop | `ComponentLevelViewModel.cs` | `CheckBuildUnitDrop(keys, componentId)`: asks in the background, keeps answers per component for this drag |
| Desktop | `Map/MapCanvas.Dragging.cs` | asks when the pointer enters a new component; redraws when the answer comes |

## API contract change

```text
string? BuildUnitMoveCheckFor(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId)   [NEW]
     read; changes nothing; safe from any thread; null when allowed
     throws DomainRuleException  no such build unit or component
```

## Trade-offs

- ✅ Works out only the components the pointer reaches.
- ⚠️ A new pattern beside `LinkTargetsFor` and `CodeMoveTargetsFor`.
- ⚠️ Each new component hovered shows a short moment with no verdict; fast drags may send
  several reads that are already out of date.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { <<interface>> BuildUnitMoveCheckFor(buildUnits, to) [NEW] }
  class ComponentLevelViewModel { CheckBuildUnitDrop(keys, componentId) [NEW] }
  MapCanvas --> BuildUnitMoveDrop
  MapCanvas --> ComponentLevelViewModel
  ComponentLevelViewModel --> IOpenSystem
```

## Flow

```mermaid
flowchart LR
  User([Architect]) -->|pointer enters component| Canvas[MapCanvas]
  Canvas --> Drop[BuildUnitMoveDrop.TargetOf] --> Ask[ComponentLevelViewModel.CheckBuildUnitDrop]
  subgraph BG[background]
    Check[IOpenSystem.BuildUnitMoveCheckFor]
  end
  Ask --> Check --> Look{reason?}
  Look -- none --> High[highlight]
  Look -- reason --> No[not-allowed look]
```
