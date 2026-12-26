# Architectural Shape View

The Architectural Shape View is the layer of the map that shows a system's [Regions](../map/region.md)
and the connections between them. An architect turns it on or off for each [Map Window](map-window.md)
with **View → Architectural Shape View**, to see the shape of the architecture or only the parts it's
made of. It lasts as long as its window and is never saved.

**Rules:**
- Each window has its own. A window split off from another copies that window's; any other window starts
  with it on.
- While it's off, no region or region connection is drawn, nodes are back in their usual parent boxes,
  Find doesn't find regions, and Reset Layout leaves regions alone. Nothing about the regions is changed
  or lost.
- Turning it on or off is never unsaved work and never changes the system.
- Turning it off moves a tab that shows a region to the nearest level above it.
- Picking a region's change in the plan's change list, or a comment on a region, turns it on in that
  window.
- It's part of the desktop app only. The command-line app always shows regions.

**In code:**

- **UI** — `SystemMapViewModel.IsShowingRegions`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`), copied to a new window in
  `MapViewState` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs`), and passed to each
  level as `CodeShowOptions.ShowsRegions`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeShowOptions.cs`).

**Related:**

- **belongs to** [Map Window](map-window.md) — one per window
- **shows** [Region](../map/region.md) — and the connections between them

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md),
[Request 033 architecture](../../../specs/033-architectural-shape-regions/architecture/),
`src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeShowOptions.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`
