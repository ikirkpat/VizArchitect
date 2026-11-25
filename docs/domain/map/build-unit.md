# Build Unit

A build unit is a part of a [Component](component.md) that stands for one unit of code the
language builds, such as a .NET project. The user adds each one by hand on the component's level of
the map, which they reach by double-clicking the component (or picking Open in its right-click
menu), giving it an ID, a name and, if they like, a description and a code path: where its code
is, inside the system's [Code Location](../storage/code-location.md). It's shown as a box on its
component's level. Like its component, a build unit added outside a plan describes the system as
it is now, so it's part of the system's [Actual State](actual-state.md). Later, an adapter will
read the build unit's code into the levels below it (Folder / Group, Type, Member); for now a build
unit has nothing below it. A build unit has every integration point that's automatic for build
units, and can be linked to another build unit on its component's level with an
[Integration](../integration/integration.md), by dragging or clicking from one of its
[source points](../integration/source-integration-point.md)' icons, shown when hovering over its box.

**Also known as:** "build unit" is the only name in the product. The code path is "the code path to
the build unit" in the request, and the item its right-click menu calls **Edit Code** changes it.

**Rules:**
- A build unit needs an ID and a name. Its description and code path are optional; the code path
  can be set later with Edit Code.
- The ID follows the same format as a component's: only lowercase letters, digits and hyphens,
  starting with a letter. It can be changed later.
- No two build units in the same component can have the same ID, or the same name ignoring capital
  letters. Build units in different components may share an ID or a name.
- The name can't be blank.
- A code path must be inside the system's code location, and is kept relative to it. It can't be
  set until the system has a code location. It doesn't have to exist, and two build units may share
  one.
- Adding or editing a build unit that breaks one of these rules is refused, and the user is told
  why.
- A build unit belongs to exactly one component. Removing the component removes its build units;
  changing the component's ID keeps them.
- The user can edit, rename, change the code path of, or remove a build unit at any time. Removing
  asks first.
- A build unit has every integration point that's automatic for build units, and they can't be
  removed.
- A build unit can't be linked to itself.
- Removing a build unit removes its links, both ways, and the remove question lists them by
  pattern; changing its ID or name keeps them.
- A change to a build unit is unsaved work until the next File → Save.
- Users can drag a build unit's box to rearrange its component's level, but its position isn't
  saved.

**Watch out:** **Edit Code** changes where a build unit's code *is*; it never edits the code
itself. The product notes expect a build unit used by several components to be shown outside them
as a "module" (U5); that isn't built yet, so today every build unit belongs to one component, and
two components can each have a build unit with the same ID.

**In code:**

- **Domain** — `BuildUnit` (`src/Core/VizArchitect.Core/Systems/BuildUnit.cs`), held in
  `Component.BuildUnits` (`src/Core/VizArchitect.Core/Systems/Component.cs`), with its rules
  checked by `SoftwareSystem.AddBuildUnit`, `EditBuildUnit` and `RemoveBuildUnit`
  (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`). The code path is `CodePath`
  (`src/Core/VizArchitect.Core/Systems/CodePath.cs`), made from what the user typed or picked by
  `OpenSystem.CodePathFor` (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`). Changes to it are
  `AddBuildUnitChange`, `EditBuildUnitChange` and `RemoveBuildUnitChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — one `build-units/<component-id>.<build-unit-id>.json` file per build unit in the
  system folder, recording its component's ID and its code path, shaped by `BuildUnitFileDocument`
  (`src/Core/VizArchitect.Core/Storage/BuildUnitFileDocument.cs`) and written by
  `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — shown on a component's level of the map (`ComponentLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs`). Added from that
  level's right-click menu and edited from a box's right-click menu (Edit, Rename, Edit Code,
  Remove), in the "Add build unit" and "Edit build unit" dialogs (`BuildUnitDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs`, and
  `BuildUnitDialog`, `src/Apps/VizArchitect.App.Desktop/Views/BuildUnitDialog.axaml`), the "Rename
  build unit" dialog (`RenameBuildUnitDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/RenameBuildUnitDialogViewModel.cs`) and the "Edit
  code" dialog (`CodePathDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodePathDialogViewModel.cs`, and `CodePathDialog`,
  `src/Apps/VizArchitect.App.Desktop/Views/CodePathDialog.axaml`). The code path field, with Browse
  file… and Browse folder…, is `CodePathFieldViewModel`
  (`src/Apps/VizArchitect.App.Desktop/ViewModels/CodePathFieldViewModel.cs`) and `CodePathField`
  (`src/Apps/VizArchitect.App.Desktop/Views/CodePathField.axaml`).

**Related:**

- **belongs to** [Component](component.md) — one component; the build unit's ID and name are
  unique within it
- **has its code in** [Code Location](../storage/code-location.md) — its code path is relative to
  the system's code location
- **has many** [Source Integration Point](../integration/source-integration-point.md) — every
  automatic one
- **has many** [Target Integration Point](../integration/target-integration-point.md) — every
  automatic one
- **is the source of** [Integration](../integration/integration.md) — the build units it links to
- **is the target of** [Integration](../integration/integration.md) — the build units that link to
  it

**Sources:** [Request 003](../../../specs/003-component-build-units/request.md),
[Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Product discovery](../../product/discovery.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`
