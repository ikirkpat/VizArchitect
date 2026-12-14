# System architecture: multiple windows and tabs

No new services, projects or data stores. Windows and tabs live inside the desktop app's one
process and share its one open system. Core changes only for code grouping: it's no longer saved
with the system, and reads that show code say which grouping they want (D4).

```mermaid
flowchart LR
  subgraph Desktop["VizArchitect.App.Desktop [CHANGED]"]
    S["AppSessionViewModel [NEW]\nopen system · File/Edit · title · shared cut · windows"]
    W1["Primary MainWindow\nFile · Edit · View · tabs · map"]
    W2["Secondary MainWindow(s) [NEW]\nView · tabs · map"]
    TD["TabDragCoordinator [NEW]"]
    S --- W1
    S --- W2
    W1 <-. "drag tabs" .-> TD <-. "drag tabs" .-> W2
  end
  subgraph Cli["VizArchitect.App.Cli [CHANGED]"]
    CC["map/flow show, find, comment list/show\n--grouping [NEW]\ncode grouping [REMOVED]"]
  end
  subgraph CoreLib["VizArchitect.Core + Core.Api [CHANGED]"]
    API["IOpenSystem\nCodeMapFor / Find / MethodFlowFor / ThreadsOn / ThreadList (grouping)\nSystemDto.StartingGrouping\nSetCodeGrouping [REMOVED]"]
    RULES["plan rules: language's natural grouping"]
    API --> RULES
  end
  subgraph Port["VizArchitect.CodePort [CHANGED]"]
    ICA["ICodeAdapter.NaturalGrouping [NEW]"]
  end
  subgraph Net["VizArchitect.CodePort.Net [CHANGED]"]
    CS["CSharpCodeAdapter: Namespace"]
  end
  Files[("system folder\n(no codeGrouping written)")]

  S -- "one IOpenSystem" --> API
  W1 -- "reads with window grouping" --> API
  W2 -- "reads with window grouping" --> API
  CC -- "reads with --grouping or starting grouping" --> API
  RULES --> ICA --> CS
  API --> Files
```

Nuances:

- **Every window is the same `MainWindow`** (D1). `AppSessionViewModel` holds what's shared:
  the open system, File and Edit commands, the title, the unsaved-work guard, the read-only
  banner, the shared cut item, plan file hand-over and the list of windows. Each
  `MainWindowViewModel` holds one window: `IsPrimary`, the View commands and its map.
- **A window's map is today's `SystemMapViewModel`**: its View choices (Group Code by Folder
  included), its level objects (which keep hidden, expanded and collapsed boxes), and its plan
  changes panel, palette and details. The canvas keeps box positions per level object, so box
  positions belong to the window too.
- **A tab is a `MapTabViewModel`**: a `NavigationHistory` of `MapPlace`s, each with its selection
  and its zoom and pan (`MapViewSpot`). Switching tabs reuses the Back/Forward restore path, so each
  tab keeps its own pan and zoom. A tab only names places, so a tab moved to another window shows
  that window's level objects for the same places: it takes on the new window's View state, as
  the request asks.
- **Opening** goes through one `MapNavigator.Open(place, way)` per window (D2). `OpenWay` is
  `InPlace`, `NewTabBehind`, `NewTabInFront` or `NewWindow`.
- **A new window** gets a copy of its source window's View choices, each kept level's view state
  (by place), the canvas's box positions (by place) and the plan changes panel's state, plus a
  copy of the source tab's history.
- **Tab dragging** is pointer-driven, with a real window following the pointer once detached (D3).
  `TabDragCoordinator` is the one app-wide view object that knows every window's tab bar.
- **Closing**: Avalonia's `ShutdownMode` becomes `OnMainWindowClose`. A secondary window's close
  only removes it from the session. The primary's close asks about unsaved work, then closes
  everything.
- **Toasts** show in the window whose `MapActivity` last started a write (the change's window).
  The reload toast shows in the active window. Each window has its own `AvaloniaToastService`
  and `AvaloniaDialogService` owned by that window.
- **No per-tab unsaved mark** (D5, dropped). Every window's title reads the session's `Title`.
- **The CLI's reference docs** (`docs/cli/`) change in the same commit, as the CLI conventions
  require: `code grouping` is gone, `codeGrouping` is gone from system answers, and the commands
  that show code take `--grouping`.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How is the app-wide state split from each window's own state? | [window-roles](decisions/window-roles/question.md) | Decided: A. Shared session, one window kind |
| D2 | How does a click say where a node should open? | [open-way](decisions/open-way/question.md) | Decided: A. One open call with a way |
| D3 | How does a tab drag between windows, Chrome style? | [tab-drag](decisions/tab-drag/question.md) | Decided: A. Pointer drag with a live window |
| D4 | Once the system no longer holds a grouping, where does Core get one? | [core-grouping](decisions/core-grouping/question.md) | Decided: A. Natural grouping for rules |
| D5 | How does Core know which items have unsaved changes? | [unsaved-places](decisions/unsaved-places/question.md) | Decided: neither, amended (no per-tab mark) |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart. (No HTTP endpoints; the Core.Api and CodePort changes are in
  Core's API contract, and each is in a flow.)
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**

- C1: the per-tab unsaved mark (1.8) needed a Core read that doesn't exist. It was raised as D5,
  and the user dropped the mark instead. The request was updated (1.8, open question 20).
- C2: Map Tab and Map Window (new concepts) are `MapTabViewModel` and `MainWindowViewModel`;
  Language Adapter's natural grouping is `ICodeAdapter.NaturalGrouping`; System loses
  `CodeGrouping`.
- C4: added the desktop's "no second main window and no tabs" rule and the "buttons above the
  map" rule to the doc changes, and Group Code by Folder's removal from the read-only list.
- C5: the natural grouping lookup is its own Core class (`NaturalGroupings`), not a
  `SoftwareSystem` method, so the domain model doesn't depend on the CodePort port.
- C5: the shared cut item moves from `SystemMapViewModel` to the session (request 14.4). It's
  still screen state in a view model, as the conventions say.

Action → flow map:

| Breakdown | Flow |
|---|---|
| 1, 3 | [desktop/open-in-new-tab](vizarchitect-app-desktop/flows/open-in-new-tab.md) |
| 2, 4 | [desktop/open-in-new-window](vizarchitect-app-desktop/flows/open-in-new-window.md) |
| 5, 6 | [desktop/switch-and-close-tabs](vizarchitect-app-desktop/flows/switch-and-close-tabs.md) |
| 7 | [desktop/close-window](vizarchitect-app-desktop/flows/close-window.md) |
| 8, 9, 10 | [desktop/drag-tabs](vizarchitect-app-desktop/flows/drag-tabs.md) |
| 11 | [desktop/per-window-view-state](vizarchitect-app-desktop/flows/per-window-view-state.md), [core/grouping-reads](vizarchitect-core/flows/grouping-reads.md), [core/starting-grouping](vizarchitect-core/flows/starting-grouping.md), [core/plan-rules](vizarchitect-core/flows/plan-rules.md) |
| 12 | [desktop/per-tab-history](vizarchitect-app-desktop/flows/per-tab-history.md) |
| 13, 14 | [desktop/shared-system](vizarchitect-app-desktop/flows/shared-system.md) |
| 15 | [desktop/hide-plan-panel](vizarchitect-app-desktop/flows/hide-plan-panel.md) |
| 16 | [desktop/menus](vizarchitect-app-desktop/flows/menus.md) |
| 17 | [desktop/find](vizarchitect-app-desktop/flows/find.md), [core/grouping-reads](vizarchitect-core/flows/grouping-reads.md) |
| 18, 20 | [desktop/switch-system](vizarchitect-app-desktop/flows/switch-system.md) |
| 19 | [desktop/lost-node](vizarchitect-app-desktop/flows/lost-node.md) |
| 21 | [cli/grouping-option](vizarchitect-app-cli/flows/grouping-option.md) |
