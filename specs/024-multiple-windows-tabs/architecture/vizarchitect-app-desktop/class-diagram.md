# Desktop class diagram

One diagram for every action. Startup builds `AppSessionViewModel` and `TabDragCoordinator`, then
a `MainWindow` (with its own `AvaloniaDialogService` and `AvaloniaToastService`) each time the
session opens a window.

```mermaid
classDiagram
  direction LR

  class AppSessionViewModel {
    [NEW]
    OpenSystem : IOpenSystem?
    Windows : MainWindowViewModel[]
    Primary : MainWindowViewModel
    Title
    Cut : SharedCodeCut
    IsReadOnly, LockBannerText
    NewSystem() OpenSystem() Save() SavePlanAs() Exit()
    EditSystem() EditSystemCodeLocation() RefreshAllCode() PickCodeEditor()
    NewPlan() OpenPlan() ClosePlan() EditPlan() DeletePlan()
    OpenWindow(from, tab) SplitToNewWindow(tab, from, point)
    CloseWindow(window) ConfirmExit()
    WindowOpened, WindowClosed
  }
  class MainWindowViewModel {
    [CHANGED: one per window]
    IsPrimary
    Session
    Map : SystemMapViewModel?
    Tabs : MapTabsViewModel
    Navigator : MapNavigator
    View commands (moved here)
    GroupByFolder() [CHANGED: window toggle]
    AddNewWindow() NewTab() CloseTab() CloseWindow()
    TakeViewStateFrom(other)
  }
  class SystemMapViewModel {
    [CHANGED]
    Level
    Grouping : CodeGrouping [CHANGED: window's own]
    View choices
    PlanChanges
    ShowTab(tab)
    LevelFor(place) PlaceOf(level)
    ViewStateCopy() ApplyViewState(copy)
    JumpTo(item, way) ShowThread(thread, way) GoTo(..., way)
  }
  class MapTabsViewModel {
    [NEW]
    Tabs : MapTabViewModel[]
    Active
    OpenTab(place, history, isInFront)
    FindOpen(place)
    Activate(tab) Close(tab) CloseOthers(tab)
    Move(tab, index) TakeOut(tab) Insert(tab, index)
    CanTakeOut(tab)
  }
  class MapTabViewModel {
    [NEW]
    Name
    History : NavigationHistory
    Place : MapPlace
    CopyHistory()
  }
  class NavigationHistory {
    [CHANGED: places, not level objects]
    Visit(place) Back() Forward() BackTo()
    Copy()
  }
  class HistoryPlace {
    [CHANGED]
    Place : MapPlace
    Name, SelectedKey, View : MapViewSpot
  }
  class MapPlace {
    [NEW]
    Kind, ComponentId, Scope, Member
    Above()
  }
  class MapNavigator {
    [NEW]
    Open(place, way, arrival)
    OpenSelectedOrCurrent(way)
  }
  class OpenWay {
    <<enum>>
    [NEW]
    InPlace NewTabBehind NewTabInFront NewWindow
  }
  class MapLevelViewModel {
    [CHANGED]
    OpenBoxCommand(BoxOpenRequest)
    box menus: Open in New Tab, Split to New Window
    ViewStateCopy() ApplyViewState()
  }
  class LevelViewState {
    [NEW]
    hidden, shownByHand, expanded, collapsed, hidden connections, flow paths
  }
  class SharedCodeCut {
    [NEW: was SystemMapViewModel.Cut]
    Cut : CodeCut?
    Targets
    Changed
  }
  class PlanChangesViewModel {
    [CHANGED]
    IsHidden [NEW]
    Width [NEW]
  }
  class FindDialogViewModel {
    [CHANGED]
    PickedWay
    grouping in FindRequest
  }
  class UnsavedWorkGuard
  class IOpenSystem {
    <<interface>>
    Core.Api
  }
  class IDialogService {
    <<interface>>
  }
  class IToastService {
    <<interface>>
  }

  class MainWindow {
    [CHANGED: every window]
    File/Edit menus visible if IsPrimary
    MapTabBar
    shortcuts in every window
  }
  class MapTabBar {
    [NEW]
    draws tabs, ×, +
    drag, slide animation
  }
  class TabDragCoordinator {
    [NEW]
    Register(window, bar)
    BarAt(screenPoint)
    Drag(tab, from)
  }
  class TabDropSpot {
    [NEW]
    IndexAt(x, tabBounds)
  }
  class TabDetachRule {
    [NEW]
    IsDetached(offset, scaling)
  }
  class OpenGesture {
    [NEW]
    WayOf(button, modifiers, clicks)
  }
  class MapCanvas {
    [CHANGED]
    BoxOpenCommand(BoxOpenRequest)
    middle-click
    CopyLayoutFrom(other, sameLevel)
  }
  class PlanChangesPanel {
    [CHANGED]
    hide to an edge strip
  }

  AppSessionViewModel "1" o-- "1..*" MainWindowViewModel
  AppSessionViewModel *-- SharedCodeCut
  AppSessionViewModel *-- UnsavedWorkGuard
  AppSessionViewModel --> IOpenSystem
  MainWindowViewModel --> AppSessionViewModel
  MainWindowViewModel *-- SystemMapViewModel
  MainWindowViewModel *-- MapTabsViewModel
  MainWindowViewModel *-- MapNavigator
  MainWindowViewModel --> IDialogService : its window's
  MainWindowViewModel --> IToastService : its window's
  MapTabsViewModel "1" *-- "1..*" MapTabViewModel
  MapTabViewModel *-- NavigationHistory
  NavigationHistory o-- HistoryPlace
  HistoryPlace --> MapPlace
  MapNavigator --> MapTabsViewModel
  MapNavigator --> AppSessionViewModel : new window
  MapNavigator --> OpenWay
  SystemMapViewModel --> MapTabsViewModel : shows Active
  SystemMapViewModel o-- MapLevelViewModel : per place
  SystemMapViewModel --> SharedCodeCut
  SystemMapViewModel *-- PlanChangesViewModel
  MapLevelViewModel --> MapNavigator : open(place, way)
  MapLevelViewModel ..> LevelViewState
  SystemMapViewModel --> IOpenSystem
  FindDialogViewModel --> IOpenSystem

  MainWindow --> MainWindowViewModel
  MainWindow *-- MapTabBar
  MainWindow *-- MapCanvas
  MainWindow *-- PlanChangesPanel
  MapTabBar --> MapTabsViewModel
  MapTabBar --> TabDragCoordinator
  MapTabBar --> TabDropSpot
  MapTabBar --> TabDetachRule
  TabDragCoordinator --> AppSessionViewModel
  MapCanvas --> OpenGesture
```

Notes:

- `SystemMapViewModel`'s level caches (`componentLevels`, `codeLevels`, `flowLevels`, world,
  system) are looked up through `LevelFor(MapPlace)`, which also makes a level the first time it's
  needed. History and tabs hold places, not level objects.
- `MainWindowViewModel` forwards the session's File and Edit commands (`Session.SaveCommand`, …),
  so every window binds its shortcuts to the same commands, menus or not.
- `PlanChangesViewModel` keeps `IsHidden` and `Width` (the drag-resize width, today kept by the
  view), so a new window can copy them.
- Removed: `MainWindowViewModel`'s File and Edit commands (moved to the session),
  `SystemMapViewModel.Cut` (moved to `SharedCodeCut`), the Edit System and Refresh All Code
  buttons, and the grouping-as-unsaved-work path (`SetCodeGrouping` call, read-only check).
