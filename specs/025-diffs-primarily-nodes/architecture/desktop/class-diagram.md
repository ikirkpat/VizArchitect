# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MainWindowViewModel {
    +IsDiffsOnly
    +ToggleDiffsOnlyCommand
    +IsPrimarilyNodes NEW
    +TogglePrimarilyNodesCommand NEW
  }
  class SystemMapViewModel {
    +IsDiffsOnly
    +IsPrimarilyNodes NEW
    +TogglePrimarilyNodes() NEW
    +ViewStateCopy() CHANGED
    +ApplyViewState() CHANGED
    -OnIsPrimarilyNodesChanged() NEW  sets every kept level
  }
  class MapViewState { +IsDiffsOnly +IsPrimarilyNodes NEW }
  class MapLevelViewModel {
    <<abstract>>
    +IsDiffsOnly
    +IsPrimarilyNodes NEW  set by SystemMapViewModel; reloads when shown
    -shownByHand
    -DiffsOnlyHiddenKeysOf() CHANGED  picks the mark in force
  }
  class MapBoxViewModel { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class WorldLevelViewModel { CHANGED passes the second mark from SystemDto / ExternalSystemDto }
  class SystemLevelViewModel { CHANGED passes the second mark from CodeMapFor boxes }
  class ComponentLevelViewModel { CHANGED passes the second mark }
  class CodeLevelViewModel { CHANGED passes the second mark }
  class MethodFlowLevelViewModel { CHANGED passes the second mark }
  class IOpenSystem { <<interface>> }

  MainWindowViewModel --> SystemMapViewModel
  SystemMapViewModel --> MapViewState
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> IOpenSystem
```

- **Views:** in `MainWindow.axaml`, `DiffsOnlyMenuItem` is replaced by `DiffsMenuItem`, a submenu
  like `LayoutMenuItem`, with `IsVisible="{Binding Session.IsPlanOpen}"`. It holds
  `ShowOnlyDiffsMenuItem` (today's check item: `IsChecked="{Binding IsDiffsOnly}"`,
  `ToggleDiffsOnlyCommand`) and `PrimarilyNodesMenuItem` (`ToggleType="CheckBox"`,
  `StaysOpenOnClick`, `IsChecked="{Binding IsPrimarilyNodes, Mode=OneWay}"`,
  `TogglePrimarilyNodesCommand`).
- **Text:** `WindowText.DiffsOnly` ("_Diffs Only") is replaced by `WindowText.Diffs` ("_Diffs"),
  `WindowText.ShowOnlyDiffs` ("Show _Only Diffs") and `WindowText.PrimarilyNodes`
  ("_Primarily Nodes").
- **Plans:** closing the plan turns `IsDiffsOnly` off, as today. `IsPrimarilyNodes` is left as it
  is.
