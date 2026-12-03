# Architecture doc changes

No new service, shared module or test suite, so no init skills run. Every change below edits an
existing doc.

## `docs/architecture/services.md`

- **VizArchitect.App.Desktop** (Purpose): add "; selects several boxes and lines at once (CTRL+click,
  CTRL+drag selection box, CTRL+SHIFT+drag to add) and moves, removes, highlights or centers on
  them together; groups external packages into package groups (Group Packages, drag in and out,
  Edit, Rename, Ungroup); hides a right-click menu that would be empty; confirms every change with a toast".
- **VizArchitect.App.Cli** (Purpose): add "; makes, changes, lists and ungroups package groups and
  moves packages in and out of them with `package-group list/show/add/edit/remove/revert/join/leave`".
- **`VizArchitect.Core`** (Purpose): add "; package groups (`PackageGroup`, by package name, with
  a home level), kept as `package-groups/<id>.json`, drawn as boxes that lines into their packages
  roll up to when closed, pruned when a refresh empties them; removing several items as one change
  (`RemoveItemsChange`)".
- **`VizArchitect.Core.Api`** (Purpose): add "`PackageGroupDto`, the group writes and `RemoveItems`; `ChangeSummaryDto` on `Changed`".
- **`VizArchitect.Domain.Common`** (Purpose): add `ChangeAction` to its list of types (`ItemKind` is already listed).

## `docs/architecture/service-level-diagram.md`

- Node `SystemFolder`: label becomes
  `"System folder\n<system-id>.vas + components/ + build-units/ + code/ + external-packages/ + package-groups/ + external-systems/ + plans/ + .vizarchitect.lock"`.

## `docs/architecture/external-dependencies.md`

- System folder entry: after the `external-packages/` sentence add "one
  `package-groups/<id>.json` per package group, recording its ID, name, description, the package
  names in it and its home level;". The format note becomes "format version 7 adds
  `package-groups/`; folders without it still open."

## `docs/architecture/modules/VizArchitect.Core.md`

- **Project layout → `Systems/`**: add "`PackageGroup` (ID, name, description, package names,
  `GroupHome`), held in `SoftwareSystem.PackageGroups` with its members in the partial file
  `SoftwareSystem.PackageGroups.cs` (`AddPackageGroup`, `EditPackageGroup`, `RemovePackageGroup`,
  `MovePackagesToGroup`, `PrunePackageGroups`, `GroupOfPackage`). `CodeOwner.ForPackageGroup`
  names a group's box. The catalog allows the roll-up points ("referrer", "referenced",
  "package") on package groups."
- **`Planning/`**: add `PackageGroupEntry` and `PackageMembershipEntry` to the entry list; "a
  membership entry is one package name's group (null for none), listed under its group, and makes
  the group modified".
- **`Editing/Changes/`**: add `AddPackageGroupChange`, `EditPackageGroupChange`,
  `RemovePackageGroupChange`, `MovePackagesToGroupChange`, `RemoveItemsChange`.
- **`CodeMaps/`**: add "Packages go inside a box for their package group (`InPackageGroupBoxes`),
  closed unless the query lists it in `Expanded`; a line into a package inside a closed group ends at
  the group, under the pattern `RollUpFor` picks for `ItemKind.PackageGroup`. A group with no shown
  package isn't shown, except an empty group on its home scope."
- **`Storage/`**: add `PackageGroupFileDocument`, `ItemRef.ForPackageGroup`,
  `JsonSystemFolderStore.PackageGroupsFolderName`.
- **Every change goes through `OpenSystem.Apply`**: after "To add a new kind of edit…" add:
  "**Exception:** `RemoveItemsChange` wraps several per-kind removals in one change, so removing a
  selection raises `Changed` once
  ([decision D3](../../../specs/014-external-package-groups/architecture/decisions/multi-remove/question.md)).
  It's the only change that wraps others. `GenerateCodeChange` also prunes package groups and
  writes or deletes their files."
- **Write methods return nothing; screens reload on `Changed`**: add "Each change sets a
  `ChangeSummary` in `ApplyTo` from what it really did; `OpenSystemApi` raises `Changed` with it as
  a `ChangeSummaryDto`, adding the open plan, and `Save` raises a saved summary
  ([decision D5](../../../specs/014-external-package-groups/architecture/decisions/change-summary/question.md)).
  A new change class must set its summary."
- **Rules in the code today**: add "Package group IDs use `ItemId`'s format; IDs and names
  (ignoring capital letters) are unique among groups. A group is made with at least one package
  name; one emptied later stays, unless a refresh emptied it. A package name is in at most one
  group; adding it to a group takes it out of its old one. A component or build unit ID change
  re-points group homes."
- **The system folder**: add "one `package-groups/<id>.json` per package group"; `FormatVersion`
  becomes `7`, "which adds `package-groups/`".

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- DTO list: add `PackageGroupDto`. Note `SystemDto.PackageGroups`, `ExternalPackageDto.GroupId`,
  `CodeOwnerRef.ForPackageGroup`, `PlanItemRef.ForPackageGroup` / `ForPackageMembership`.
- Add `ChangeSummaryDto` and `OpenSystemChangedEventArgs.Summary`: "what the change just did
  (action, item kind, names, count, target, the open plan's ID and title, refused count), for
  screens to confirm it; null for events no user action caused".
- `IOpenSystem` members: add `AddPackageGroup`, `EditPackageGroup`, `RemovePackageGroup`,
  `MovePackagesToGroup`, `RemoveItems` ("removes several items as one change; throws naming the
  ones a rule refused, after removing the rest").

## `docs/architecture/modules/VizArchitect.Domain.Common.md`

- `ItemKind` description adds "package group, and a package's membership in one".
- Add `ChangeAction`: "what a change did, for confirmations".

## `docs/architecture/components/vizarchitect-app-desktop/conventions.md`

- Replace "The selected item is removed with Delete or Backspace … One thing (a box or a line) is
  selected at a time." with: "**A level holds one `MapSelection`** of boxes and lines; nothing else
  stores what's selected. Click replaces it, CTRL+click toggles an item, CTRL+drag from empty space
  replaces it with every shown box fully inside the rectangle (never lines), and CTRL+SHIFT+drag adds
  them. Items stay selected while hidden; actions use only the shown ones. **Delete, Backspace and
  Remove remove the selection**, as the menu's Remove does: one item asks first as before (links
  never ask); several go without asking, through `IOpenSystem.RemoveItems`. Remove is offered only
  when every selected item can be removed."
- Menus: add "**A menu with no items isn't opened** (`HasMenuItems`); one whose items are all
  disabled still is. With several items selected, the box menu lists only actions that apply to all
  of them (`SelectionMenuItems`)."
- Add "**Every change is confirmed with a toast.** `MainWindowViewModel` words each `Changed`
  summary with `ToastWording` (texts in `ToastText`) and shows it through `IToastService`, the
  toast port beside `IDialogService`; `AvaloniaToastService` stacks them and lets them fade.
  `FolderChanged` shows one reload toast. View models never word or show toasts themselves.
  Errors still go to the error box."
- Text classes: add `ToastText` to the list (`WindowText`, `MapText`, `DialogText`, `ToastText`).
- Map: add "**Dragging moves every shown selected box.** Dropping only external packages onto a
  package group's box moves them into it (and opens it); dropping them outside their group takes
  them out. The drop target is worked out in `Map/PackageDrop`, unit tested."

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

- Add rows: `IToastService` / `AvaloniaToastService`, `ToastWording`, `ToastText`, `MapSelection`, `PackageGroupMenu`, `PackageGroupDialogViewModel`,
  `RenamePackageGroupDialogViewModel`, `Map/PackageDrop`. Update `MapLevelViewModel` (Selection,
  SelectionMenuItems, RemoveSelected), `MapCanvas` (selection rectangle, modifiers, drops) and
  `BoxPlacements` (`BoxesInside`, `MoveAll`, `DragFree`).

## `docs/architecture/components/vizarchitect-app-desktop/component-diagram.md`

- Add `MapSelection` inside the level view models' node, and an arrow from the map canvas to it.
- Add an `IToastService` node next to `IDialogService`, with an arrow from `MainWindowViewModel`.

## `docs/architecture/components/vizarchitect-app-cli/conventions.md`

- "Interface Design" group list: add `package-group`. Verb list: add `join` and `leave`, "used
  only by `package-group` for membership
  ([decision D4](../../../specs/014-external-package-groups/architecture/decisions/cli-membership/question.md))".

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- "Command groups" table: add `PackageGroupCommands` — "list, show, add, edit, remove, revert, join,
  leave package groups". Output records: add `PackageGroupOutput`, `SinglePackageGroupOutput`,
  `PackageGroupListOutput`.
- Fix the stale line: `--plan` and `--no-plan` are in `CliOptions`; `PlanOptions` holds only
  `system edit`'s plan options.

## Outside `docs/architecture/` (kept in step by the CLI conventions)

- `docs/cli/commands.md` (new "Package groups" section), `docs/cli/answers-and-failures.md`
  (`packageGroup` shapes, `{}` commands, text forms `package-group:` and `package-in-group:`),
  `docs/cli/vizarchitect.1`, `docs/cli/guides/plans.md`.
- Domain docs: run the request's domain changes (`/mich-docs-init-domain-concept "Package Group" Map` and the redefines).
