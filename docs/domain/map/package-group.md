# Package Group

A package group is a named set of [External Packages](external-package.md) that an architect or
agent puts together by hand, so the map can treat those packages as one unit and show fewer
lines. It's made in the desktop app by selecting only external packages and choosing Group
Packages (or with `package-group add` in the command-line app), with an ID, a name and an optional
description. Packages are dragged into it or out of it, and Ungroup removes the group but keeps its
packages. It's drawn as one gray box, closed at first, on every code level where one of its
packages is shown, and lines into its packages roll up to it while it's closed. A refresh that
leaves it with no packages removes it. Though it's made by hand, it's saved with the system's code
artifacts, because the packages it groups are.

**Also known as:** "group" for short; `PackageGroup` in the code.

**Rules:**
- A package group needs an ID that follows the usual ID rules and a name; both are unique among the
  system's package groups, the name ignoring capital letters. The description is optional.
- It holds only external packages, and is made with at least one. One emptied by hand stays.
- A package is in at most one package group. Membership is by the package's name, so every version
  of a package is in the same group. Putting a package in a group takes it out of the group it was
  in.
- Making, changing or ungrouping a group never changes its packages. Ungroup doesn't ask first.
- Only the app holding the [Edit Lock](../storage/edit-lock.md) can change groups. Outside a plan,
  groups are part of the [Actual State](actual-state.md) and, in the desktop app, unsaved work
  until File → Save; the command-line app saves straight away.
- It's shown on a code level only if one of its packages is shown there, and then holds only those.
  An empty group is shown only on its home level: the map level it was last changed on. A
  component or build unit that gets a new ID takes its groups' home levels with it.
- While it's closed, lines into its packages and their types and members end at the group,
  following the normal roll-up rules: "package reference" from build units, "references" from code
  items. A rolled-up "package reference" into a group never warns. No saved link ends at a group.
  Opening it sends the lines back to the packages inside.
- It's drawn gray, because the system doesn't own it. While a plan is open, a group the plan adds,
  changes or removes keeps its gray fill and takes a green, yellow or red border; a group the plan
  puts a package into is modified. A package the plan takes out of a group no longer belongs to it:
  the group isn't changed by that, and reverting the group leaves the package alone.
- When a refresh finds the code no longer uses a grouped package, the package leaves its group; a
  group that this empties is removed.
- Box positions are never saved; membership is.
- It's saved with the system's code artifacts: in the system folder, or in this machine's code
  artifacts folder. When the system is set to This machine only, other machines don't get it.
- It can be placed in a region, outside or in a plan. It stays gray, and everything inside it is
  implicitly in the region too and can't be placed in another. The placement is saved with the system,
  even when code artifacts are kept on each machine only.

**Watch out:** a package group isn't a package. It has no code of its own, and dragging a package
out of its group's box takes the package out of the group, rather than only moving it on the map.

**In code:**

- **Domain** — `PackageGroup` (`src/Core/VizArchitect.Core/Systems/PackageGroup.cs`) with its home
  level `MapLevelKey` (`src/Core/VizArchitect.Core/Systems/MapLevelKey.cs`); its rules are in
  `SoftwareSystem.PackageGroups.cs` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.PackageGroups.cs`).
  Plans record it with `PackageGroupEntry` and `PackageMembershipEntry`
  (`src/Core/VizArchitect.Core/Planning/Entries/`). Its box and roll-ups are built by
  `CodeMapBuilder` (`src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs`).
- **Data** — one `package-groups/<id>.json` file per group in the system folder, or in this
  machine's code artifacts folder
  (`PackageGroupFileDocument`, `src/Core/VizArchitect.Core/Storage/PackageGroupFileDocument.cs`),
  written by `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — a gray "«package group»" box on a code level of the map, with Group Packages, Edit,
  Rename and Ungroup in its menus (`PackageGroupMenu`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/PackageGroupMenu.cs`; `MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`) and drag in and out on the map
  (`PackageDrop`, `src/Apps/VizArchitect.App.Desktop/Map/PackageDrop.cs`).
- **API** — `PackageGroupDto` (`src/Core/VizArchitect.Core.Api/PackageGroupDto.cs`); the
  command-line app's `package-group` commands (`PackageGroupCommands`,
  `src/Apps/VizArchitect.App.Cli/Commands/PackageGroupCommands.cs`).

**Related:**

- **is part of** [Actual State](actual-state.md) — when made outside a plan
- **is saved by** [Code Artifacts Storage](../storage/code-artifacts-storage.md)
- **has many** [External Package](external-package.md) — by name, each in at most one group
- **has many** [Source Integration Point](../integration/source-integration-point.md) — referrer,
  automatically
- **has many** [Target Integration Point](../integration/target-integration-point.md) — referenced
  and package, automatically
- **is changed by** [Plan Change](../planning/plan-change.md)
- **can be placed in** [Region](region.md) — at most one

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 014](../../../specs/014-external-package-groups/request.md),
`src/Core/VizArchitect.Core/Systems/PackageGroup.cs`,
`src/Core/VizArchitect.Core/Systems/MapLevelKey.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.PackageGroups.cs`,
`src/Core/VizArchitect.Core/Planning/Entries/`,
`src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs`,
`src/Core/VizArchitect.Core/Storage/PackageGroupFileDocument.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/PackageGroupMenu.cs`,
`src/Apps/VizArchitect.App.Desktop/Map/PackageDrop.cs`,
`src/Apps/VizArchitect.App.Cli/Commands/PackageGroupCommands.cs`
