# Map Tab

A map tab is one view of the open [System](../map/system.md) inside a
[Map Window](map-window.md), shown on the window's tab bar like a tab in a web browser. Each tab is
scoped into a single node (a box the architect can open, such as a component, a build unit, a
type, a region or a member's method flow) or the world view, and is named after it. It keeps its own
back/forward history, selection, pan and zoom. An architect opens tabs, switches between them,
reorders them, closes them and moves them between windows. Tabs last only while the system is
open; they're never saved.

**Also known as:** "tab" for short. `MapTabViewModel` in the code, with a window's tabs in
`MapTabsViewModel`.

**Rules:**
- A tab is named after the node it's scoped into, name only, and the world view's tab is "World".
  A tab never shows an unsaved mark; only window titles do.
- Tabs are never saved, and never kept for another system: opening, starting or closing a system
  closes every secondary window and leaves the primary window with one tab.
- A new tab opens right after the tab shown and starts with a copy of that tab's history, so Back
  in the new tab comes back to where it was opened from. If it opens on the same place, it starts
  with the same pan and zoom.
- Ctrl+T opens the one selected box in a new tab, or else the place shown, as does the + at the
  end of the tab bar (which always opens the place shown). A middle-click opens a node in a new
  tab behind the one shown; every other way shows the new tab at once.
- Opening a node already shown by a tab of the same window switches to that tab instead. Tabs in
  other windows are ignored. Breadcrumbs always open in the tab shown; their menu offers a new tab.
- A tab's × (or a middle-click on it), its menu's Close Tab, Ctrl+W and Ctrl+F4 close a tab.
  Closing a tab never asks about unsaved work, since that work belongs to the system. Closing the
  tab shown shows its right neighbour, or its left one at the end of the row.
- The primary window always keeps at least one tab: its last tab can't be detached or joined to
  another window, and closing it exits the app, asking about unsaved work first. A secondary window
  whose last tab closes or leaves closes too.
- Dragging a tab along its bar reorders it. Dragging it about 5 mm off the bar detaches it into a
  new window, as does its menu's Split to New Window. Dropping it on another window's tab bar joins
  that window: on the first half of a tab it goes before it, on the second half after it.
- A tab that moves to another window keeps its history, place, pan and zoom, and takes on the new
  window's View choices.
- When the node a tab shows stops existing, the tab moves to the nearest level above it that still
  exists.
- A tab showing a region moves to the nearest level above it when its window's Architectural Shape View is
  turned off.

**In code:**

- **UI** — `MapTabViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapTabViewModel.cs`),
  a window's ordered tabs and the one shown in `MapTabsViewModel`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapTabsViewModel.cs`); its history is a
  `NavigationHistory` (`src/Apps/VizArchitect.App.Desktop/ViewModels/NavigationHistory.cs`), its
  place a `MapPlace` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapPlace.cs`), and how a place
  opens an `OpenWay` worked out by `MapNavigator`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/`). The tab commands are on
  `MainWindowViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`)
  and moving a tab between windows on `AppSessionViewModel`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`). The tab bar is
  `MapTabBar` and dragging between windows `TabDragCoordinator`
  (`src/Apps/VizArchitect.App.Desktop/Views/`), with the detach distance in `TabDetachRule`
  (`src/Apps/VizArchitect.App.Desktop/Map/TabDetachRule.cs`).

**Related:**

- **is part of** [Map Window](map-window.md) — one of its ordered row of tabs; it can move to another
  window
- **shows** [System](../map/system.md) — one node of the open system, or the world view
- **shows** [Region](../map/region.md) — when it's opened

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 024](../../../specs/024-multiple-windows-tabs/request.md),
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapTabViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapTabsViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapNavigator.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapPlace.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/OpenWay.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/NavigationHistory.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/Views/MapTabBar.cs`,
`src/Apps/VizArchitect.App.Desktop/Views/TabDragCoordinator.cs`
