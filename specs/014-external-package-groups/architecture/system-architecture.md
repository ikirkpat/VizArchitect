# System architecture: package groups and multi-selection

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DSel[MapSelection: multi-select, selection box NEW]
    DMenu[Menus per selection, hidden when empty CHANGED]
    DGroup[Group Packages, Ungroup, Edit, Rename, drag in/out NEW]
    DRemove[Delete several at once CHANGED]
    DToast[Toasts: IToastService, ToastWording NEW]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CGroup[package-group list/show/add/edit/remove/revert/join/leave NEW]
  end
  subgraph Common[VizArchitect.Domain.Common CHANGED]
    Kind[ItemKind.PackageGroup, PackageGroupMember NEW]
    Act[ChangeAction NEW]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    IOpen[IOpenSystem: group writes, RemoveItems; PackageGroupDto NEW]
    Sum[Changed carries ChangeSummaryDto NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Sys[Systems/: PackageGroup, SoftwareSystem.PackageGroups NEW]
    Chg[Editing/Changes/: group changes, RemoveItemsChange NEW; GenerateCodeChange prunes CHANGED; every change sets a Summary CHANGED]
    Plan[Planning/: PackageGroupEntry, PackageMembershipEntry NEW]
    Maps[CodeMaps/: group boxes, roll-up to closed groups CHANGED]
    Cat[Integrations/: roll-up points on groups CHANGED]
    Store[Storage/: package-groups/&lt;id&gt;.json NEW]
  end
  Desktop --> Api
  Cli --> Api
  Api --> Common
  Api -. implemented by .-> Core
  Store --> Folder[(System folder: package-groups/ NEW, format 7)]
```

No new services, projects or test projects. Every part goes into a project that already exists.

**Nuances**

- **A group is a box that wraps packages, like a component's context box.** On a code or component
  level, Core already wraps outside build units in a box for their component, and lines into a
  collapsed one end at it. A package group works the same way, except it starts closed and opens
  only when the app lists it in `Expanded`. Lines into a package inside a closed group end at the
  group, and the roll-up chain picks "package reference" (from a build unit) or "references" (from
  a code item), because the catalog allows the roll-up points on groups.
- **Membership is by package name.** A group stores names, not `name@version` keys, so every version
  of a package is in its group. Adding a name to a group takes it out of any other group.
- **Empty groups have a home level.** Each group remembers the level (scope) it was last changed on
  from the map. An empty group is drawn only there. A refresh that empties a group removes it; a
  group emptied by hand stays.
- **Plans (D2).** A group is one plan entry (ID, name, description), and each package's membership
  is its own entry, listed under its group and revertable alone. Ungroup under a plan marks the
  group removed; it stays drawn red with its packages until the plan is closed.
- **Selection (D1).** Each level owns one `MapSelection` that replaces `SelectedBox` and
  `SelectedLine`. It's screen state and never reaches Core.
- **Removing several items (D3).** `IOpenSystem.RemoveItems` applies one `RemoveItemsChange` that
  wraps the per-kind removals, so the map re-reads once. This is a recorded exception to "one
  change class, one `SoftwareSystem` method".
- **CLI (D4).** Membership uses two new verbs, `join` and `leave`.
- **Toasts (D5).** Each change sets a `ChangeSummary` in `ApplyTo` from what it really did (action,
  item kind, names, count, target such as the group, refused count). `OpenSystemApi` raises
  `Changed` with it as a `ChangeSummaryDto`, adding the open plan's ID and title; `Save` raises a
  "saved" summary. In the desktop, `ToastWording` turns each summary into one sentence from
  `ToastText` and shows it through `IToastService`, over Avalonia's window notifications (stacking,
  fading, closable). `FolderChanged` shows one "changed by another app" toast. A partly refused
  batch shows a toast for what went and the error box for the rest. The CLI ignores summaries.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a map level hold a selection of many boxes and lines? | [selection-model](decisions/selection-model/question.md) | Decided: A. One selection object, amended (`SelectedBox`/`SelectedLine` removed; single-item code reads `Selection.SingleBox`/`SingleLine`) |
| D2 | How does a plan record which packages are in a package group? | [group-plan-entries](decisions/group-plan-entries/question.md) | Decided: B. One entry per membership |
| D3 | How does removing several selected items reach Core? | [multi-remove](decisions/multi-remove/question.md) | Decided: B. One batch change |
| D4 | How does an agent put packages into and out of a group in the CLI? | [cli-membership](decisions/cli-membership/question.md) | Decided: B. New verbs |
| D5 | Where does a toast learn what a change just did? | [change-summary](decisions/change-summary/question.md) | Decided: B. Core describes, the desktop words it |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** C2: added `OpenSystem` (with the edit lock it takes) to the Core class
diagram, since every write flow goes through it. C3: added `RevertPlanItem` to the Core.Api contract
(the ungroup and desktop flows revert group and membership refs), and added `package add/edit`
(the new `group` field) and `system show` (the changes tree) to the CLI reads flow, since the CLI
contract lists them as changed shapes. Second run (toasts): C3: added `FolderChanged` to the Core.Api
contract, since the reload-toast flow uses it; C4: added the toast port and wording to the desktop
conventions and components changes, and `ChangeSummaryDto` to the Core.Api module changes.
