# Architecture doc changes

No new service, module or test suite. `service-level-diagram.md` doesn't change: no new project,
data store or package.

## `services.md`

**Shared Libraries**: in the `VizArchitect.Core` row, set Purpose to "Product logic shared by
every front end: systems, components, build units and the links between them, the built-in
integration catalog, unsaved changes, system folder and code location storage". In the
`VizArchitect.Domain.Common` row, add `ItemKind` and `IntegrationIcon` to the list of types.

## `external-dependencies.md`

**System folder**: replace "and one `build-units/<component-id>.<build-unit-id>.json` per build
unit, recording its owner component's ID and its code path relative to the code location." with
"and one `build-units/<component-id>.<build-unit-id>.json` per build unit, recording its owner
component's ID, its code path relative to the code location, and the links that start at it (each
by its source point, target build unit, target point and pattern IDs). `system.json`'s format
version is 3; folders written as version 1 or 2 still open."

## `modules/VizArchitect.Core.md`

- **Project layout → `Systems/`**: add "`Integration` and `BuildUnitRef` (a link between two
  build units, held in `SoftwareSystem.Integrations`), and `Systems/Integrations/`: the built-in
  integration catalog (`IntegrationCatalog.BuiltIn`, `SourceIntegrationPoint`,
  `TargetIntegrationPoint`, `IntegrationPattern`, `IntegrationPair`). The catalog is fixed in code
  and never saved; links refer to its entries by ID."
- **Project layout → `Editing/Changes/`**: add `AddIntegrationChange` and
  `RemoveIntegrationChange` to the list.
- **Every change goes through `OpenSystem.Apply`**: add after the `RemoveComponentChange` sentence:
  "A link is saved in its source build unit's file, so `AddIntegrationChange` and
  `RemoveIntegrationChange` write that file. `RemoveBuildUnitChange`, `RemoveComponentChange`, and
  `EditBuildUnitChange` / `EditComponentChange` with a new ID also write the files of other build
  units whose links pointed at what changed, worked out in `ApplyTo` with
  `SoftwareSystem.SourcesLinkingTo`."
- **Domain rules → Rules in the code today**: add "A link joins a source point on one build unit to
  a target point on another build unit in the same component, through a pattern that pairs the two
  points. Both points must be allowed on build units. There's at most one link per pair between the
  same two build units. When the source point or the pattern blocks loops, a link that would lead
  back to its source through that pattern's links is refused. Removing a build unit or component
  removes the links touching it; an ID change re-points them. `LinkTargetsFor` gives a verdict per
  build unit using the same checks."
- **The system folder**: change "`FormatVersion` (`JsonSystemFolderStore.FormatVersion`, now `2`;
  version 1 folders, which have no build units, still open)" to "`FormatVersion`
  (`JsonSystemFolderStore.FormatVersion`, now `3`; version 1 folders, which have no build units,
  and version 2 folders, which have no links, still open)". Add: "A build unit's file holds its
  outgoing links as `integrations` (`IntegrationFileDocument`), by ID."

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add `IntegrationDto`, `IntegrationRef`, `SourcePointDto`, `LinkTargetsDto`,
  `LinkPairDto`, `LinkTargetDto` to the DTO list, and drop `ItemKind` (moved to Domain.Common).
- **One method per user action**: add `SourcePointsOn` and `LinkTargetsFor` to the list of reads.

## `modules/VizArchitect.Domain.Common.md`

- **Project layout**: add `ItemKind` (the kinds of map item, used by the Api's ID change and by
  Core's integration points) and `IntegrationIcon` (which icon an integration point shows; the app
  draws it).

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → The screen**: add after "Actions on what's under the pointer are in
right-click menus.":

- **Build units are linked by dragging or clicking from a hover icon.** Hovering a build unit shows
  its source integration points' icons beside it, each named in a tooltip. Dragging from one, or
  clicking it and moving, draws an arrow. Build units under the pointer show a target look (a
  different color from the selection look) or a not-allowed look with Core's reason. Letting go,
  or clicking again, links them; doing it on empty space adds a build unit first. Escape, a
  right-click, or focus moving away cancels. Links are lines with arrowheads, labeled with their
  pattern's name.

Change "The selected item is removed with Delete or Backspace, which asks first, as the menu's
Remove does." to "**The selected item is removed with Delete or Backspace**, as the menu's Remove
does. Removing a box asks first; removing a link doesn't. One thing (a box or a line) is selected
at a time."

**Design Patterns → Views**: add to "Custom-drawn controls for the map." after "right-click menus":
"It also draws the level's lines and, while linking, the arrow and the target and not-allowed
looks. It hands pointer input for linking to the level view model. `LinkGeometry` (icon spots, line
ends, arrowheads, hit tests) and `LinkGesture` (drag or click, pan or activate) are plain classes in
`Map/`, like `BoxLayout`."

**Design Patterns → View models**: add to "One view model per map level." after "its open and
remove commands": "its lines (`MapLineViewModel`), selected line and line menu, and, on levels
that link items, its `LinkingViewModel`, which holds the verdicts `IOpenSystem.LinkTargetsFor`
returned when linking started."

## `components/vizarchitect-app-desktop/components.md`

- **Map drawing (`Map/`)**: add to the `MapCanvas.cs` bullet: "It shows a hovered build unit's
  source point icons, draws lines and the linking arrow, shows the target and not-allowed looks,
  selects a line on a click near it, and opens `LineMenu` on a right-click near it." Add bullets:
  "`LinkGeometry.cs` works out icon spots, line ends, arrowheads, label spots and whether a point is
  near a line." "`LinkGesture.cs` tells a drag from a click when linking, and a pan from an
  activation." "`IntegrationIcons.cs` draws each `IntegrationIcon`."
- **View Models → Main window and map**: `MapLevelViewModel` row, add `Lines`, `SelectedLine`,
  `LineMenuItems`, `Linking`, `SourcePointsOf`, `StartLinking`, `FinishLinkingOn`,
  `FinishLinkingInEmptySpace`, `CancelLinking`. `ComponentLevelViewModel` row, add "lines for its
  build units' links; linking from a build unit's source points; Remove link". Add rows:
  "`LinkingViewModel` | The link being drawn: source box, source point, and the verdicts from
  `IOpenSystem.LinkTargetsFor`." and "`MapLineViewModel` | One link's line: the link, its two box
  keys, and its label."
- **Dialog view models**: `BuildUnitDialogViewModel` row, add "`AddedId` is the new build unit's ID
  after an add".
- **Views → Windows and dialogs**: `SystemMapView` row, add "the `LineMenu` (built from the level's
  line menu items)".
