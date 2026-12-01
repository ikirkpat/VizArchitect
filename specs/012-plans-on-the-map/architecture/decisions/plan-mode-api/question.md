# D2: How do front ends work under a plan through Core.Api?

## Decision (2026-12-01)

**A. Plan mode on `IOpenSystem`.**

## What this decision is solving

While a plan is open, today's gestures and commands (add, edit, remove, link) must change the plan
instead of the actual state, and every read (`Current`, `CodeMapFor`, `Find`) must show the system
as planned (request 2.5, 3.2.3, 6.1). The desktop opens one plan at a time; the command-line app
runs each command under the plan its `--plan` option or environment variable names.

| Today | Where |
|---|---|
| `IOpenSystem` has one method per user action, all acting on the actual state | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` |
| `OpenSystemApi` turns each into an `ISystemChange` and calls `OpenSystem.Apply` | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:172` |
| Reads map `openSystem.System` to DTOs | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:53`, `:70`, `:82` |
| Every desktop view model holds an `IOpenSystem` and calls it | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs` |
| Every CLI command gets its `IOpenSystem` from `SystemFolderRunner.Open` | `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs` |

## What's fixed no matter which option

- `IOpenSystem` gains plan-level reads and writes: `Plans` (the folder's plans), `StartPlan`,
  `EditPlan`, `DeletePlan`, `PlanChanges` (the change tree), `RevertPlanItem`.
- New writes that only make sense under a plan (code nodes, packages, code links, moving a build
  unit) exist either way, and refuse with a `DomainRuleException` when no plan is open.
- Generating code, Refresh All, the grouping and the code location keep acting on the actual state
  and the system's settings even while a plan is open: they read the real code, which a plan can't
  change.

## The question

> "Should a plan be a mode the open system switches into (same methods, now going into the plan),
> or a separate object with its own copy of every method?"

## Why it matters

The [Core.Api doc](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) says
"`IOpenSystem` has one method per thing a user can do", and the desktop conventions say "View
models change the open system only through `IOpenSystem`'s methods". A mode keeps one method per
action; a separate object doubles them but makes it impossible to change the wrong thing by
accident.

## Options

| Option | File | Summary |
|---|---|---|
| A. Plan mode on `IOpenSystem` | [open-plan-mode.md](open-plan-mode.md) | `IOpenSystem.OpenPlan(id)` / `ClosePlan()` and `OpenPlanId`. While a plan is open, every write becomes a plan step and every read shows the plan. |
| B. Separate `IOpenPlan` | [separate-plan-object.md](separate-plan-object.md) | `IOpenSystem.OpenPlan(id)` returns an `IOpenPlan` with its own copy of every read and write. Front ends switch which object they call. |

## Recommendation

**A. Plan mode.** Every desktop view model and every CLI command already calls `IOpenSystem`, so
they work under a plan without change, and "one method per user action" still holds. The desktop's
"one plan open at a time" maps straight onto it. B would be better if front ends often needed the
actual state and a plan side by side in one screen, which nothing in this request asks for.
