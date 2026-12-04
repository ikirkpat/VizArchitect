# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  direction TB
  class SystemMapViewModel {
    +OpenFlowLevel(box) CHANGED
    +GoBackCommand +GoForwardCommand +GoBackToCommand(place) NEW
    +BackPlaces NEW
    -OnLevelChanged: history.Visit unless moved by history CHANGED
    -pending arrival: return when it turns out gone NEW
  }
  class NavigationHistory {
    +Visit(level) +Leave(selectedKey, view)
    +Back() +Forward() +BackTo(place) +Drop(place)
    +NameCurrent(name) +CanGoBack +CanGoForward +BackPlaces
    NEW
  }
  class HistoryPlace { +Level +Name +SelectedKey +View NEW }
  class MapViewSpot { +Zoom +PanX +PanY NEW }
  class MapViewRequest { +RestoreView CHANGED }
  class MapLevelViewModel {
    +View MapViewSpot, noted by the map CHANGED
    +NoteView(spot) +RestoreView(spot) +PendingView CHANGED
    +Select(key) CHANGED
    +IsClosed CHANGED
  }
  class CodeLevelViewModel { +Open: HasFlow boxes open a flow level CHANGED }
  class MethodFlowLevelViewModel {
    +Member CodeBoxRef
    -collapsed paths
    -opened paths NEW
    +HighlightedCopyKey
    +Reload() via MapActivity
    +Toggle(node) CHANGED
    +OpenClassBox(box) NEW
    +GoneReason CHANGED
    +Select(node)
    +Drop(kind, onNode)
    +MoveStep(step, onNode)
  }
  class MapBoxViewModel { +CopyKey +Path +ClassBoxId +IsHighlighted +BranchLabel }
  class MapLineViewModel { +Label from branch +IsArrowBack }
  class BoxShape { Decision Loop TryBlock Exit ClassBox }
  class PaletteViewModel { +flow kinds on a flow level }
  class PlanItemDetailsViewModel { +for a flow step: text, uses picker }
  class FlowUsesPicker { +Search(text) via IOpenSystem.Find }
  class MapActivity { +RunInBackground() }
  class CodeEditorOpener
  class FlowTreeLayout { +Lay(root, orientation) }
  class MapCanvas { +draws flow shapes; +notes each level's view; +RestoreView CHANGED }
  class SystemMapView { +Back split button with past places, Forward button NEW }
  class MainWindow { +Alt+Left / Alt+Right; mouse back and forward buttons NEW }
  class MapText { +PlaceGone +ExternalClassBoxReason +Back +Forward CHANGED }
  class IOpenSystem
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  SystemMapViewModel --> NavigationHistory
  NavigationHistory --> HistoryPlace
  HistoryPlace --> MapLevelViewModel
  HistoryPlace --> MapViewSpot
  SystemMapViewModel --> MethodFlowLevelViewModel
  SystemMapViewModel --> CodeLevelViewModel
  MethodFlowLevelViewModel --> SystemMapViewModel : openCode
  CodeLevelViewModel --> SystemMapViewModel
  MethodFlowLevelViewModel --> MapBoxViewModel
  MethodFlowLevelViewModel --> MapLineViewModel
  MethodFlowLevelViewModel --> MapActivity
  MethodFlowLevelViewModel --> CodeEditorOpener
  MethodFlowLevelViewModel --> IOpenSystem
  MapLevelViewModel --> MapViewRequest
  MapCanvas --> MapLevelViewModel
  MapCanvas --> FlowTreeLayout
  SystemMapView --> SystemMapViewModel
  MainWindow --> SystemMapViewModel
  MapBoxViewModel --> BoxShape
  PlanItemDetailsViewModel --> FlowUsesPicker
  FlowUsesPicker --> IOpenSystem
```

- One level object per member visited, kept by `SystemMapViewModel` like code levels; it
  re-reads on `Changed` only while shown. Its `opened` and `collapsed` paths last as long as the
  level does, so a flow comes back as it was left (OQ31).
- Copies are matched by `CopyKey` from Core; the view model never works out what's a copy.
- `FlowTreeLayout` is plain math in `Map/`, unit tested, and follows View → Layout. Dragged
  positions are screen state, kept in `LevelScreenState`.
- **History (D6).** `NavigationHistory` is plain C#, with no Avalonia types, and is unit tested.
  `MapViewSpot` holds plain numbers. `MapCanvas` writes the shown level's view into
  `MapLevelViewModel.NoteView` after each pan, zoom or fit. It applies
  `MapViewRequest.RestoreView` after it has switched to the level's own `LevelScreenState`, so the
  saved view wins.
- **Gone places (D7).** A place whose level is already closed is refused before showing it. Any
  other place is shown. If its first reload finds it gone (`CodeLevelViewModel.IsScopeGone`, or
  `MethodFlowLevelViewModel.GoneReason`), the map goes back to the place it came from, with that
  place's saved view, shows `MapText.PlaceGone`, and drops the gone place. The arrival stays
  pending until the level's first good reload (its `Path` is set).
