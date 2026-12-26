# Map Window

A map window is a desktop app window onto the open [System](../map/system.md). It holds an ordered
row of [Map Tabs](map-tab.md), one of them shown, and keeps its own View choices, per-box view
actions and plan changes panel. It's either the primary window, the one the app opens with, which
has the File and Edit menus and whose closing exits the app, or a secondary window split off from
another. Every window shows the same open system and the same open [Plan](../planning/plan.md), and
the architect can change and save the system from any of them. Windows last only while the system
is open; they're never saved.

**Also known as:** "window" for short; "primary window" and "secondary window" for the two kinds.
`MainWindowViewModel` in the code, with what every window shares in `AppSessionViewModel`.

**Rules:**
- There's always exactly one primary window. A new window is never primary. Only the primary
  window has the File and Edit menus; every other way to change or save the system, such as
  editing on the map, comments and Ctrl+S, works in every window.
- Ctrl+Shift with the click that opens a node (Ctrl+Shift+double-click on the map), Ctrl+Shift+N
  and View → Add New Window open a new window, on the one selected box or else the place shown, with
  one tab. Dragging a tab about 5 mm off its tab bar, or a tab's Split to New Window, moves that tab
  into a new window. Tabs open in other windows are ignored when opening.
- A new window starts with a copy of the View choices, per-box view actions and plan changes panel
  of the window it came from, and its tab with a copy of the history of the tab shown there. If it
  opens on the same place, it starts with the same pan and zoom.
- Each window keeps its own View choices (Group Code by Folder and the
  [Architectural Shape View](architectural-shape-view.md) included), hidden and expanded
  boxes, box positions, and plan changes panel (its width, whether its tree is collapsed,
  whether it's hidden to a strip at the edge, and its change list view mode). Changing them is never unsaved work and never
  changes the system. A region's position, rotation and size are the exception: they're saved with the
  system for each level and the same in every window.
- A window not split off from another starts with the Architectural Shape View on.
- The change list view mode last picked in any window is kept on this machine; a new run of the
  app, and a window not split off from another, starts with it (Minimal until one is picked).
- The code item cut for a move is shared by every window: cut in one, it can be pasted in any, and
  Esc in any of them clears it.
- Unsaved work is shown for the whole system, never per window or per tab: every window's title
  starts with `* ` as soon as a change is made in any window.
- Closing a secondary window, by its X, Ctrl+Shift+W or closing its last tab, closes only that
  window, without asking: the system stays open in the others. Closing the primary window, or its
  last tab, asks about unsaved work and then exits the app, closing every window.
- The primary window always keeps at least one tab.
- Opening, starting or closing a system closes every secondary window and leaves the primary
  window with one tab.

**In code:**

- **UI** — `MainWindowViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`),
  with `IsPrimary` for the primary window; what every window shares (the open system, File and
  Edit, the title, the windows themselves) is `AppSessionViewModel`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`), and the shared cut item
  `SharedCodeCut` (`src/Apps/VizArchitect.App.Desktop/ViewModels/SharedCodeCut.cs`). The View
  choices and level looks a new window copies are a `MapViewState`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs`); the plan changes panel is
  `PlanChangesViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`).
  The window itself is `MainWindow` (`src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml.cs`),
  and tabs dragged between windows are carried by `TabDragCoordinator`
  (`src/Apps/VizArchitect.App.Desktop/Views/TabDragCoordinator.cs`).

**Related:**

- **has many** [Map Tab](map-tab.md) — an ordered row, one of them shown; the primary window
  always has at least one
- **shows** [System](../map/system.md) — the open system, the same one in every window
- **shows** [Plan](../planning/plan.md) — the open plan, the same one in every window
- **has one** [Change List View Mode](change-list-view-mode.md) — its own, copied to a window split
  off from it
- **has one** [Architectural Shape View](architectural-shape-view.md) — its own on/off state, copied to a
  window split off from it

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 024](../../../specs/024-multiple-windows-tabs/request.md),
`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapTabsViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/SharedCodeCut.cs`,
`src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml.cs`,
`src/Apps/VizArchitect.App.Desktop/Views/TabDragCoordinator.cs`
