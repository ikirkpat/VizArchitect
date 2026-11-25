# Architecture doc changes

No new service, module or test suite. `service-level-diagram.md` doesn't change: no new project,
data store or package.

## `services.md`

**Shared Libraries** — `VizArchitect.Core` row, Purpose: "Product logic shared by every front end:
systems, components, build units, unsaved changes, system folder and code location storage".

**Deployed Services** — `VizArchitect.App.Desktop` row, Purpose: "Desktop app for creating,
opening, editing and saving systems, their components and the components' build units".

## `external-dependencies.md`

**System folder** — replace the second sentence with: "holding one system: `system.json` at the
root (format version, ID, name, description, optional shared code location as a relative path, last
refreshed time), one `components/<component-id>.json` per component, recording its owner's ID, and
one `build-units/<component-id>.<build-unit-id>.json` per build unit, recording its owner
component's ID and its code path relative to the code location."

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → The screen.** Replace "Actions on what's under the pointer are in right-click
menus." with:

- **The map has levels.** The System level shows components; double-clicking a component, or
  picking Open in its menu, drills down to its level, which shows its build units. Breadcrumbs
  above the map show where you are; clicking one goes back up. Going down starts at the starting
  view; going back up shows the level as you left it. A level with nothing on it shows a hint
  saying how to add something.
- **Actions on what's under the pointer are in right-click menus.** Right-clicking empty space
  opens the menu for the level shown (System: Add component; Component: Add build unit), and a new
  box goes where you right-clicked. Right-clicking an item selects it and opens its menu (component:
  Open, Edit, Rename, Remove; build unit: Edit, Rename, Edit Code, Remove). Each later level
  follows the same pattern.

In "The map is driven by the mouse and keyboard", change the last sentence to: "Zoom, pan and box
positions are screen state only: never saved, kept per level while the system stays open, reset
when another system opens."

Change "Dialogs that ask for the same fields share one window." to:

- **Dialogs that ask for the same fields share one window.** New system, Edit system, Add
  component and Edit component use the ID / name / description dialog. Rename component and Rename
  build unit use the ID / name dialog. Add and Edit build unit use the build unit dialog (ID, name,
  description, code path); Edit Code uses the code path dialog. Each has its own title and view
  model.

**Design Patterns → Views.** Change "Custom-drawn controls for the map." to:

- **Custom-drawn controls for the map.** The map is drawn by one control that renders the current
  level's boxes itself through one zoom-and-pan transform, and turns pointer input into selection,
  panning, box dragging, zooming, double-click to open, and right-click menus. It keeps a
  `LevelScreenState` (positions and view) per level object, held weakly so a closed system's
  levels go away. The math lives in plain classes in `Map/`, so it can be unit tested: `BoxLayout`
  works out automatic positions, `BoxPlacements` keeps each box's position, and `MapViewport` keeps
  zoom and pan.

**Design Patterns → View models.** Add after "Reload on `Changed`.":

- **One view model per map level.** A level derives from `MapLevelViewModel`: its boxes
  (`MapBoxViewModel`), selection, right-click menus as data (`MapMenuItemViewModel`, text from
  `MapText`), empty hint, depth, and its open and remove commands. `SystemMapViewModel` holds what's
  on every level (status bar, system buttons, breadcrumbs) and the current `Level`, and keeps one
  level object per item visited until the system closes. A new level is a new class.
- **Shared fields are their own view model.** A field with behavior used by several dialogs (the
  code path with its Browse buttons, `CodePathFieldViewModel`) is a small view model the dialogs
  hold, shown by a matching user control in `Views/`.

## `components/vizarchitect-app-desktop/components.md`

**Views → Windows and dialogs** table:

| File | Purpose |
|---|---|
| `SystemMapView.axaml(.cs)` | The open system: the button row (Edit system, Code location), the breadcrumbs, the `MapCanvas` with the current level's two right-click menus, the empty hint over it, the Delete and Backspace key bindings (bound to the level's remove command), and the status bar (last refreshed, code location in use). |
| `RenameDialog.axaml(.cs)` | Renames a component or build unit: ID and name. Binds to `RenameDialogViewModel`. Inherits `RuleCheckedDialog`. |
| `BuildUnitDialog.axaml(.cs)` | Adds or edits a build unit: ID, name, description, code path. Inherits `RuleCheckedDialog`. |
| `CodePathDialog.axaml(.cs)` | Edit Code: a build unit's code path. Inherits `RuleCheckedDialog`. |
| `CodePathField.axaml(.cs)` | User control: the code path box with Browse file… and Browse folder…, used by the two dialogs above. |

**Views → Map drawing** — change the `MapCanvas.cs` bullet to: "`MapCanvas.cs` is a single Avalonia
`Control` that draws the current level's boxes (`Level`, a `MapLevelViewModel`) through one
zoom-and-pan transform. It selects a box when it's clicked or right-clicked, runs `BoxOpenCommand`
on a double-click, pans on a drag over empty space, moves a box on a drag that starts on it, zooms
on the mouse wheel, and opens `MapMenu` or `BoxMenu` on a right-click. It keeps a
`LevelScreenState` per level in a weak table: switching to a deeper level resets that level's view,
switching to a shallower one restores it. `LaidOutBoxes` and `Viewport` are the current level's,
used by the UI tests." Add: "`LevelScreenState.cs` — one level's `BoxPlacements` and
`MapViewport`."

Replace "Boxes are laid out automatically only when a system is opened or started." with "Boxes are
laid out automatically the first time a level is shown. After that they stay where they are or
where the user drags them, while the system stays open. Positions aren't saved."

**View Models → Main window and map** table:

| Class | Purpose |
|---|---|
| `SystemMapViewModel` | What's on every level: status bar text, the Edit system and Code location commands, `Breadcrumbs`, and the current `Level`. `OpenComponent` shows a component's level (cached per component, re-keyed on an ID change, dropped on remove); `GoToSystemLevel` goes back. |
| `MapLevelViewModel` | Base for a map level: `Boxes`, `SelectedBox`, `MapMenuItems`, `BoxMenuItems`, `EmptyHint`, `IsEmpty`, `Depth`, `OpenBoxCommand`, `RemoveSelectedCommand`, `Reload(change)`. |
| `SystemLevelViewModel` | The System level: a box per component; Add, Open, Edit, Rename, Remove component. Reads an `EditComponentChange` to set `PreviousKey`. |
| `ComponentLevelViewModel` | One component's level: a box per build unit; Add, Edit, Rename, Edit Code, Remove build unit. Reads an `EditBuildUnitChange` to set `PreviousKey`. |
| `MapBoxViewModel` | One box on any level: ID (its layout key), name, and `PreviousKey`. |
| `MapMenuItemViewModel` | One right-click menu entry: header and command. |
| `BreadcrumbViewModel` | One breadcrumb: text, command, and whether it's the level shown. |

Remove the `ComponentBoxViewModel` row.

**View Models → Dialog view models** table, add:

| Class | Purpose |
|---|---|
| `RenameDialogViewModel` | Base for the ID / name dialog: `Title`, `IdText`, `Name`. |
| `RenameBuildUnitDialogViewModel` | ID and name; applies an `EditBuildUnitChange` that keeps the description and code path. |
| `BuildUnitDialogViewModel` | `ForAdd` / `ForEdit`; applies an `AddBuildUnitChange` or `EditBuildUnitChange`, turning the code path text into a `CodePath` with `OpenSystem.CodePathFor`. |
| `CodePathDialogViewModel` | Edit Code; applies an `EditBuildUnitChange` that keeps the ID, name and description. |
| `CodePathFieldViewModel` | The code path text and the Browse file / Browse folder commands, which start in the code location and are disabled without one. |

Change the `RenameComponentDialogViewModel` row to "Derives `RenameDialogViewModel`; applies an
`EditComponentChange` that keeps the component's description."

**Dialog service** — `IDialogService.cs` bullet: "the folder pickers, a code file picker
(`PickCodeFile`), …"; `AvaloniaDialogService.cs` bullet: mapping list adds
"`BuildUnitDialogViewModel` → `BuildUnitDialog`, `CodePathDialogViewModel` → `CodePathDialog`,
`RenameDialogViewModel` → `RenameDialog`", and the code pickers start in the given folder.

**Data stores** — System folder: "`system.json`, `components/<component-id>.json` and
`build-units/<component-id>.<build-unit-id>.json`".

## `components/vizarchitect-app-desktop/component-diagram.md`

**Static view:** `Windows` node adds `BuildUnitDialog, CodePathDialog, CodePathField`; `Canvas`
node becomes `"Map drawing\nMapCanvas, LevelScreenState, MapViewport,\nBoxPlacements, BoxLayout"`;
`MainVm` node becomes `"Main window & map\nMainWindowViewModel, SystemMapViewModel,\nMapLevelViewModel (System / Component),\nMapBoxViewModel, UnsavedWorkGuard"`; `DialogVms` node adds
`BuildUnit/CodePath/RenameBuildUnit, CodePathField`; `Domain` node becomes
`"Systems\nSoftwareSystem, Component, BuildUnit,\nCodePath, ItemId"`; `SystemFolder` node becomes
`"System folder\nsystem.json, components/*.json,\nbuild-units/*.json"`.

**Request flow example** — the component example stays; in its sequence, `MapVm` becomes the
System level view model (`SystemLevelViewModel`) and the reload step reads
`MapLevelViewModel.Reload()`.

## `components/vizarchitect-app-desktop/README.md`

**At a Glance** table, `Map/` row: "The map drawing: `MapCanvas` draws the current level's boxes
and handles pan, zoom, dragging, double-click and right-click menus; `LevelScreenState` keeps one
level's `MapViewport` and `BoxPlacements`; `BoxLayout` places boxes with MSAGL." `VizArchitect.Core`
row: "Systems, components, build units, domain rules, …".

## `modules/VizArchitect.Core.md`

**Intro** — "systems and their components" becomes "systems, their components and the components'
build units".

**Project layout** — `Systems/`: add `BuildUnit` and `CodePath`. `Editing/Changes/`: add
`AddBuildUnitChange`, `EditBuildUnitChange`, `RemoveBuildUnitChange`. `Storage/`: "`ItemRef` names
one item file (the system's, a component's, or a build unit's)"; add `BuildUnitFileDocument`.

**Every change goes through `OpenSystem.Apply`** — in "When the files depend on the system's
state", add: "`RemoveComponentChange` adds its build units' files to `FilesToDelete`, and
`EditComponentChange` with a new ID rewrites its build units' files under the new ID and deletes
the old ones."

**Domain rules live in `Systems/`** — add to "Rules in the code today":

- A component holds its build units (`Component.BuildUnits`). Build unit IDs use the same format
  as other IDs; IDs and names are unique within their component, names ignoring capital letters.
  Removing a component removes its build units; a component ID change keeps them.
- A code path (`CodePath`) is relative and never leaves the code location. `OpenSystem.CodePathFor`
  turns a typed or picked path into one against the code location in use, and refuses it when
  there's no code location or the path is outside it. It doesn't check the path exists.

**Write methods return nothing** — add `CodePathFor` to the reads that return values.

**The system folder** — replace the first paragraph with: "A system folder holds `system.json` at
the root, one `components/<component-id>.json` per component, recording its owner's ID, and one
`build-units/<component-id>.<build-unit-id>.json` per build unit, recording its owner component's
ID ([decision D2](../../../specs/001-initialize-system-components/architecture/decisions/system-folder-format/question.md);
build unit file names carry the component ID as an exception, since build unit IDs are unique only
within their component — [decision D4](../../../specs/003-component-build-units/architecture/decisions/build-unit-files/question.md)).
`JsonSystemFolderStore` keeps the file names in constants (`SystemFileName`,
`ComponentsFolderName`, `BuildUnitsFolderName`, `ItemFileExtension`)." Change "`FormatVersion`
(`JsonSystemFolderStore.FormatVersion`, now `1`)" to "now `2`; version 1 folders, which have no
build units, still open".

**Bad files become `SystemFolderException`** — add to the list: "a build unit file whose name
doesn't match its data or whose component doesn't exist".
