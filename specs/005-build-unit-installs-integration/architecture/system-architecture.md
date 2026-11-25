# System architecture: Connect two build units with a "package reference" integration

Still one deployed service, `VizArchitect.App.Desktop`, in one process, with the same modules. No
new project, package or data store. Core gains the built-in integration catalog, links in the
domain, and links in build unit files. Core.Api gains the reads and writes for links. The app's map
gains hover icons, linking, link lines and line selection.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>map: hover icons, linking, lines"]
    Api["VizArchitect.Core.Api [CHANGED]<br/>links: read, add, remove, LinkTargetsFor"]
    Core["VizArchitect.Core [CHANGED]<br/>built-in catalog, SoftwareSystem.Integrations,<br/>link changes, format v3"]
    Common["VizArchitect.Domain.Common [CHANGED]<br/>+ ItemKind (moved), IntegrationIcon"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder [CHANGED]<br/>build unit files list outgoing links")]
    Settings[("Machine settings<br/>unchanged")]
  end

  User --> App
  App -->|calls| Api
  Core -.->|implements| Api
  App --> Common
  Api --> Common
  Core --> Common
  Core --> Folder
  Core --> Settings
```

Module references don't change.

Nuances:

- **The catalog is fixed in Core** (request OQ8). `Systems/Integrations/` holds
  `SourceIntegrationPoint`, `TargetIntegrationPoint`, `IntegrationPattern` and
  `IntegrationCatalog.BuiltIn` with the four points and the one pattern from the request's
  **Built-in setup**. Each has a stable ID in the item ID format (`package-manager`,
  `source-reference`, `package`, `source-code`, `package-reference`), which is what files store.
  It's not saved and can't be changed. It sits under `Systems/` so `Systems/` still depends on
  nothing else in the module.
- **Links are one list on the system** (D1). `SoftwareSystem.Integrations` holds `Integration`
  values. Each end is a `BuildUnitRef` (component ID and build unit ID). `SoftwareSystem` checks
  every rule: both ends exist and differ, both are in the same component (request OQ10), the pair is
  in the pattern, the points are allowed on build units, one link per pair, and no loop when the
  source point or the pattern blocks loops (following that pattern's links only). Removing a build
  unit or component drops the links touching it, and an ID change re-points them.
- **Points are on build units automatically** (request OQ14). Nothing stores them per build unit.
  A build unit has every point the catalog marks automatic for `ItemKind.BuildUnit`.
- **Links are saved in the source build unit's file** (D2), as an `integrations` list. The folder
  format goes to version 3, and versions 1 and 2 still open. A change that adds or removes a link
  writes its source's file. Removing or re-IDing a build unit or component also writes the files of
  other build units whose links pointed at it.
- **The app asks for target verdicts once per linking** (D3). `IOpenSystem.LinkTargetsFor` returns
  the source point's pairs and a verdict per build unit in the component: the pair to link through,
  or Core's reason ("This would make a loop.", "Already linked."). `AddIntegration` still checks
  every rule.
- **`ItemKind` moves to Domain.Common.** Core's domain needs it for "which items a point can be on",
  and `Systems/` may only use Domain.Common. Its namespace changes; the app's `using`s follow.
  `IntegrationIcon` (just `Package` today) is new there, so Core says which icon and the app draws
  it.
- **Linking is view model state, drawn by the canvas.** `LinkingViewModel` (held by the component
  level) has the source, the source point and the verdicts. `MapCanvas` reports pointer input to
  the level and draws icons, the arrow, the target and not-allowed looks, and lines. The geometry
  (icon spots, line ends, arrowheads, hit tests) and the drag-or-click gesture are plain classes in
  `Map/` (`LinkGeometry`, `LinkGesture`), so they can be unit tested.
- **Pan and zoom while linking.** Scrolling zooms as always. Pressing empty space and dragging past
  the drag threshold pans. In click mode, a press and release on empty space without dragging
  activates there (request OQ12).
- **Linking ends on its own when it must.** Escape, a right-click, the canvas losing focus (a
  breadcrumb, a button or a menu took it), the window losing focus (a dialog or another app), and any
  `IOpenSystem.Changed` (a save, for example) cancel it. While linking, Delete and Backspace do
  nothing.
- **One thing is selected at a time.** `MapLevelViewModel` gains `Lines`, `SelectedLine` and
  `LineMenuItems`. Selecting a line clears the selected box, and selecting a box clears the line.
  `RemoveSelectedCommand` removes a selected line straight away (request OQ3), or a selected build
  unit after asking. The question lists its links by pattern (request OQ11).

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where do integrations live in Core's domain model? | [integrations-in-domain](decisions/integrations-in-domain/question.md) | Decided: A list on the system |
| D2 | How are links written to the system folder? | [integration-files](decisions/integration-files/question.md) | Decided: In the source build unit's file |
| D3 | How does the app learn which build units can be the target while linking? | [link-targets](decisions/link-targets/question.md) | Decided: Ask once when linking starts |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: added flows for request breakdown 1 and 2 (catalog and automatic points: `catalog-and-points.md`)
  and 12 (nothing to build; covered in `save-and-open-links.md`'s note).
- C3: the app has no HTTP endpoints. The C# contract in `api-contract.md` lists every
  `IOpenSystem` member a flow uses (`SourcePointsOn`, `LinkTargetsFor`, `AddIntegration`,
  `RemoveIntegration`, `Current.Integrations`), and each one appears in a flow.
- C4: added the Domain.Common module doc change for `ItemKind` and `IntegrationIcon`, and the folder
  format change in `external-dependencies.md`.
- C5: moved `ItemKind` to Domain.Common instead of having `Systems/` use Core.Api's copy, which the
  Core module doc doesn't allow. Kept the catalog under `Systems/` for the same reason.
