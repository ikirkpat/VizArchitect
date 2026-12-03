# Plan

A plan is a named set of proposed changes to one system, such as the work for one ticket, kept
apart from what the system looks like now. A planner starts one, gives it a title, and sketches the
changes on the map: new or removed components, build units, external systems, external packages,
package groups, code items and links. It's kept in the system folder as a difference from the actual state (only
what it adds, changes or removes), so it travels with the folder when the team shares it. A
reviewer opens it to see the system as if the changes were built, with each change colored by its
status. A plan lasts until a planner deletes it.

**Also known as:** `Plan` in the domain code, `PlanDto` in the API, "planned view" for the system
as a plan would leave it (`PlannedSystem`).

**Rules:**
- A plan has an ID, a title, an optional description, any number of links to related work (such
  as tickets or documents), and the dates it was started and last changed.
- A plan's ID follows the same rules as other IDs and is unique among the system's plans; its file
  is named after it. Its title can't be blank.
- A system can have any number of plans. Plans are independent differences from the actual state;
  one plan can't build on another.
- A plan holds one change per item it touches. Every change is checked against the actual state
  each time the plan is opened or read, and a change that no longer lines up is flagged with a
  reason; nothing in a plan changes on its own.
- While a plan is open, changes go into the plan, not the actual state; with no plan open, they go
  into the actual state. Generating code, Refresh All, the code grouping and the code location
  always change the actual state.
- Opening a plan changes nothing on disk. Starting, editing, reverting changes in and deleting a
  plan need the system's [Edit Lock](../storage/edit-lock.md), like any change; reading one never
  does.
- In the desktop app, leaving the plan on screen (opening, starting or closing one) asks to save
  unsaved work first. Deleting a plan deletes only the open one, after asking, straight away, with
  its unsaved changes; it never touches the actual state or other plans.
- In the command-line app, a command runs under a plan only when it's named (`--plan` or
  `VIZARCHITECT_PLAN`), and every answer given under a plan names it as `planId`.

**Watch out:** "open plan" means the plan the app is showing right now, which is kept only for
the session and never saved; it isn't a state of the plan itself. A "planned" build unit in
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
  `StartPlan`, `EditPlan`, `DeletePlan` (`src/Core/VizArchitect.Core.Api/`); in the command-line
  app, `--plan` / `--no-plan` (`src/Apps/VizArchitect.App.Cli/Commands/PlanOptions.cs`), the plan
  options on `system edit` and `plans` / `plan` on `system show`
  (`src/Apps/VizArchitect.App.Cli/Commands/SystemCommands.cs`), printed as `PlanOutput`
  (`src/Apps/VizArchitect.App.Cli/Output/PlanOutput.cs`).

**Related:**

- **belongs to** [System](../map/system.md) — a system has any number of plans
- **is kept in** [System Folder](../storage/system-folder.md) — one `plans/<plan-id>.vap` file each
- **is a difference from** [Actual State](../map/actual-state.md) — it holds only what it adds,
  changes or removes
- **has many** [Plan Change](plan-change.md) — one per item it adds, removes, modifies, renames or
  moves
- **holds** the [Component](../map/component.md)s, [Build Unit](../map/build-unit.md)s,
  [External System](../map/external-system.md)s, [External Package](../map/external-package.md)s and
  [Integration](../integration/integration.md)s it adds
- **is changed under** [Edit Lock](../storage/edit-lock.md) — like any change

**Sources:** [Request 012](../../../specs/012-plans-on-the-map/request.md),
[Request 012 architecture](../../../specs/012-plans-on-the-map/architecture/),
[Actual State](../map/actual-state.md), [Plan Change](plan-change.md), `src/Core/VizArchitect.Core/Planning/`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs`,
`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`, `src/Core/VizArchitect.Core/Storage/`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`,
`src/Apps/VizArchitect.App.Cli/Commands/`
