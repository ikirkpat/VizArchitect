# Component

A component is a deployable part of a system, and the level of the map just below
[System](system.md). The user adds each one by hand on the System level of the map, giving it an
ID, a name and, if they like, a description; nothing at this level comes from the code. It's shown
as a box on the System level of the map. Components added outside a plan describe the system as it
is now, so they're part of the system's actual state. A component holds
[build units](build-unit.md), which the user adds by hand or generation adds when code uses a build
unit that doesn't exist yet: the user double-clicks its box (or picks Open in its right-click
menu) to drill down to its own level of the map, where its build units are shown.

**Also known as:** "Container" in early product discovery, to match C4; renamed to "Component" to
match `docs/architecture/`.

**Rules:**
- A component needs an ID and a name. Its description is optional.
- The ID is typed by the user and follows the same format as a system's: only lowercase letters,
  digits and hyphens, starting with a letter. It can be changed later.
- No two components in a system can have the same ID.
- No two components in a system can have the same name, ignoring capital letters ("Orders" and
  "orders" count as the same name). The name can't be blank.
- Adding or editing a component that breaks one of these rules is refused, and the user is told
  why.
- A component belongs to exactly one system. When the system's ID changes, its components follow.
- The user can rename a component, change its description, or remove it at any time. Removing asks
  first, and anything the component owns is removed with it.
- Removing a component removes its build units. Changing its ID keeps them.
- A change to a component is unsaved work until the next File → Save in the desktop app; the command-line app saves it straight away.
- Users can drag a component's box to rearrange the map, but its position isn't saved.
- A build unit added by generation goes in the component of the build unit whose code uses it; a
  number is added to its ID or name if taken.
- A plan can add, change, rename, move or remove one; while the plan is open, it's drawn green,
  yellow or red instead of blue, and it's modified whenever the plan changes anything inside it.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**Watch out:** "component" in `docs/architecture/components/` means one of VizArchitect's own
deployable services, documented for developers of this product. A Component here is a part of
the user's system, shown on the map. The name was chosen to match that folder, but the two are
about different systems.

**In code:**

- **Domain** — `Component` (`src/Core/VizArchitect.Core/Systems/Component.cs`), with its rules
  checked by `SoftwareSystem` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`), its ID
  format in `ItemId` (`src/Core/VizArchitect.Core/Systems/ItemId.cs`) and name rules in
  `ItemName` (`src/Core/VizArchitect.Core/Systems/ItemName.cs`). Changes to it are
  `AddComponentChange`, `EditComponentChange` and `RemoveComponentChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — one `components/<id>.json` file per component in the system folder, recording its
  system's ID (its build units have their own files, see [Build Unit](build-unit.md)), shaped by `ComponentFileDocument`
  (`src/Core/VizArchitect.Core/Storage/ComponentFileDocument.cs`) and written by
  `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — shown on the System level of the map (`SystemLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs`). Added from the map's
  right-click menu on empty space and opened or edited from a box's right-click menu (Open, Edit,
  Rename, Remove), in the "Add component" and "Edit component" dialogs (`ComponentDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentDialogViewModel.cs`) and the "Rename
  component" dialog (`RenameComponentDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/RenameComponentDialogViewModel.cs`, and
  `RenameDialog`, `src/Apps/VizArchitect.App.Desktop/Views/RenameDialog.axaml`). Drawn as a box on
  the map (`MapBoxViewModel`, `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs`, and
  `MapCanvas`, `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`), at the spot `BoxPlacements`
  (`src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs`) keeps while the system is open. Its
  own level is a `ComponentLevelViewModel`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs`), opened by
  `SystemMapViewModel.OpenComponent`.

**Related:**

- **belongs to** [System](system.md) — one system; the component's ID and name are unique within
  it
- **is part of** [Actual State](actual-state.md) — when added outside a plan
- **has many** [Build Unit](build-unit.md) — added by hand on the component's level of the map or
  by generation;
  their IDs and names are unique within the component
- **is part of** [Plan](../planning/plan.md) — when added in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)
- **can be placed in** [Region](region.md) — at most one

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 001](../../../specs/001-initialize-system-components/request.md),
[Request 003](../../../specs/003-component-build-units/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md), [Design notes](../../product/design-notes.md),
`src/Core/VizArchitect.Core/Systems/`, `src/Core/VizArchitect.Core/Editing/Changes/`,
`src/Core/VizArchitect.Core/Storage/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Desktop/Map/`
