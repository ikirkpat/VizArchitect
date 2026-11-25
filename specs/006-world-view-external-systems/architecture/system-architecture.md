# System architecture: Show the open system in a world view with the external systems it talks to

Still one deployed service, `VizArchitect.App.Desktop`, in one process, with the same modules. No
new project, package or data store. Core gains external systems, links whose ends can be systems,
the built-in "calls out to" pattern, and external system files. Core.Api gains the external system
actions and a general link end. The app gains the world level, a "World" breadcrumb, external system
dialogs, the arrow icon and the gray fill.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>world level, World breadcrumb,<br/>external system dialogs, gray fill, arrow icon"]
    Api["VizArchitect.Core.Api [CHANGED]<br/>external system actions, LinkEndRef,<br/>LinkTargetsFor(LinkEndRef, …)"]
    Core["VizArchitect.Core [CHANGED]<br/>ExternalSystem, LinkEnd, calls out to,<br/>external system changes, format v4"]
    Common["VizArchitect.Domain.Common [CHANGED]<br/>ItemKind + System, ExternalSystem;<br/>IntegrationIcon + Arrow"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder [CHANGED]<br/>external-systems/*.json;<br/>system.json lists its outgoing links")]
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

- **External systems are a list on the system.** `SoftwareSystem.ExternalSystems` holds
  `ExternalSystem` values (ID, name, description), with their members in a partial file,
  `SoftwareSystem.ExternalSystems.cs`, like the links. `SoftwareSystem` checks the rules (request
  OQ2): the usual ID format, IDs and names (ignoring capital letters) unique among external systems,
  and none matching the open system's. `EditDetails` checks the other side: the open system's new
  ID or name can't match an external system's.
- **One list of links, with general ends** (not a decision; DRY in
  `docs/conventions/code-style.md` rules out a second list). `BuildUnitRef` becomes `LinkEnd`:
  `Kind` (`BuildUnit`, `System` or `ExternalSystem`), `ComponentId` (build units only) and `Id`,
  made through `ForBuildUnit`, `ForSystem` and `ForExternalSystem`. Every link is still in
  `SoftwareSystem.Integrations`. The rules now go by the end's kind: both ends exist and differ, both
  are build units in the same component or both are systems, and each point is allowed on its end's
  kind. `LinkTargetsFor(LinkEnd, pointId)` gives verdicts for the other build units in the component,
  or for every other system. The API mirrors this with `LinkEndRef`, and `IntegrationRef` holds two
  of them.
- **A link names the open system by its ID** (D1). Removing an external system drops its links,
  and an ID change re-points them, the same way build units work. The rule that no external system
  shares the open system's ID keeps a system ID unambiguous.
- **"Calls out to" is built in.** `IntegrationCatalog.BuiltIn` adds `system-dependency` →
  `system-dependency-target` in the `calls-out-to` pattern. Both points use `IntegrationIcon.Arrow`
  and are on `ItemKind.System` and `ItemKind.ExternalSystem`. They're automatic and don't block
  loops (request OQ4, OQ6). The existing one-per-pair rule still applies, and a link each way is
  allowed.
- **Files.** Each external system has `external-systems/<id>.json`, recording its owner system's
  ID and the links that start at it. `system.json` gains `integrations`, the links that start at the
  open system. Both use a new `SystemLinkFileDocument` (source point, target system ID, target point,
  pattern). The store works out whether the target is the open system or an external system from
  its ID. The format version goes to 4, and versions 1 to 3 still open. `ItemRef` gains
  `ForExternalSystem`, and `OpenSystem` treats it like the other item files.
- **The ID change event covers systems.** `SystemMapper.IdChangeOf` returns an `ItemIdChange` of
  kind `System` for an `EditSystemDetailsChange` that changes the ID, and of kind `ExternalSystem`
  for an `EditExternalSystemChange`. The world level keeps those boxes where they were.
- **The world level is a new level class** (`WorldLevelViewModel`, `Depth` 0). The System level
  becomes `Depth` 1 and a component's level `Depth` 2. `SystemMapViewModel` holds it, still starts
  on the System level (request OQ3), and puts "World" first in the breadcrumbs. Double-clicking the
  open system's box, or its Open menu item, shows the System level. An external system's box can't
  be opened (request 9). The world level's box menu depends on the selected box: Open for the open
  system; Edit, Rename and Remove for an external system. It's recomputed in `OnSelectionChanged`,
  and right-clicking selects the box before the menu opens. The open system's box can't be removed.
- **Linking code moves into `MapLevelViewModel`.** `StartLinking`, `FinishLinkingOn`,
  `FinishLinkingInEmptySpace`, `AddLink`, `RemoveIntegration` and the remove question's link lines
  move from `ComponentLevelViewModel` to the base, which already holds `Linking`, `Lines` and
  `SelectedLine`. Each linking level overrides two hooks: `LinkEndOf(box)` and
  `AddItemForLink()`, which opens its add dialog and returns the new ID. The System level doesn't
  link, so it overrides neither, and `SourcePointsOf` stays empty there.
- **Ownership colors are app-only** (request 8.4). `MapBoxViewModel` gains `IsExternal`, false by
  default. Only the world level sets it, on external system boxes. `MapCanvas` fills those with a
  gray `ExternalBoxFill`, and every other box with the existing very light blue (`#E8F0FA`, renamed
  `OwnedBoxFill`). Nothing about color reaches Core.
- **The looks are already a border** (request OQ8). `MapCanvas` draws the selected, target and
  not-allowed looks as the box's border color and width, and leaves the fill alone
  (`Map/MapCanvas.cs:533-539`). Every box today is already filled with a very light blue. So request
  breakdown 8.1 and 8.3 need no drawing change for owned boxes; only the gray fill is new. (The
  request marks 8.3 as **B** and says component and build unit boxes have no ownership color today.
  Both are slightly off, but neither changes what gets built.)
- **Tests** follow the existing suites. Core unit tests cover the external system rules, links
  between systems, `LinkEnd` and the new changes. Integration tests cover the store: external system
  files, links in `system.json`, and v3 folders still opening. App unit tests cover
  `WorldLevelViewModel` and the breadcrumbs. Headless UI tests cover adding, editing and removing an
  external system, linking systems, drilling into the open system, and an external system not
  opening.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a link name the open system? | [open-system-end](decisions/open-system-end/question.md) | Decided: By its ID |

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
- C1: added `save-and-open.md` for request 2.3 (keeping external systems and their links in the
  folder), and `edit-open-system.md` for 1.4 (Edit system now checks against external systems and
  re-points links, D1). Covered 9 (no drilling into an external system) in `see-world-view.md`.
- C2: added `ExternalSystem`, `LinkEnd` and the catalog's new points and pattern to the class
  diagram. Actual State and System Folder have no class of their own, so they appear as
  `SoftwareSystem`'s lists and the store's files.
- C3: the app has no HTTP endpoints. The C# contract in `api-contract.md` lists every `IOpenSystem`
  member a flow uses (`AddExternalSystem`, `EditExternalSystem`, `RemoveExternalSystem`,
  `SourcePointsOn`, `LinkTargetsFor`, `AddIntegration`, `RemoveIntegration`, `EditSystemDetails`,
  `Current`), and each appears in a flow.
- C4: added the service-level diagram's folder node, the system folder entry in
  `external-dependencies.md`, the three module docs, and the app's `components.md` and
  `conventions.md`.
- C5: dropped the earlier "second list" option. It isn't a decision, because DRY rules it out. Moved
  the linking code into `MapLevelViewModel` instead of copying it into the world level. Kept color
  out of Core, as the request asks.
