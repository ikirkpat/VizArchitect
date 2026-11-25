# System architecture: Add, edit and remove build units in a component

No new services, projects or packages. `VizArchitect.App.Desktop` gets a second map level (the
Component level), breadcrumbs, an empty-map hint and the build unit dialogs. `VizArchitect.Core`
gets build units in its domain, their changes, the code path rule, and a `build-units/` folder in
the system folder (format version 2).

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>level view models, breadcrumbs,<br/>per-level canvas state, build unit dialogs"]
    Core["VizArchitect.Core [CHANGED]<br/>BuildUnit, CodePath, build unit changes,<br/>CodePathFor, folder format 2"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder [CHANGED]<br/>+ build-units/&lt;component-id&gt;.&lt;id&gt;.json")]
    Settings[("Machine settings<br/>unchanged")]
    Code[("Code location<br/>read only by the pickers")]
  end

  User -->|double-click, Open, breadcrumbs,<br/>right-click menus, Delete/Backspace| App
  App -->|Apply, Save, Open, CodePathFor| Core
  App -->|browse file / folder| Code
  Core --> Folder
  Core --> Settings
```

Nuances:

- **Each map level has its own view model** (D1). `SystemLevelViewModel` holds the component
  commands that used to be on `SystemMapViewModel`; `ComponentLevelViewModel` holds the build unit
  commands for one component. `SystemMapViewModel` keeps what's on every level (status bar, system
  buttons, breadcrumbs) and the current `Level`. It keeps one `ComponentLevelViewModel` per
  component visited, re-keyed when a component's ID changes and dropped when it's removed.
- **Menus are data.** Each level exposes `MapMenuItems` and `BoxMenuItems` (header from
  `MapText`, command). `SystemMapView` binds one pair of context menus, the Delete and Backspace
  keys and the empty hint to the current level, so a later level is one new class.
- **One canvas keeps positions and view per level** (D2). `MapCanvas.Level` replaces `Boxes` and
  `SelectedBox`. Going to a deeper level resets its view; going back up restores it. Each level's
  positions last as long as its level object, so for as long as the system is open.
- **Double-click** on a box runs the canvas's `BoxOpenCommand`, bound to `Level.OpenBoxCommand`.
  On the System level it opens the component; on the Component level it can't run (nothing below
  build units yet).
- **A component holds its build units** (D3). Removing it drops them and its ID change keeps them,
  by construction. Rules (ID format, ID and name unique in the component, name not blank) are
  checked in `SoftwareSystem` like a component's.
- **The code path rule lives in Core.** `CodePath` (domain) is a relative path that never leaves
  the code location. `OpenSystem.CodePathFor(text)` turns what the architect typed or picked
  (full or relative) into a `CodePath` against the code location in use, or throws a
  `DomainRuleException` (no code location set, or outside it). It doesn't check that the path
  exists (OQ4).
- **Browsing** uses two buttons, "Browse file…" and "Browse folder…", since the OS pickers pick one
  or the other. Both start in the code location and are disabled when there's none. A picked path
  is shown as is; OK turns it into a code path.
- **Build unit files** are `build-units/<component-id>.<build-unit-id>.json` (D4), holding the
  owner component ID. Removing a component deletes its build units' files; a component ID change
  rewrites them under the new name and deletes the old ones. `FormatVersion` goes to 2; version 1
  folders still open.
- **The empty hint** is a `TextBlock` over the canvas, bound to `Level.EmptyHint` and shown while
  `Level.IsEmpty`. It doesn't catch the mouse, so right-click still reaches the canvas.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How are the map's levels split across view models? | [map-levels](decisions/map-levels/question.md) | Decided: A view model per level |
| D2 | Where are each level's box positions and view kept while the system is open? | [level-screen-state](decisions/level-screen-state/question.md) | Decided: One canvas, state per level |
| D3 | Where do build units sit in Core's domain model? | [build-units-in-domain](decisions/build-units-in-domain/question.md) | Decided: Component holds its build units |
| D4 | How are build units laid out in the system folder? | [build-unit-files](decisions/build-unit-files/question.md) | Decided: Component ID in the file name |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred
  decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: request breakdown 2.3 (pan, zoom, drag and shortcuts on the Component level) and 8 (system
  buttons stay) had no flow; added
  [component-level-pattern](vizarchitect-app-desktop/flows/component-level-pattern.md). Breakdown
  1.9 (double-clicking a build unit does nothing) is covered in
  [drill-into-component](vizarchitect-app-desktop/flows/drill-into-component.md).
- C2: Actual State and System Folder had no place in a diagram; the class diagram shows
  `SoftwareSystem` (the actual state) and `JsonSystemFolderStore` (the system folder). Code
  Location shows as `OpenSystem.CodeLocation` and `CodePathFor`.
- C3: the app has no API and no endpoints, so no API contract file is written.
- C5: D4's file name is an exception to request 001 D2; recorded in the decision and in the Core
  module doc change. The `RenameDialog` window now serves two view models, so it binds to a new
  `RenameDialogViewModel` base, keeping "one window for the same fields". Browse logic is shared
  by `CodePathFieldViewModel` instead of being copied into two dialogs (DRY).
- C4: the system folder's contents change, so `external-dependencies.md` and `services.md` are in
  the doc changes, beside the component and Core module docs.
- No ER diagram: nothing touches a database. The folder shape is in D4's write-up.
