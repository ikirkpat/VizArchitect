# Plan Change

A plan change is one thing a plan does to the map: it adds, removes, modifies, renames or moves a
box (a component, build unit, external system, external package, package group, region, namespace, code folder, code
file, type or member, or the system's own details) or a line (a link). A planner makes one by
changing the map while a plan is open, and takes it back with Revert Change. Each change is marked
by its plan status, drawn in that status's color on the map, and listed in the plan's change list,
so a reviewer can tell at a glance what the plan would build. It can also change a method's
[Method Flow](../map/code/flow/method-flow.md): add or remove member uses, decisions, loops, try
blocks and exits, reorder its steps, or move steps between branches. A change is checked against the
actual state every time the plan is opened or read, and flagged when it no longer lines up.

**Also known as:** `PlanEntry` in the domain code (one record per kind of item, such as
`ComponentEntry` or `LinkEntry`), `PlanChangeNode` / `PlanChangeDto` for an entry of the change
list, "plan status" (`PlanStatus`, `planStatus` in the command-line app) for how it's marked, and
"flag" or "problem" (`PlanFlag`, `planProblem`) for a change that no longer lines up.

**Rules:**
- A plan holds at most one change per item. Editing an item again under the plan folds the edit
  into that item's change: an edit after an add stays an add, removing an added item drops it, and
  changing an item back to how it is in the actual state drops the change. An item the plan
  removes can't be edited until the removal is reverted.
- A change is stored as only what differs from the actual state, naming the item as the actual
  state names it (an added item by its new place).
- Its plan status is "new" or "removed", or any of "modified", "renamed" and "moved" together. An
  item the plan doesn't touch is "unchanged". Everything inside a new or removed box is new or
  removed with it.
- A box is "modified" whenever the plan changes anything inside it, up to the system itself. A
  member's change is never listed on its own; its type is listed as modified.
- A package group the plan puts a package into is modified. A package the plan takes out of a group
  is listed where it is now, not under the group it left, and reverting that group doesn't take it
  back.
- A region the plan places a node into, or takes one out of, is modified; the node isn't. Moving, rotating,
  resizing, reshaping or recoloring a region makes it modified. Reordering sub-regions doesn't, and isn't
  listed.
- On the map, new is green, removed red, and modified, renamed or moved yellow, darker in scope and
  lighter outside it. A box the system doesn't own (an external system, external package or package group) keeps
  its gray fill and takes the color on its border. A region does too, keeping its own background color and
  dashed border. A rolled-up line is green only if every change
  in it is new, red only if every change is removed, and yellow otherwise. Removed items stay
  drawn; moved items show in their new place. A move to another build unit or package makes both
  modified, and its entry says where it moved from.
- In Structured mode, the change list follows the map: the system, its components, build units,
  namespaces or folders, and types. Compact and Minimal modes lay the same changes out differently
  (see [Change List View Mode](../workspace/change-list-view-mode.md)). A removed box is listed without what's inside it, and a link sits under the box its
  source is drawn in.
- Every change is checked against the actual state whenever its plan is opened or read. A change
  whose item is gone, that a rule now refuses, or whose added item the code now has ("This already
  exists in the code.": the code has the same item, or one of the same kind with the same name in
  the same place) is flagged with that reason, left out of the planned view, and shown with a
  warning ("⚠ Plan" on the map, `planProblem` in the command-line app). The planner fixes it by
  editing or reverting it; nothing in a plan changes on its own.
- Reverting a change drops it and every change inside it, putting the items back to how they are
  in the actual state. The desktop asks first when that drops more than one change. Reverting
  needs the edit lock.
- Some changes can be made only in a plan: adding, changing, moving or removing code items and
  external packages, links that touch types and members, and removing links found in the code.
- A change to a method flow counts as a change to its member: the member is modified, and its type
  is listed as modified.
- In the flow, each added, moved or removed step is shown in its plan status's color.
- A planned step's place is its parent step, which branch of it, and the step it comes after.
- A removal takes with it every link into or out of the removed item or anything inside it, and
  every member use of a removed member in another method flow; they follow the removal and come
  back when it's reverted.
- A change to a member's name, kind, parameters or return type marks every link ending at it, each
  caller at the start of one, and each member use of it in a caller's method flow modified; the
  marks follow the member's change, aren't listed or reverted on their own, and go when it's
  reverted or changed back.
- A member a plan adds gets an empty method flow while that plan is open.
- Adding or removing a member use that changes whether a method uses a member adds or removes the
  matching planned "calls" link: adding a method's first use of a member adds it; removing its last
  use removes it.
- A flow change that no longer lines up with the code is flagged, like any other plan change.
- A plan can move a code item to another parent in its own build unit, in another build unit of
  the system, or in an external package, and out of an external package. Everything inside it goes
  with it, and every connection follows it: each "calls", "inherits" and "implements" link into
  or out of it or anything inside it, each member use of a moved member in another method flow,
  and a moved member's own method flow. A followed link is "moved".
- A move adds a "package reference" link between build units that now need one, and, if the
  planner agrees, removes one no code uses any more. Reverting the move undoes both.
- A move is refused, and nothing changes, if the build-unit dependencies after it (saved links
  and those implied by code links) would make a loop; the reason names the build units in it. A
  saved move that would now make a loop is flagged.
- In the desktop, Cut (Ctrl+X) marks a code item to move, drawn faded with a dashed outline, and
  Paste (Ctrl+V) moves it into the selected box, or the scoped item when nothing is selected.
  Paste is grayed out where it isn't allowed, and Ctrl+V there shows why.

**Watch out:** a plan change isn't a "change" in the sense of unsaved work (`ISystemChange`,
`PendingChanges`): those are edits waiting for File → Save, and saving a plan change is one of
them. "Modified" can also mean only that something inside the box changed, not the box itself.
The request planned a "built" mark for changes the code now matches; what was built flags them
with "This already exists in the code." instead.

**In code:**

- **Domain** — `PlanEntry` and its records (`src/Core/VizArchitect.Core/Planning/Entries/`), with
  `PlanEntryChange` (added, removed or changed), `PlanEditor` (folds an edit into an entry),
  `OverlayMerge` (applies the entries and flags the ones that no longer line up, as `PlanFlag`),
  `PlannedSystem.StatusOf` (a `PlanStatusSet`) and `PlanChangeTree` (the change list), all in
  `src/Core/VizArchitect.Core/Planning/`; `SetPlanEntryChange` and `RevertPlanItemChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/`); `PlanStatus`
  (`src/Core/VizArchitect.Domain.Common/PlanStatus.cs`).
- **Data** — the `entries` of `plans/<plan-id>.vap` (`PlanEntryFileDocument`,
  `src/Core/VizArchitect.Core/Storage/PlanEntryFileDocument.cs`).
- **UI** — the colors (`PlanLook`, `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanLook.cs`,
  drawn by `MapCanvas`, `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`), the change list
  (`PlanChangesViewModel`, `PlanChangeItemViewModel`), Revert Change (`PlanReverter`), all in
  `src/Apps/VizArchitect.App.Desktop/ViewModels/`, with wording ("New", "Removed", "Modified",
  "Renamed", "Moved", "Revert Change", "⚠ Plan") in `MapText`
  (`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).
- **API** — `PlanStatusDto`, `PlanChangeDto`, `PlanItemRef`, `IOpenSystem.PlanChanges` and
  `RevertPlanItem` (`src/Core/VizArchitect.Core.Api/`); in the command-line app, `planStatus` and
  `planProblem` on every item, `changes` on `system show`, and each group's `revert`
  (`src/Apps/VizArchitect.App.Cli/Output/PlanChangeOutput.cs`,
  `src/Apps/VizArchitect.App.Cli/Output/PlanStatusText.cs`,
  `src/Apps/VizArchitect.App.Cli/Commands/RevertVerb.cs`).

**Related:**

- **belongs to** [Plan](plan.md) — a plan has one change per item it touches
- **changes** [System](../map/system.md) — its details
- **changes** [Component](../map/component.md)
- **changes** [Build Unit](../map/build-unit.md)
- **changes** [External System](../map/external-system.md)
- **changes** [External Package](../map/external-package.md)
- **changes** [Package Group](../map/package-group.md)
- **changes** [Region](../map/region.md)
- **changes** [Integration](../integration/integration.md) — including "calls", "inherits" and
  "implements" links
- **changes** [Namespace](../map/code/namespace.md), [Code Folder](../map/code/code-folder.md),
  [Code File](../map/code/code-file.md), [Type](../map/code/type.md) and
  [Member](../map/code/member.md)
- **is checked against** [Actual State](../map/actual-state.md) — and flagged when it no longer
  lines up
- **changes** [Method Flow](../map/code/flow/method-flow.md)
- **is laid out by** [Change List View Mode](../workspace/change-list-view-mode.md) — in the change
  list

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 030](../../../specs/030-move-build-units-anywhere/request.md), [Request 015](../../../specs/015-method-flow-diagram/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md),
[Request 012 architecture](../../../specs/012-plans-on-the-map/architecture/),
[Plan](plan.md), `src/Core/VizArchitect.Core/Planning/`,
`src/Core/VizArchitect.Core/Editing/Changes/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`,
`src/Apps/VizArchitect.App.Cli/`
