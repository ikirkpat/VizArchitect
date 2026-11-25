# Architecture doc changes

No new service, module or test suite. "External systems" here are items on the user's map. The
`External Systems` section of `external-dependencies.md` (outside systems VizArchitect itself talks
to) doesn't change: the app still talks to none.

## `services.md`

**Shared Libraries**:
- `VizArchitect.Core` row, Purpose: "Product logic shared by every front end: systems, their
  external systems, components, build units and the links between them, the built-in integration
  catalog, unsaved changes, system folder and code location storage; implements
  `VizArchitect.Core.Api` and registers itself with `AddVizArchitectCore`".
- `VizArchitect.Domain.Common` row: no change to the type list (`ItemKind` and `IntegrationIcon`
  gain values only).

**Deployed Services**: `VizArchitect.App.Desktop` Purpose: "Desktop app for creating, opening,
editing and saving systems, the external systems they talk to, their components and the components'
build units".

## `service-level-diagram.md`

**Internal Services & Data Stores**: the folder node becomes
`SystemFolder[("System folder\nsystem.json + components/ + build-units/ + external-systems/")]`.
Nothing else changes.

## `external-dependencies.md`

**System folder**: replace "`system.json` at the root (format version, ID, name, description,
optional shared code location as a relative path, last refreshed time)" with "`system.json` at the
root (format version, ID, name, description, optional shared code location as a relative path, last
refreshed time, and the "calls out to" links that start at the system, each by its source point,
target system ID, target point and pattern IDs)". After the build unit sentence, add: "and one
`external-systems/<id>.json` per external system, recording its owner system's ID and the links that
start at it, in the same shape as the system's links." Replace "`system.json`'s format version is 3;
folders written as version 1 or 2 still open." with "`system.json`'s format version is 4; folders
written as version 1, 2 or 3 still open."

## `modules/VizArchitect.Core.md`

- **Project layout → `Systems/`**: replace "plus `Integration` and `BuildUnitRef` (a link between
  two build units, held in `SoftwareSystem.Integrations`)" with "plus `ExternalSystem` (a system the
  open system talks to, held in `SoftwareSystem.ExternalSystems`, with its members in the partial
  file `SoftwareSystem.ExternalSystems.cs`), and `Integration` and `LinkEnd` (a link between two
  build units in one component, or between two systems; each end names a build unit or a system,
  and all are held in `SoftwareSystem.Integrations`)". In the catalog sentence, add
  "`calls out to`" alongside the existing pattern.
- **Project layout → `Editing/Changes/`**: add `AddExternalSystemChange`,
  `EditExternalSystemChange` and `RemoveExternalSystemChange` to the list.
- **Project layout → `Storage/`**: "`ItemRef` names one item file (the system's, a component's, a
  build unit's, or an external system's)". Add `ExternalSystemFileDocument` and
  `SystemLinkFileDocument` to the file shapes.
- **Every change goes through `OpenSystem.Apply`**: replace "A link is saved in its source build
  unit's file, so `AddIntegrationChange` and `RemoveIntegrationChange` write that file." with "A link
  is saved in its source's file (a build unit's, an external system's, or `system.json`), so
  `AddIntegrationChange` and `RemoveIntegrationChange` write that file." Add
  `RemoveExternalSystemChange` and `EditExternalSystemChange` with a new ID to the list of changes
  that also write the files of other items whose links pointed at what changed, worked out with
  `SoftwareSystem.SourcesLinkingTo` and `LinkFiles`. Add: "`EditSystemDetailsChange` with a new ID
  also rewrites every external system file, since each records its owner's ID."
- **Domain rules → Rules in the code today**: add "External system IDs use the same format; IDs and
  names (ignoring capital letters) are unique among external systems and can't match the open
  system's, and the open system's can't match theirs." Replace the link rule's first sentence with
  "A link joins a source point on one item to a target point on another, through a pattern that pairs
  the two points: two build units in the same component, or two systems (the open system or external
  systems). Each point must be allowed on its end's kind." Add: "A link names the open system by its
  ID; an ID change re-points it. Removing an external system removes the links touching it; an ID
  change re-points them. `LinkTargetsFor` gives a verdict per build unit in the component, or per
  system."
- **The system folder**: add "one `external-systems/<id>.json` per external system, recording its
  owner's ID and its outgoing links" to the list of files, and `ExternalSystemsFolderName` to the
  constants. Replace the format version sentence with "`FormatVersion`
  (`JsonSystemFolderStore.FormatVersion`, now `4`; version 1 folders, which have no build units,
  version 2 folders, which have no links, and version 3 folders, which have no external systems,
  still open)". Add: "`system.json` and each external system's file hold their outgoing links as
  `integrations` (`SystemLinkFileDocument`), naming the target system by ID." Add to the list of
  wrapped load problems: "an external system file owned by another system, and a link to a system
  that isn't there".
- **Value types are built through named factories**: add `ItemRef.ForExternalSystem` and
  `LinkEnd.ForBuildUnit` / `ForSystem` / `ForExternalSystem`.

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add `ExternalSystemDto` and `LinkEndRef` to the DTO list.
- **No domain types**: no change.
- **One method per user action**: no change to the list of reads. `LinkTargetsFor` now takes a
  `LinkEndRef`.
- **The change event**: replace "It says the item's kind and, for a build unit, its component" with
  "It says the item's kind (component, build unit, system or external system) and, for a build unit,
  its component".

## `modules/VizArchitect.Domain.Common.md`

- **Project layout**: `ItemKind` "(the kinds of map item: component, build unit, system and external
  system; used by the Api's ID change and link ends, and by Core's integration points)", and
  `IntegrationIcon` "(which icon an integration point shows, package or arrow; the app draws it)".

## `components/vizarchitect-app-desktop/components.md`

- **Windows and dialogs**: `ItemDetailsDialog` row, "used for New system, Edit system, Add
  component, Edit component, Add external system and Edit external system". `RenameDialog` row,
  "Renames a component, build unit or external system".
- **Map drawing**: after "opens `MapMenu` or `BoxMenu` on a right-click", add "It fills a box with
  `ExternalBoxFill` (gray) when its `IsExternal` is set, and with `OwnedBoxFill` (very light blue)
  otherwise; the looks only change the border." In the link part, replace "a hovered build unit's
  source point icons" with "a hovered box's source point icons".
- **Main window and map** table:
  - `SystemMapViewModel`: "`Breadcrumbs` (World, the system, then the component shown), and the
    current `Level`, which starts at the System level. `GoToWorldCommand` shows the world level;
    `OpenComponent` …; `GoToSystemLevelCommand` goes back."
  - `MapLevelViewModel`: add "The linking and link-removing commands are shared here: each linking
    level gives `LinkEndOf(box)` and `AddItemForLink()`. `LinkCountLines` lists links by pattern for
    remove questions."
  - New row `WorldLevelViewModel`: "The world level (`Depth` 0): a box for the open system and one per
    external system (`IsExternal`), and a line per "calls out to" link. Add, Edit, Rename, Remove
    external system; Open on the open system's box only, which shows the System level; linking from
    a system's source points. Its box menu depends on the selected box. Reads `ItemIdChange` (kinds
    `System` and `ExternalSystem`) to set `PreviousKey`."
  - `SystemLevelViewModel`: add "(`Depth` 1)". `ComponentLevelViewModel`: add "(`Depth` 2)", and
    replace "linking from a build unit's source points; Remove link (no question)" with "its
    `LinkEndOf` and `AddItemForLink` for linking build units".
  - `MapBoxViewModel`: add "and `IsExternal`, set for external systems' boxes, which are drawn gray".
- **Dialog view models** table: add `ExternalSystemDialogViewModel` ("`ForAdd` / `ForEdit`; calls
  `IOpenSystem.AddExternalSystem` or `EditExternalSystem`. `AddedId` is the new external system's ID
  after an add.") and `RenameExternalSystemDialogViewModel` ("Derives `RenameDialogViewModel`; calls
  `IOpenSystem.EditExternalSystem`, keeping the description.").
- **VizArchitect.Core.Api, Domain.Common and Core**: add `ExternalSystemDto` to the DTOs the app
  reads, and `ExternalSystem` to the **Systems** list.
- **Data stores → System folder**: add `external-systems/<id>.json` to the list of files.

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → The screen**:
- **The map has levels**: replace the first sentence with "The world level shows the open system and
  the external systems it talks to; double-clicking the open system's box, or picking Open in its
  menu, shows the System level, which shows components. External systems can't be opened." Add:
  "Opening a system starts on the System level. Breadcrumbs start with World."
- **Actions on what's under the pointer**: in the empty-space list add "World: Add external system",
  and in the item list add "open system: Open; external system: Edit, Rename, Remove".
- **Build units are linked by dragging or clicking from a hover icon**: rename to "**Items are
  linked by dragging or clicking from a hover icon.**" Replace "Hovering a build unit" with "Hovering
  a build unit, or a system in the world level,". Replace "doing it on empty space adds a build unit
  first" with "doing it on empty space adds a build unit (or an external system) first".
- Add a bullet: "**Boxes show who owns them.** Boxes owned by the open system are very light blue
  on every level; external systems are gray. Selection and the linking looks change only the border.
  The colors are drawn by the app and never saved."
- **The selected item is removed with Delete or Backspace**: add "The open system's box can't be
  removed."

**Code organization → View models → One view model per map level**: add "The linking commands live
in `MapLevelViewModel`; a level that links items overrides `LinkEndOf(box)` and
`AddItemForLink()`." Replace "keeps one level object per component visited" with "keeps the world
level, the System level, and one level object per component visited".
