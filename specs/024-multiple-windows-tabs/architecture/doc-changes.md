# Architecture doc changes

No new service, shared module or test suite, so no `/mich-docs-init-*` runs. Every change below
edits an existing doc, written to apply once the code is in.

## `docs/architecture/services.md`

- **VizArchitect.App.Desktop**, Purpose: after "…saving systems," add "in one or more windows,
  each with its own tabs (a row of tabs under the menus, named after the level each shows, opened
  with middle-click, Ctrl plus the opening click, Ctrl+T or the + button, in a new window with
  Ctrl+Shift plus the opening click, Ctrl+Shift+N or View → Add New Window; reordered, detached and
  joined by dragging, Chrome style; closed with ×, Ctrl+W or Ctrl+F4; Ctrl+Shift+W closes a
  window), with only the first (primary) window holding the File and Edit menus, each window
  keeping its own View choices (Group Code by Folder included, never saved), hidden and expanded
  boxes and box positions, and each tab its own back/forward history and zoom". Replace "Edit
  menu … Plan menu" wording with "plans (File → Plan)". Replace "a collapsible change list" with
  "a change list panel that hides to an edge strip".
- **VizArchitect.App.Cli**, Purpose: drop the `code grouping` command; add "commands that show
  code (`map show`, `flow show`, `find`, `comment list`, `comment show`) take `--grouping
  namespace|folder`, defaulting to the system's starting grouping".
- **Shared Libraries**:
  - `VizArchitect.CodePort`: add "`ICodeAdapter.NaturalGrouping`, how the language's code is
    normally organized".
  - `VizArchitect.CodePort.Net`: add "natural grouping by namespace".
  - `VizArchitect.Core`: drop "code grouping" from saved state; add "`NaturalGroupings` (each
    build unit's language's grouping, used by plan rules) and the system's starting grouping".
  - `VizArchitect.Core.Api`: add "the grouping on `CodeMapRequest`, `MethodFlowRequest`,
    `FindRequest`, `ThreadViewRef` and `ThreadList`, and `SystemDto.StartingGrouping`"; drop
    `SetCodeGrouping` if named.

`service-level-diagram.md` and `external-dependencies.md`: no change (no new service, store or
outside system).

## `docs/architecture/components/vizarchitect-app-desktop/`

### `README.md`, At a Glance

- Layer table, `ViewModels/`: "Screen state and commands (CommunityToolkit.Mvvm): the app
  session shared by every window, each window, its tabs, the map, each dialog, and the
  unsaved-work guard."
- Layer table, `Startup`: "…builds the app session, then a main window (with its own dialog and
  toast services) for each window the session opens."

### `conventions.md`, Interface Design › The screen

- **"One main window, one menu bar."** becomes **"One or more windows; the primary one has File
  and Edit."** Every window is a `MainWindow`. The primary (the first) has File (New, Open,
  Save, Save As…, the Plan submenu, Exit), Edit (Edit System, Edit System Code Location, Refresh
  All Code, Code Editor…) and View. Secondary windows have only View, but every File and Edit
  shortcut works in them. View gains Add New Window (Ctrl+Shift+N). Replace "There is no second
  main window and no tabs: one system is open at a time." with "One system is open at a time,
  shown in every window."
- New bullet **"Tabs."** Under the menus, a tab bar like Chrome's: each tab shows one level and
  is named after it (World, the node's name, a flow's member). Opening: middle-click (a tab
  behind), Ctrl plus the opening click, Open in New Tab, Ctrl+T on one selected box (a tab in
  front, right after the active one); Ctrl+T or + with nothing (or several) selected opens the
  current place. A node already open in a tab of the window switches to it (not breadcrumbs or
  Back/Forward). Ctrl+Shift plus the opening click, Split to New Window or Ctrl+Shift+N opens a
  new window instead. Closing: ×, middle-click, Ctrl+W, Ctrl+F4, Close Tab, Close Other Tabs; the
  next tab to the right becomes active. Dragging reorders; 5 mm off the bar detaches into a new
  window following the pointer; dropping on another window's bar joins it. The primary keeps at
  least one tab. Tabs and windows are never saved.
- New bullet **"Each window has its own view; each tab its own history."** View choices, hidden,
  expanded and collapsed boxes, hidden connections, box positions and the plan changes panel
  belong to the window (`SystemMapViewModel`, its level objects and its canvas). A new window
  copies them from the one it came from. History, selection, zoom and pan belong to the tab
  (`MapTabViewModel`, through `NavigationHistory` of `MapPlace`s). A moved tab takes the receiving
  window's view.
- New bullet **"Closing."** A secondary window's close (X, Ctrl+Shift+W, its last tab) closes only
  it, never asking. The primary's close asks about unsaved work, then closes every window and
  exits (`ShutdownMode.OnMainWindowClose`).
- View menu text: Group Code by Folder is "screen state, kept per window, never saved; starts at
  the system's starting grouping".
- **"Plans have their own submenu, under Edit."** becomes "…under File."
- **"Actions on the open system itself are buttons above the map…"** becomes "Actions on the
  open system itself are Edit menu items (Edit System, Edit System Code Location, Refresh All
  Code)."
- **"While a plan is open, the window docks three more parts"**: add "The panel with the change
  list and comments list hides to a thin strip at the map's edge, and clicking the strip brings it
  back; hidden and width are kept per window."
- **"Every change is confirmed with a toast."**: add "in the window whose map made the change;
  `FolderChanged`'s reload toast in the active window. Each window has its own
  `AvaloniaToastService`."
- **"Code items move with Cut and Paste"**: "The cut item is screen state shared by every window
  (`SharedCodeCut` on the app session)."
- **"Menu items have shortcuts"**: add Ctrl+T, Ctrl+W, Ctrl+F4, Ctrl+Shift+N, Ctrl+Shift+W; "a
  window without the File and Edit menus binds the same shortcuts to the session's commands".
- **"Anything that needs input opens a modal dialog owned by the main window."** becomes "…owned
  by the window it was opened from."
- **"Only one app edits a system at a time."**: remove Group Code by Folder from the commands
  turned off while read only.
- **"Unsaved work is shown, not hidden."**: "Every window's title starts with `* `…"; "Leaving the
  open system (new, open, exit or closing the primary window)…".

### `conventions.md`, Organization and Design Patterns

- Startup: "`App.CreateMainWindow` builds `AppSessionViewModel` and `TabDragCoordinator`, then a
  `MainWindow` per `WindowOpened`, each with its own `AvaloniaDialogService` and
  `AvaloniaToastService`."
- View models, **"One view model per map level."**: `NavigationHistory` "holds the places
  visited: a `MapPlace` (not a level object), its name, the selected box's key and its view";
  "one per tab"; "`SystemMapViewModel.LevelFor(place)` finds or makes the window's level object
  for a place".
- New pattern **"Open with a way."** Every opening spot hands `(MapPlace, OpenWay)` to the window's
  `MapNavigator`. The canvas works out the way with `OpenGesture` (D2 of request 024).
- Views: add `MapTabBar` (custom-drawn tab bar) and `TabDragCoordinator` (the app-wide drag
  between bars), with the math in `Map/TabDropSpot` and `Map/TabDetachRule` (D3 of request 024).

### `components.md`

- Startup › Composition root: as above.
- Views › Windows and dialogs: `MainWindow` is every window; add `MapTabBar`,
  `TabDragCoordinator`; `PlanChangesPanel` hides to a strip.
- Map drawing: add `OpenGesture`, `TabDropSpot`, `TabDetachRule`; `MapCanvas` gains
  `CopyLayoutFrom` and middle-click.
- View Models › Main window and map: new rows `AppSessionViewModel`, `MapTabsViewModel`,
  `MapTabViewModel`, `MapNavigator`, `MapPlace`, `OpenWay`, `SharedCodeCut`, `LevelViewState`;
  `MainWindowViewModel` becomes per window (`IsPrimary`, View commands); `SystemMapViewModel` row:
  drop `Cut` (now `SharedCodeCut`), drop the Edit system button, add `Grouping` (the window's,
  passed in each code request), `ShowTab`, `LevelFor`, `ViewStateCopy` / `ApplyViewState`;
  `NavigationHistory` holds places.

### `component-diagram.md`, Static View

- Add nodes `AppSessionViewModel`, `MapTabsViewModel`, `MapNavigator`, `MapTabBar`,
  `TabDragCoordinator`; arrows: Startup → AppSessionViewModel → MainWindowViewModel (1..*) →
  SystemMapViewModel, MapTabsViewModel, MapNavigator; MainWindow → MapTabBar →
  TabDragCoordinator → AppSessionViewModel.

## `docs/architecture/components/vizarchitect-app-cli/`

- `components.md`, Command groups: `CodeCommands` loses `grouping`. Shared options: `--grouping`
  on `map show`, `flow show`, `find`, `comment list`, `comment show`.
- `conventions.md`: no rule changes (the option follows the shared-option pattern).

## `docs/architecture/modules/`

- `VizArchitect.CodePort.md`, "The ports only read and describe; Core decides": add
  "`NaturalGrouping` says how the language's code is normally organized; Core decides what to do
  with it."
- `VizArchitect.CodePort.Net.md`, "Each node gets both parents": add "Its natural grouping is by
  namespace."
- `VizArchitect.Core.Api.md`, "One method per user action; writes return nothing": drop
  "`SetCodeGrouping` returns …". Add to "No domain types…" or the reads list: "Reads that show code
  carry the caller's `CodeGrouping`; `SystemDto.StartingGrouping` is where a caller starts."
- `VizArchitect.Core.md`:
  - line 194 changes list: drop `SetCodeGroupingChange`.
  - line 217 and 262: "in the system's grouping" → "in the request's grouping".
  - line 408 (Plan rules): "Generating, Refresh All and the code location always change the
    actual state" (the grouping no longer changes the system at all).
  - line 435: drop "`SetCodeGrouping` is an ordinary change".
  - New rule: "Plan rules (a code entry's recorded parent, the parent a planned key is made from,
    the change list's parents) use the item's language's natural grouping (`NaturalGroupings`),
    never the caller's, so a plan file comes out the same from any window or app. The 'already in
    the actual state' check accepts either parent."
- `VizArchitect.Domain.Common.md`: no change. `CodeGrouping` stays, and `ChangeAction`'s values
  aren't listed there.
