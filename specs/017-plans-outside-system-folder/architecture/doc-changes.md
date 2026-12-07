# Architecture doc changes

No new service or shared module. No change to `service-level-diagram.md`.

## New test project, in the existing integration test suite

No new suite; the integration tests suite gains a project. No invocation is needed. Update
`test-suites/integration-tests/`:

- `README.md` intro: add "the desktop app's named pipe for handing a plan file to a running app
  (`tests/Apps/VizArchitect.App.Desktop.IntegrationTests`)", and its `dotnet test` line.
- `architecture.md`, **Naming and organization**: add the project, with `Launching/` tests named
  after `PipeRunningApp`.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: change "starts, opens, edits and deletes plans (Plan
  menu)" to "starts (in the plans folder or a picked file), opens (from the folder's plans,
  this machine's recent plans, or Browse…), saves as (File → Save As…, Cmd+Alt+S), edits and
  deletes plans (Plan menu)". Change "given a `.vap` plan file, opens that plan's system with the
  plan open" to "given a `.vap` plan file, asks which system to open it with (its own, or one
  picked); a `.vap` opened while it runs goes to the running app".
- **VizArchitect.App.Cli**, Purpose: replace the plan parts ("starts, edits and deletes plans
  through `system edit`", the plan list on `system show`, `system revert`) with "manages plans in
  the `plan` group (`plan list`, `show`, `start` in a chosen place, `edit`, `remove`, `copy`,
  `revert`); runs under a plan named by ID or by its `.vap` file (`--plan`)".
- **VizArchitect.Core**, Purpose: add "plan files anywhere, keyed by their place
  (`Planning/PlanPlace`), and each machine's recent plans (`recent-plans.json`)".
- **VizArchitect.Core.Api**, Purpose: add "`PlanRef`, `OpenPlanFile`, `SavePlanAs` and `CopyPlan`".

## `external-dependencies.md`

- Add a section after "Machine code editor settings (`code-editor.json`)": "### Machine recent
  plans (`recent-plans.json`)": one JSON file per user at
  `<app-data>/VizArchitect/recent-plans.json`, keyed by system file path, holding the 10 plan
  files outside a plans folder that each system used most recently on this machine. Written by
  Core through `SafeFileWriter`; read by both apps through `IOpenSystem.Plans`; never in a system
  folder.

## `modules/VizArchitect.Core.md`

- **Project layout**, `Planning/`: add "`PlanPlace`: where a plan's file is, either the plans
  folder plus a file name or a full path. It's the plan's key."
- **Project layout**, `Settings/`: add "`IRecentPlans` / `JsonRecentPlans`, the recent plans list,
  noted by `OpenSystem` and `SystemSessions`".
- **The system folder: one JSON file per item**: change "`plans/<id>.vap`" to "a plan's file is at
  its place: `plans/<name>.vap` (any name; `<id>.vap` by default) or anywhere outside. Its
  `systemFile` pointer is relative to the plan file and is written from the saving system."
- **Domain rules live in `Systems/`**: add "plan IDs are unique only among plans in the plans
  folder".
- **Ports with one JSON implementation each**: add `IRecentPlans`. Add `IFolderWatcher.WatchFile`
  under the folder watcher.
- **Testing**: add `JsonRecentPlansTests` and the outside-plan cases of
  `JsonSystemFolderStorePlanTests` (integration); `SoftwareSystemPlanTests`,
  `OpenSystemPlanTests` and `SystemSessionsTests` cover places, attach, Save As, copy and recent.

## `modules/VizArchitect.Core.Api.md`

- **One method per user action**: add "Plans are named by `PlanRef` (their file place), not
  their ID; `OpenPlanId` remains for display. `OpenPlanFile`, `SavePlanAs` and `CopyPlan` take
  file paths. `PlanFileFormat.FileFor` is the shared rule for a place given as a folder or a
  `.vap` path."
- **Failures**: add the `DomainRuleException`s for a same-ID plan in the plans folder and a file
  already at a copy's target.

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen**, File menu: add "Save As… (Cmd+Alt+S, only while a plan is open: writes all
  unsaved work, with the open plan to a picked `.vap`; the old file stays)".
- **Plans have their own submenu**: add "New Plan… can save the plan to a picked file (Save to…).
  Open Plan… lists the folder's plans, then this machine's recent plans with their paths, and
  Browse… opens any `.vap` against the open system. Opening a `.vap` with no system open asks which
  system to use: its own (with the path shown) or one picked."
- **Launching**: add "`IRunningApp` / `PipeRunningApp`: a `.vap` launch hands its file to a running
  app over a per-user named pipe; the running app guards unsaved work and opens it."

## `components/vizarchitect-app-desktop/components.md`

- **Startup**: `Program.cs` hands a `.vap` argument over before starting Avalonia. `App.axaml.cs`
  starts the listener.
- **Windows and dialogs**: add `PlanSystemDialog`. `PlanDialog` gains Save to…, and
  `OpenPlanDialog` gains recent plans and Browse….
- **Dialog view models**: add `PlanSystemDialogViewModel`. Change `PlanDialogViewModel` and
  `OpenPlanDialogViewModel` as above.
- **Dialog service**: add `PickPlanFileToOpen` and `PickPlanFileToSave`.
- **Launching**: add `IRunningApp` and `PipeRunningApp`.

## `components/vizarchitect-app-cli/components.md` and `conventions.md`

- **Shared options** (components): `--plan` takes an ID or a `.vap` path; `PlanArgument`;
  `CommandCall.Plan`.
- **Command groups** (components): add `PlanCommands` (`plan list`, `show`, `start`, `edit`,
  `remove`, `copy`, `revert`). `SystemCommands` loses the plan options on `system edit`, the plan
  parts of `system show`, and `system revert`.
- **`SystemFolderRunner`** (components): with a `.vap` plan and no `--system`, the system comes
  from the plan file's pointer. A path plan opens through `OpenPlanFile`. The `plan` group's first
  argument goes through the same path as `--plan`.
- **Plan-level actions are options and verbs on what's there** (conventions): replace with
  "**Plans are managed in the `plan` group.** `plan list`, `plan show <plan>`, `plan start <id>`
  (`--title`, `--description`, `--link`, `--path`), `plan edit <plan>` (`--new-id`, …),
  `plan remove`, `plan copy <plan> <target>` (no edit lock) and `plan revert` (every change). The
  plan is the first argument, an ID or a `.vap` path, read the way `--plan` is; these commands
  ignore `VIZARCHITECT_PLAN`. Each group with changeable items keeps its own `revert` verb for one
  item's change (decision D4 of
  [request 017](../../../../specs/017-plans-outside-system-folder/architecture/decisions/cli-plan-group/question.md),
  replacing D5 of request 012)."

## CLI reference docs (shipped with the app)

`docs/cli/commands.md` gets a `plan` section (list, show, start, edit, remove, copy, revert)
and `--plan <id|path>`. It loses the plan options of `system edit`, the plan parts of
`system show`, and `system revert`. `docs/cli/guides/plans.md` is rewritten around the `plan`
commands, with a section on keeping plans elsewhere (`--path`, `plan copy`, `--plan <file>`).
`docs/cli/vizarchitect.1` (`.SS Plans`, `.SH PLANS`, OPTIONS) and
`docs/cli/answers-and-failures.md` (per-command failures, system details result, the `## Plans`
section, `planFile`) follow. `ShippedDocsTests` checks they stay in step.
