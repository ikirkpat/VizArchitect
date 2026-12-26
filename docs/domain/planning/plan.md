# Plan

A plan is a named set of proposed changes to one system, such as the work for one ticket, kept
apart from what the system looks like now. A planner starts one, gives it a title, and sketches the
changes on the map: new or removed components, build units, external systems, external packages,
package groups, regions, code items and links. It's kept in a [Plan File](../storage/plan-file.md), in its
system folder's plans folder by default or anywhere a planner saves it, as a difference from the
actual state (only what it adds, changes or removes). Only plans in the plans folder travel with the
folder when the team shares it. A
reviewer opens it to see the system as if the changes were built, with each change colored by its
status. Reviewers and agents leave comments on its nodes and connections, which stay with the plan
as threads. A plan lasts until a planner deletes it.

**Also known as:** `Plan` in the domain code, `PlanDto` in the API, "planned view" for the system
as a plan would leave it (`PlannedSystem`).

**Rules:**
- A plan has an ID, a title, an optional description, any number of links to related work (such
  as tickets or documents), and the dates it was started and last changed.
- A plan's ID follows the same rules as other IDs and is unique among the plans in its system
  folder's plans folder; plans kept elsewhere are told apart by their file. A new plan's file is
  named after its ID unless the planner names it; when the ID changes, a file named after the old
  ID is renamed to match. Its title can't be blank.
- A plan has any number of [Thread](feedback/thread.md)s. They aren't plan changes: they never
  change a plan status, aren't listed with the changes, aren't checked or flagged, and reverting or
  emptying the plan leaves them alone.
- A system can have any number of plans. Plans are independent differences from the actual state;
  one plan can't build on another.
- A plan holds one change per item it touches. Every change is checked against the actual state
  each time the plan is opened or read, and a change that no longer lines up is flagged with a
  reason; nothing in a plan changes on its own.
- A plan can be opened against a system other than the one its plan file points to; its changes
  are checked against that system's actual state, and the next save points it to that system.
- While a plan is open, changes go into the plan, not the actual state; with no plan open, they go
  into the actual state. Generating code, Refresh All and the code location always change the
  actual state.
- Opening a plan changes nothing on disk. Starting, editing, reverting changes in and deleting a
  plan need the system's [Edit Lock](../storage/edit-lock.md), like any change; reading one never
  does. Adding, editing and deleting notes never need it.
- Save As (desktop, only while a plan is open) writes the plan to a new file and saves everything
  else, leaving the old file as it was. Copying (command line) writes a copy with the same ID that
  points to the same system, and never needs the edit lock.
- In the desktop app, leaving the plan on screen (opening, starting or closing one) asks to save
  unsaved work first. Deleting a plan deletes only the open one, after asking, straight away, with
  its unsaved changes; it deletes the plan's file wherever it's kept, and never touches the actual
  state or other plans.
- In the desktop app, one plan at a time is open for the whole system: every map window shows it,
  and opening or closing a plan switches every window.
- In the command-line app, a command runs under a plan only when it's named, by ID or by its
  file's path (`--plan` or `VIZARCHITECT_PLAN`), and every answer given under a plan names it as
  `planId`. Plans are listed, shown, started, edited, removed, copied and emptied with the `plan`
  commands. The plan's threads are listed, shown, started, replied to, edited and deleted with
  `comment list`, `comment show`, `comment add`, `comment reply`, `comment edit` and
  `comment remove`, which need `--plan` and never take the edit lock.

**Watch out:** "open plan" means the plan the app is showing right now, which is kept only for
the session and never saved; it isn't a state of the plan itself. A plan's system is a default,
not a fixed link: the same plan file can be opened against another system. A "planned" build unit in
`GenerateCodeChange` (`PlannedBuildUnit`) is a build unit about to be read, not one in a plan.

**In code:**

- **Domain** — `Plan` (`src/Core/VizArchitect.Core/Planning/Plan.cs`), held in
  `SoftwareSystem.Plans` with its rules in `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs`;
  the open plan is `OpenSystem.OpenPlanId` and `OpenSystem.PlannedView`
  (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`), built by `OverlayMerge`
  (`src/Core/VizArchitect.Core/Planning/OverlayMerge.cs`) into a `PlannedSystem`
  (`src/Core/VizArchitect.Core/Planning/PlannedSystem.cs`); started, edited and deleted by
  `StartPlanChange`, `EditPlanChange` and `DeletePlanChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — `plans/<plan-id>.vap` ("VizArchitect Plan") in the system folder, naming its system
  file (`PlanFileDocument`,
  `src/Core/VizArchitect.Core/Storage/PlanFileDocument.cs`), written by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — the Plan menu (New Plan…, Open Plan…, Edit Plan…, Close Plan, Delete Plan…) in
  `MainWindowViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`),
  the plan dialogs (`PlanDialogViewModel`, `OpenPlanDialogViewModel`), and the plan's title over
  the change list (`PlanChangesViewModel`), all in `src/Apps/VizArchitect.App.Desktop/ViewModels/`.
- **API** — `PlanDto` and `IOpenSystem.Plans`, `OpenPlanId`, `OpenPlan`, `ClosePlan`,
  `StartPlan`, `EditPlan`, `DeletePlan`, `OpenPlanFile`, `SavePlanAs` and
  `ISystemSessions.CopyPlan` (`src/Core/VizArchitect.Core.Api/`); in the command-line app,
  `--plan <id|path>` / `--no-plan` (`src/Apps/VizArchitect.App.Cli/Commands/CliOptions.cs`) and the
  `plan` commands (`src/Apps/VizArchitect.App.Cli/Commands/PlanCommands.cs`), printed as
  `PlanListOutput` and `PlanShowOutput` (`src/Apps/VizArchitect.App.Cli/Output/`).

**Related:**

- **belongs to** [System](../map/system.md) — a system has any number of plans
- **is kept in** [Plan File](../storage/plan-file.md) — one each, in the system folder or anywhere
  a planner saves it
- **may be on** [Recent Plans](recent-plans.md) — when its file is kept outside the plans folder
- **is a difference from** [Actual State](../map/actual-state.md) — it holds only what it adds,
  changes or removes
- **has many** [Plan Change](plan-change.md) — one per item it adds, removes, modifies, renames or
  moves
- **holds** the [Component](../map/component.md)s, [Build Unit](../map/build-unit.md)s,
  [External System](../map/external-system.md)s, [External Package](../map/external-package.md)s,
  [Integration](../integration/integration.md)s and [Region](../map/region.md)s it adds
- **is changed under** [Edit Lock](../storage/edit-lock.md) — like any change
- **has many** [Thread](feedback/thread.md) — the feedback left on it
- **is shown in** [Map Window](../workspace/map-window.md) — every window, while it's the open plan

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md),
[Request 017](../../../specs/017-plans-outside-system-folder/request.md),
[Request 012 architecture](../../../specs/012-plans-on-the-map/architecture/),
[Actual State](../map/actual-state.md), [Plan Change](plan-change.md), `src/Core/VizArchitect.Core/Planning/`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs`,
`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Cli/Commands/`
