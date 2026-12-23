# Architecture doc changes

No new service, shared module or test suite.

## `docs/architecture/services.md`

- **Deployed Services → `VizArchitect.App.Cli`**, Purpose: add "lists, shows, adds, edits, removes and
  arranges regions, places nodes in them, and connects them with the `link` commands; `map show` gives a
  level's regions and takes `world` and `region:<id>` as scopes".
- **Deployed Services → `VizArchitect.App.Desktop`**, Purpose: add "drawing the system's regions
  (six shapes with a dashed border, solid or hollow) on every level through the Architectural Shape
  View, which each window turns on or off; placing nodes in them, nesting, dividing into sub-regions, surrounding one with another,
  connecting, coloring, moving,
  resizing and turning them; and opening one as a level of its own".
- **Shared Libraries → `VizArchitect.Core`**: add "regions, the nodes placed in them and their saved
  arrangement on each level".
- **Shared Libraries → `VizArchitect.Core.Api`**: add "`RegionDto`, the region writes and the checks
  that say what they'd drop".
- **Shared Libraries → `VizArchitect.Domain.Common`**: add `RegionColor` and `RegionShape`.

## `docs/architecture/service-level-diagram.md`

- **Internal Services & Data Stores**: the `SystemFolder` node becomes "`<system-id>.vas` (v12) +
  components/ + build-units/ + external-systems/ + regions/ + plans/ (+ threads) + .vizarchitect.lock",
  with its last line unchanged.
- **Caveats**: add `Avalonia.Controls.ColorPicker` to the NuGet packages built into the desktop app.

## `docs/architecture/external-dependencies.md`

- **Data Stores → System folder**: add "one `regions/<id>.json` per region, recording its ID, name,
  description, shape (solid or hollow), color, the region it's nested in, the region in its middle, its
  number if it's a sub-region, its home level, the nodes placed in it, its position, rotation, size, middle
  size, place and share on each level, and the links that start at it. Regions are always kept in the system
  folder, whatever `codeArtifacts` says." Change the format version to "12, which adds `regions/`;
  folders without it open with no regions."

## `docs/architecture/modules/VizArchitect.Core.md`

- **Project layout**:
  - `Systems/`: `Region`, `PlacedNode`, `RegionArrangement`, `RegionNesting`, `RegionSurrounding` (which
    region is in which middle), `RegionDivision` (the order and shares of sub-regions),
    `RegionPastelPicker`, and
    `SoftwareSystem.Regions.cs`. `GroupHome` is now `MapLevelKey`, which also names the world.
    `CodeOwner` and `LinkEnd` also name a region.
  - `Systems/Integrations/`: the "depends on" and "results in calls to" patterns; "`RollUpFor` gives
    'depends on' whenever an end is a region".
  - `Editing/Changes/`: `AddRegionChange`, `EditRegionChange`, `RemoveRegionChange`,
    `MoveToRegionChange`, `ArrangeRegionsChange`, `SurroundRegionChange`, `AddSubRegionChange`,
    `MakeSubRegionChange`, `MoveSubRegionChange`, `ShareRegionEquallyChange`.
  - `Planning/`: `RegionEntry` (arrangements as `arrangement.<part>.<level>` fields) and
    `RegionPlacementEntry` (one per placed node, applied last). "A sub-region's place is saved in its entry
    but is never a change: `PlannedSystem` leaves it out of statuses and `ChangedPlaces`."
  - `CodeMaps/`: "`RegionPlacer` picks the regions a level shows, moves placed boxes into them, and
    names the closed region a line ends at. `CodeMapBuilder` also builds the world and an opened region."
  - `Storage/`: `RegionFiles`, `RegionFileDocument`, `ItemRef.ForRegion`.
  - `ApiAdapters/`: `OpenSystemApi.Regions.cs`, and the new reads in `ReadSnapshot`'s list.
- **Domain rules live in `Systems/`**: add "What a region move drops is worked out by one rule,
  `SoftwareSystem.WhatMoveDrops`, used by both the check read and the write." Add "The edge between a
  hollow region and the one it surrounds is saved once, as the outer one's middle size, so the two can't
  disagree."
- **The system folder: one JSON file per item**: add `regions/<id>.json` and `RegionsFolderName`;
  "region files always go to `SystemPlaces.SystemFolder`"; region files are among the indented ones; the
  format version is "now `12`, which adds `regions/`; version 11 and older folders open with none".
- **Bad files become `SystemFolderException`**: add "a region that names a missing component, build
  unit, external system or region, is nested or surrounded in a circle, or shares a node or the region in
  its middle with another region. A missing
  code item, package or package group is kept instead, since it may not be on this machine."

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- **One method per user action**: add "Regions have their own writes (`AddRegion`, `EditRegion`,
  `SetRegionColor`, `RemoveRegion`, `MoveToRegion`, `ArrangeRegions`, `ResetRegions`, `SurroundRegion`,
  `AddSubRegion`, `MakeSubRegion`, `MoveSubRegion`, `ShareRegionEqually`). Since writes
  return nothing, what one would drop is read first: `MoveToRegionCheckFor`, `SurroundCheckFor`,
  `RegionRemovalCheckFor` and
  `PlacementsDroppedByMove`. `RegionTargetsFor` gives a refused reason (or none) per region for a drag.
  These reads are safe from any thread." Add "`CodeMapRequest.ShowsRegions` and
  `FindRequest.ShowsRegions` are off unless asked for. `CodeScopeRef` also names the world, and an opened
  region through its box."

## `docs/architecture/modules/VizArchitect.Domain.Common.md`

- **Project layout**: add `RegionColor` ("a `#RRGGBB` color") and `RegionShape`; `ItemKind` adds
  `Region` and `RegionPlacement`; `IntegrationIcon` adds `DependsOn` and `ResultsInCalls`.
- **Value types check themselves**: add `RegionColor.Parse`.

## `docs/architecture/components/vizarchitect-app-desktop/conventions.md`

- **The screen**:
  - View menu: add "Architectural Shape View (kept per window, copied on split, otherwise on, never
    saved)".
  - "The map is driven by the mouse and keyboard": change "Zoom, pan and box positions are screen state
    only" to add "except a region's position, rotation and size, which are saved with the system for each
    level. Changing them is unsaved work and needs the edit lock." Change Reset Layout to "it also resets
    the level's regions, which is unsaved work; while read only it leaves them".
  - "The map has levels": add "An opened region is a level too. Turning the view off moves its tab to
    the System level."
  - Add "**Regions.** Drawn with a dashed border, a lighter fill and a darker border of the region's
    color. A placed node is drawn in its region instead of its parent box. A region is dragged to move
    it, by its edges or corners to resize it, and by its anchor to turn it. Core is asked once, on
    release. A hollow region and the one in its middle share an edge and move together. A sub-region is
    a slice of the region around it, or a segment of its band; it's dragged to reorder it and by its
    borders to resize it. A region that grows to fit its contents only grows on screen."
- **Design Patterns → Views**: add "Map math for regions is plain classes in `Map/` (`RegionGeometry`,
  `RegionOutline`, `RegionLayout`, `OnionLayout`, `RegionSlicer`, `RegionHandles`, `RegionDrop`,
  `RegionTones`)."
- **Design Patterns → View models**: add `RegionLevelViewModel` to the levels; `RegionColorField` to the
  shared fields; "What a drop or move would drop is asked of Core first, then confirmed (`RegionMoves`)."

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

- **Views → Windows and dialogs**: add `RegionDialog`, `RegionColorDialog`, `MoveToRegionDialog`, and the
  `RegionColorField` user control (pastels, the package's ring and brightness slider).
- **Map drawing**: add `MapCanvas.Regions.cs` and the eight region classes. `LinkGeometry` ends lines on a
  region's outline. `BoxPlacements` "keeps saved
  regions where they are and lays the rest out around them". Change "Positions aren't saved" to "Only
  regions' positions are saved, through Core".
- **View Models → Main window and map**: add `RegionLevelViewModel`, `RegionMenu`, `RegionMoves` and
  `NodeMenus`. `WorldLevelViewModel` and `SystemLevelViewModel` "take their boxes' nesting and lines from
  `CodeMapFor` while regions show". `MapViewState`, `MapPlace` and `CodeShowOptions` add the view's state
  and a region place.
- **View Models → Dialog view models**: add the region dialogs' and color field's view models.
- **Plan panels**: the palette's Region entry and the region draft.

## `docs/architecture/components/vizarchitect-app-desktop/component-diagram.md`

- **Static View**: add the region classes to the `Canvas`, `MainVm` and `DialogVms` nodes,
  `regions/*.json` to the system folder node, and "`Avalonia.Controls.ColorPicker` (external)" with an
  arrow from `Windows`.
- **Caveats**: "Box positions are not saved" becomes "Only regions' positions are saved".

## `docs/architecture/components/vizarchitect-app-cli/conventions.md`

- **Interface Design**: add `region` to the groups. Add "`place`, `take-out`, `arrange` and `share-equally` are used only
  by `region`. Region connections are made with `link`
  ([decision D5](../../../../specs/033-architectural-shape-regions/architecture/decisions/cli-region-commands/question.md)).
  Nesting, dividing and surrounding are options on `region add` and `region edit`
  ([decision D8](../../../../specs/033-architectural-shape-regions/architecture/decisions/cli-division-commands/question.md))."
  Add `world`, `region:<id>` and `node-in-region:<box>` to the text forms. Add "The app never asks
  before a change: it reads what will be dropped and reports it with the result."

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- **Command groups**: add "`RegionCommands` | `region list`, `show`, `add`, `edit`, `remove`, `revert`,
  `place`, `take-out`, `arrange`, `share-equally`". Add `MoveReports`.
- **Text forms**: `ScopeText` reads and writes the new forms.
- **Output**: add `RegionOutput`, and the region look on `BoxOutput`.

## `docs/architecture/components/vizarchitect-app-cli/component-diagram.md`

- **Static View**: add `RegionCommands` to the `Groups` node.

## `docs/architecture/test-suites/performance-tests/README.md`

- Add "a level with regions" to the timed map actions.

## Outside `docs/architecture/`

- `docs/cli/` (`commands.md`, `answers-and-failures.md`, `guides/`, `vizarchitect.1`): the `region`
  group and the changed commands. The CLI conventions ask for this in the same change.
- `docs/domain/`: as listed in the request's **Domain changes**.
