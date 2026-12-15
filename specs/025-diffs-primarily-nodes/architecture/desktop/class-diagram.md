# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MainWindowViewModel {
    +IsDiffsOnly
    +ToggleDiffsOnlyCommand
    +IsPrimarilyNodes
    +TogglePrimarilyNodesCommand
    +IsShowingRemoved NEW
    +ToggleShowRemovedCommand NEW
  }
  class SystemMapViewModel {
    +IsDiffsOnly
    +IsPrimarilyNodes
    +IsShowingRemoved NEW  starts true
    +TogglePrimarilyNodes()
    +ToggleShowRemoved() NEW
    +ViewStateCopy() CHANGED
    +ApplyViewState() CHANGED
    -OnIsShowingRemovedChanged() NEW  sets every kept level
  }
  class MapViewState { +IsDiffsOnly +IsPrimarilyNodes +IsShowingRemoved NEW }
  class LevelViewState { +ShownByHand +ShownRemovedByHand NEW }
  class MapLevelViewModel {
    <<abstract>>
    +IsDiffsOnly
    +IsPrimarilyNodes
    +IsShowingRemoved NEW  set by SystemMapViewModel; on: clears shownRemovedByHand
    +TurnOnShowRemoved NEW  set by the map, for Show All Hidden
    -shownByHand
    -shownRemovedByHand NEW
    -hiddenByView CHANGED  was hiddenByDiffsOnly; Show Only Diffs and Show Removed
    -IsHiddenByDiffsOnly() CHANGED  DiffMarks.IsOutside(IsPrimarilyNodes, IsShowingRemoved)
    -RemovedHiddenKeysOf() NEW
    +ReplaceLines() CHANGED  drops wholly removed lines while Show Removed is off
    +Show() CHANGED
    -ShowConnectedNodes() CHANGED
    -ShowAllHidden() CHANGED  also turns Show Removed on
  }
  class MapBoxViewModel { +DiffMarks CHANGED +IsRemoved NEW  from PlanStatus }
  class MapLineViewModel { +PlanStatus +IsWhollyRemoved NEW }
  class WorldLevelViewModel { CHANGED passes DiffMarks from SystemDto / ExternalSystemDto }
  class SystemLevelViewModel { CHANGED passes DiffMarks from CodeMapFor boxes }
  class ComponentLevelViewModel { CHANGED passes DiffMarks }
  class CodeLevelViewModel { CHANGED passes DiffMarks }
  class MethodFlowLevelViewModel { CHANGED passes DiffMarks }
  class IOpenSystem { <<interface>> }

  MainWindowViewModel --> SystemMapViewModel
  SystemMapViewModel --> MapViewState
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel --> LevelViewState
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapLineViewModel
  MapLevelViewModel --> IOpenSystem
```

- **Hiding, in order.** Hidden keys are the union of Hide's list, the Show Only Diffs keys
  (`DiffMarks.IsOutside(...)` while `IsDiffsOnly`, minus `shownByHand`) and the Show Removed keys
  (`IsRemoved` while `!IsShowingRemoved`, minus `shownRemovedByHand`). A box hidden by both comes
  back only when it's in both sets, and `Show` / `ShowConnectedNodes` add it to each set that
  applies.
- **Lines.** `ReplaceLines` keeps today's rule (both ends on screen), and while Show Removed is off
  also drops a line with `IsWhollyRemoved`, unless one of its ends is in `shownRemovedByHand`.
  `LineFor(CodeLineDto)` copies the flag; `LineFor(IntegrationDto)` sets it from `PlanStatus`
  having Removed (one link). Flow joins are never removed, so a method flow drops only the steps.
- **Empty hint.** "Nothing in this plan changes here." shows when `IsDiffsOnly` is on and every box
  is hidden by Show Only Diffs or Show Removed. Otherwise the level's own hint (request 5.8).
- **Views:** in `MainWindow.axaml`, `DiffsMenuItem` gains `ShowRemovedMenuItem`
  (`ToggleType="CheckBox"`, `StaysOpenOnClick`, `IsChecked="{Binding IsShowingRemoved, Mode=OneWay}"`,
  `ToggleShowRemovedCommand`), after Primarily Nodes.
- **Text:** `WindowText.ShowRemoved` ("Show _Removed").
- **Plans:** closing the plan turns `IsDiffsOnly` off, as today. `IsPrimarilyNodes` and
  `IsShowingRemoved` are left as they are. With no plan open, no box or line is removed, so Show
  Removed hides nothing.
