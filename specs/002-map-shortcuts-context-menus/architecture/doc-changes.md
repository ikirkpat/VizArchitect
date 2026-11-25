# Architecture doc changes

No new service, module or test suite. `services.md`, `service-level-diagram.md` and
`external-dependencies.md` don't change: no new project, data store or package.

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → The screen.** Replace the bullet "Actions on the open system are buttons
above the map." with:

- **The map is driven by the mouse and keyboard.** Drag empty space to pan, scroll to zoom around
  the pointer, drag a box to move it. Zoom, pan and box positions are screen state only: never
  saved, kept while the system stays open, reset when another system opens.
- **Actions on what's under the pointer are in right-click menus.** Right-clicking empty space
  opens the menu for the map level shown (at the System level: Add component, and a new box goes
  where you right-clicked). Right-clicking an item selects it and opens its menu (for a
  component: Edit, Rename, Remove). Each later map level follows the same pattern.
- **Actions on the open system itself stay as buttons above the map** (Edit system, Code
  location).
- **The selected item is removed with Delete or Backspace**, which asks first, as the menu's
  Remove does.
- **File menu items have shortcuts** using the platform's command key (Ctrl on Windows and Linux,
  Cmd on macOS): New system (N), Open system (O), Save (S). The menu shows them.

Change the bullet "Dialogs that ask for the same fields share one window." to:

- **Dialogs that ask for the same fields share one window.** New system, Edit system, Add
  component and Edit component all use the ID / name / description dialog, each with its own
  title and view model. Rename component asks for ID and name only and has its own window.

**Design Patterns → Views.** Change "Custom-drawn controls for the map." to:

- **Custom-drawn controls for the map.** The map is drawn by one control that renders every box
  itself through one zoom-and-pan transform, and turns pointer input into selection, panning,
  box dragging, zooming and right-click menus. The math lives in plain classes in `Map/`, so it
  can be unit tested: `BoxLayout` works out automatic positions, `BoxPlacements` keeps each box's
  position while the system is open, and `MapViewport` keeps zoom and pan.

**Design Patterns → View models.** Add after "Reload on `Changed`.":

- **Read the change when a reload needs it.** `Changed` carries the change that was applied
  (`SystemChangedEventArgs.Change`, null after a save or code location change). A view model may
  read it to keep screen state that a plain reload would lose, such as handing a box's spot to
  its new ID (`ComponentBoxViewModel.PreviousKey`). It still re-reads everything it shows.

## `components/vizarchitect-app-desktop/components.md`

**Views → Windows and dialogs** table:

| File | Purpose |
|---|---|
| `MainWindow.axaml(.cs)` | The only main window: the File menu (New system, Open system, Save, Exit) and the map panel, shown once a system is open. The code-behind cancels the first close so the unsaved-work question can be asked, and sets each File item's shortcut from the platform's command key. |
| `SystemMapView.axaml(.cs)` | The open system at the System level: the button row (Edit system, Code location), the `MapCanvas` with its two right-click menus (map: Add component; box: Edit, Rename, Remove), the Delete and Backspace key bindings, and the status bar (last refreshed, code location in use). |
| `RenameDialog.axaml(.cs)` | Renames a component: ID and name. Inherits `RuleCheckedDialog`. |

Update the `RuleCheckedDialog.cs` row to "Base window for the rule-checked dialogs above".

**Views → Map drawing** — replace the section with:

- `MapCanvas.cs` is a single Avalonia `Control` that draws every component box itself through one
  zoom-and-pan transform. It selects a box when it's clicked or right-clicked (two-way
  `SelectedBox`), pans on a drag over empty space, moves a box on a drag that starts on it, zooms
  on the mouse wheel, and opens `MapMenu` or `BoxMenu` on a right-click. A new `Boxes` collection
  resets zoom, pan and positions. `LaidOutBoxes` exposes where each box is, in map units, used by
  the UI tests.
- `MapViewport.cs` holds zoom (0.25 to 4) and pan, and turns screen points into map points.
- `BoxPlacements.cs` keeps each box's position while the system is open. On a box list change it
  keeps known keys' spots, gives a box with a `PreviousKey` that key's spot, puts the first new box
  after a right-click at that spot, and uses `BoxLayout` for boxes with no spot (every box, when a
  system opens).
- `BoxLayout.cs` places boxes so none overlap, using MSAGL's Sugiyama layout (the `Msagl` NuGet
  package, external). `LayoutBox.cs` is its input.

Replace "Boxes are laid out again whenever the `Boxes` collection changes. Positions aren't
saved." with "Boxes are laid out automatically only when a system is opened or started. After
that they stay where they are or where the user drags them. Positions aren't saved."

**View Models → Main window and map** table:

| Class | Purpose |
|---|---|
| `SystemMapViewModel` | The map: one `ComponentBoxViewModel` per component, the selected box, the status bar text, and the commands for the map's buttons and right-click menus (Add, Edit, Rename, Remove component). Reloads from `OpenSystem` on every `Changed` event, and reads an `EditComponentChange` to set `PreviousKey` when a component's ID changed. |
| `ComponentBoxViewModel` | One box: the component's ID (its layout key), its name, and `PreviousKey`, the key it had before an ID change. |

**View Models → Dialog view models** table, add:

| Class | Purpose |
|---|---|
| `RenameComponentDialogViewModel` | ID and name; applies an `EditComponentChange` that keeps the component's description. |

**Dialog service** — change the `AvaloniaDialogService.cs` bullet's mapping list to
"(`ItemDetailsDialogViewModel` → `ItemDetailsDialog`, `CodeLocationDialogViewModel` →
`CodeLocationDialog`, `RenameComponentDialogViewModel` → `RenameDialog`)".

## `components/vizarchitect-app-desktop/component-diagram.md`

**Static view:** `Windows` node adds `RenameDialog`; `Canvas` node becomes
`"Map drawing\nMapCanvas, MapViewport,\nBoxPlacements, BoxLayout"`; `DialogVms` node adds
`RenameComponent`.

**Request flow example** — retitle to "add a component from the right-click menu, then File →
Save" and change its first and reload steps:

```text
User->>Canvas: right-click empty space
Canvas->>Canvas: SelectedBox = null, BoxPlacements.PlaceNextNewAt(map point), open MapMenu
User->>View: pick Add component
View->>MapVm: AddComponentCommand
...
Open-->>MapVm: Changed event (SystemChangedEventArgs, Change = AddComponentChange)
MapVm->>MapVm: ReloadBoxes()
MapVm-->>Canvas: Boxes collection changed
Canvas->>Canvas: BoxPlacements.Sync() once: new box at the right-click spot, others stay; redraw
```

In "Real files behind each hop", change the first bullet to "Map view, its buttons, menus and key
bindings" and the map drawing bullet to list `MapCanvas.cs`, `MapViewport.cs`,
`BoxPlacements.cs` and `BoxLayout.cs`.

## `components/vizarchitect-app-desktop/README.md`

**Contents / project layout** row for `Map/`: "The map drawing: `MapCanvas` draws the boxes and
handles pan, zoom, dragging and right-click menus; `MapViewport` keeps zoom and pan;
`BoxPlacements` keeps box positions; `BoxLayout` places them with MSAGL."

## `modules/VizArchitect.Core.md`

**Every change goes through `OpenSystem.Apply` as an `ISystemChange`** — change "and raises
`Changed`" to "and raises `Changed` with a `SystemChangedEventArgs` whose `Change` is that
change".

**Write methods return nothing; screens reload on `Changed`** — add: "`Changed` is an
`EventHandler<SystemChangedEventArgs>`. `Change` is the change `Apply` just applied, or null after
`Save` and the code location methods. Screens still re-read everything; they read `Change` only to
keep screen state a plain reload would lose (for example, the map keeping a box's spot when its ID
changes). Change classes expose what a screen needs for that, such as `EditComponentChange`'s
`CurrentId` and `Id`."

**Project layout** — add `Editing/SystemChangedEventArgs.cs` to the `Editing/` entry.
