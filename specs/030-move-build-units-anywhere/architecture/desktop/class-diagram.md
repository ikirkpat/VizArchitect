# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class IOpenSystem { <<interface>> }

  class MapLevelViewModel {
    MoveToComponentCommand [NEW] Ctrl+M
    MoveToComponentMenuItem() [NEW]
    BuildUnitOf(box) BuildUnitRef? [NEW, virtual: null]
    SelectedBuildUnits() BuildUnitRef[]? [NEW: null unless every shown selected box is a build unit]
    MovesBuildUnitsOnDrop bool [NEW, virtual: false]
    SelectionMenuItems [CHANGED: + Move to Component…]
  }
  class ComponentLevelViewModel {
    BuildUnitOf(box) [NEW: own box or visiting build unit]
    MovesBuildUnitsOnDrop = true [NEW]
    StartBuildUnitDrag(keys) [NEW: reads targets aside]
    MoveVerdictFor(componentId) BuildUnitMoveVerdict [NEW]
    DropBuildUnits(keys, componentId) [NEW]
    RemoveRefOf(box) [CHANGED: + visiting build unit]
    RemoveBuildUnit / CanRemoveSelected [CHANGED: own or visiting]
    LevelBoxMenuItems [CHANGED: + Move to Component…]
  }
  class CodeLevelViewModel {
    BuildUnitOf(box) [NEW: other build units' boxes]
    LevelBoxMenuItems [CHANGED: + Move to Component… on build unit boxes]
  }
  class BuildUnitMoveVerdict {
    [NEW] enum: Unknown, Allowed, Refused
  }
  class MoveToComponentDialogViewModel {
    [NEW] RuleCheckedDialogViewModel
    SearchText
    Results FoundItemViewModel[]
    SelectedResult
    Accept(): MoveBuildUnits(buildUnits, picked)
  }
  class FoundItemViewModel { reused row: name, kind, context, plan status }
  class BuildUnitDialogViewModel {
    IsComponentShown [CHANGED: every Edit]
    Accept() [CHANGED: MoveBuildUnits(one)]
  }
  class MapCanvas {
    Dragging [CHANGED]
    free drag of build units inside a component box [NEW]
    drop look: highlight or not-allowed [NEW]
  }
  class BuildUnitMoveDrop {
    [NEW] static
    TargetOf(dragged, point, placements, boxes, viewedComponentId) ItemId?
  }
  class SystemMapView { KeyBinding Ctrl+M → Level.MoveToComponentCommand [NEW] }
  class AvaloniaDialogService { CreateDialogFor [CHANGED: + MoveToComponentDialog] }
  class MoveToComponentDialog { [NEW] view, laid out like FindDialog }
  class MapText { MoveToComponent [NEW] }
  class DialogText { MoveToComponentTitle, placeholder, hint [NEW] }

  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel --> MoveToComponentDialogViewModel : opens via IDialogService
  MoveToComponentDialogViewModel --> FoundItemViewModel
  MoveToComponentDialogViewModel --> IOpenSystem : Find, MoveBuildUnits
  BuildUnitDialogViewModel --> IOpenSystem : MoveBuildUnits
  ComponentLevelViewModel --> IOpenSystem : BuildUnitMoveTargetsFor, MoveBuildUnits, RemoveBuildUnit
  ComponentLevelViewModel --> BuildUnitMoveVerdict
  MapCanvas --> BuildUnitMoveDrop
  MapCanvas --> ComponentLevelViewModel
  SystemMapView --> MapLevelViewModel
  AvaloniaDialogService --> MoveToComponentDialog
  MoveToComponentDialog --> MoveToComponentDialogViewModel
```

Notes:

- A **visiting** build unit's box on a component's level is a code box whose `Node` is
  `CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(otherComponent, id))`; an own build unit's box
  has `Id`. `BuildUnitOf` turns either into a `BuildUnitRef`.
- A component's box shown on a level is `CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(id))`;
  `BuildUnitMoveDrop` reads the component's ID from it.
- `BuildUnitMoveDrop.TargetOf` returns null (only reposition) unless every dragged box is a build
  unit. Released inside a component's box (the smallest one under the pointer), the target is that
  component; released on empty space, the viewed component; anywhere else (another build unit, a
  package, a label line), null. If every dragged build unit is already in the target, null.
- Build units dragged out of a component's box move freely, as grouped packages do today
  (`DragFree`, then `ForgetFreeSpots`).
- The verdicts are read through `MapActivity.RunAside`, so the drag isn't blocked and the map isn't
  busy. Until they arrive, `MoveVerdictFor` is `Unknown`: the target is highlighted only.
- The "viewed component" highlight is a blue frame just inside the map's edge; another component's
  box gets the blue outline code drops use. Refused uses the not-allowed look linking uses.
