# Build Unit

A build unit is a part of a [Component](component.md) that stands for one unit of code the
language builds, such as a .NET project or a TypeScript project. The user adds each one by hand on the component's level of
the map, which they reach by double-clicking the component (or picking Open in its right-click
menu), giving it an ID, a name and, if they like, a description and a code path: where its code
is, inside the system's [Code Location](../storage/code-location.md), and a
[language adapter](../adapters/language-adapter.md). It's shown as a box on its
component's level. Like its component, a build unit added outside a plan describes the system as
it is now, so it's part of the system's [Actual State](actual-state.md). Its language adapter
reads its code into the levels below it when the user generates or refreshes it: its
[namespaces](code/namespace.md) or [code folders](code/code-folder.md) (depending on the system's
grouping), [code files](code/code-file.md), public and internal [types](code/type.md) and
[members](code/member.md), and the links between them. The user drills into its box to see them. A build unit can
also be added automatically, with filled-in details, when another build unit's code uses one that
doesn't exist yet. A build unit has every integration point that's automatic for build
units, and can be linked to another build unit on its component's level with an
[Integration](../integration/integration.md), by dragging or clicking from one of its
[source points](../integration/source-integration-point.md)' icons, shown when hovering over its box.
A build unit can be moved to another component, with its code and links, inside or outside a plan:
by dragging it onto another component on a component's level, with Move to Component… (Ctrl+M) on
one or more selected build units, from the Edit dialog, or with the command-line app's move.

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
- It can be moved to another component at any time; its code, code path and links go with it, and
  its links may then join build units in different components. A move is refused if the other
  component already has a build unit with its ID or name. Moving several at once skips the ones
  already in the target component; any other refusal moves none of them.
- The user can edit, rename, change the code path of, or remove a build unit at any time. Removing
  asks first. It can be removed from any level it's shown on, including another component's.
- A build unit has every integration point that's automatic for build units, and they can't be
  removed.
- A build unit can't be linked to itself.
- Removing a build unit removes its links, both ways, and the remove question lists them by
  pattern; changing its ID or name keeps them.
- A change to a build unit is unsaved work until the next File → Save in the desktop app; the command-line app saves it straight away.
- Users can drag a build unit's box to rearrange its component's level, but its position isn't
  saved. Dropping it (with any other selected build units) on the viewed component's space or
  another component's box moves it into that component; the component is outlined in blue while
  the drag is over it, or shown as not allowed when the move would be refused.
- The user picks a build unit's language adapter; one without an adapter can't be generated.
- A C# build unit's code path must point to a project file. A TypeScript build unit's code path
  must point to a folder, a `package.json` or a TypeScript project file.
- A build unit's contents come only from its code; they can't be added, changed or removed by hand
  outside a plan.
- A build unit's code is read only when the user generates or refreshes it: from its menu, with
  Refresh all, or after confirming when it's added or its code path is set. A refresh makes its
  contents match the code exactly.
- A build unit shows when its code was last generated, or "Never generated".
- If its code can't be found, nothing is generated, and contents from before are kept and marked
  "code not found".
- When generating finds that the code uses another build unit that hasn't been generated, that one
  is added to the run. One that doesn't exist is reused by code path if it exists elsewhere in the
  system, or else added to the same component with its details filled in, a number added to a
  taken ID or name.
- Each build unit is generated at most once per run.
- A run reads up to this machine's generation limit of build units at the same time (5 unless
  changed in the machine's settings, or by the command-line option for one run). The result is the
  same as reading them one after another.
- If reading a build unit fails unexpectedly, it gets a code problem and keeps its contents from
  before, and the run carries on.
- A build unit added or generated along the way is marked new until the system is closed.
- The nodes inside the scope being viewed are drawn a slightly darker blue; another owned build
  unit shown on its map, and nodes from elsewhere in the same build unit shown at its edge, are
  drawn light blue. It starts closed; expanded, it shows only the nodes linked with the
  viewed one, each closed until it's expanded too.
- Open in Editor opens the file the code path points to, at the top, in the architect's code
  editor. It isn't offered when the code path points to a folder or isn't set.
- A plan can add, change, rename, move or remove one; while the plan is open, it's drawn green,
  yellow or red instead of blue, and it's modified whenever the plan changes anything inside it.
- It can be placed in a region, outside or in a plan. That never changes the parent it belongs to. Everything
  inside it is implicitly in the region too and can't be placed in another.

**Watch out:** **Edit Code** changes where a build unit's code *is*; it never edits the code
itself. The product notes expect a build unit used by several components to be shown outside them
as a "module" (U5); that isn't built yet, so today every build unit belongs to one component, and
two components can each have a build unit with the same ID. The request calls other build units
of the system "external build units"; they're owned, and aren't
[External Packages](external-package.md).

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
  (`src/Apps/VizArchitect.App.Desktop/Views/CodePathField.axaml`). The box's right-click menu
  also offers Open in Editor (Ctrl+G).
- **API** — where the file its code path points to is on this machine, as `CodeSpotDto` on its
  `CodeBoxDto` (`src/Core/VizArchitect.Core.Api/`), found by `CodeSpotFinder`
  (`src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs`).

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
- **has many** [Namespace](code/namespace.md)
- **has many** [Code Folder](code/code-folder.md)
- **has many** [Code File](code/code-file.md)
- **has many** [Type](code/type.md)
- **is read by** [Language Adapter](../adapters/language-adapter.md) — the one the user picked
- **uses** [External Package](external-package.md)
- **is opened in** [Code Editor](../tools/code-editor.md) — the file its code path points to
- **is part of** [Plan](../planning/plan.md) — when added in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)
- **can be drawn in** [Folded Box](code/folded-box.md) — when it's open and part of a run of open boxes that each show only the next
- **can be placed in** [Region](region.md) — at most one

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 030](../../../specs/030-move-build-units-anywhere/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 003](../../../specs/003-component-build-units/request.md),
[Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Request 011](../../../specs/011-jump-to-code/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`
