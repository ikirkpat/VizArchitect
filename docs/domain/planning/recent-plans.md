# Recent Plans

Recent plans are the [Plan File](../storage/plan-file.md)s kept outside a system's plans folder that
this machine has opened, started, saved or copied most recently for that [System](../map/system.md).
They let a planner find a plan they keep somewhere else, such as next to a ticket's files, without
browsing for it again. Both apps list them after the plans in the system's plans folder: in the
desktop app's Plan → Open Plan…, each with its path, and in the command-line app's `plan list`.
The list belongs to one machine and is never saved in the [System Folder](../storage/system-folder.md),
so it isn't shared with the team.

**Also known as:** `IRecentPlans` / `JsonRecentPlans` in the code; `recent` (`IsRecent` in
`PlanDto`) for a plan listed from it.

**Rules:**
- Each system has its own recent plans on each machine, kept by its system file's full path and
  shared by the desktop and command-line apps.
- A plan file joins a system's recent plans when either app opens, starts, saves or copies it
  outside the plans folder for that system. It goes to the front of the list, newest first.
- Only the 10 most recent are kept for each system.
- A plan file that's gone, or can't be read, is dropped when the list is read.
- Deleting a plan kept outside the plans folder deletes its file and drops it from recent plans.
- Plans in the plans folder are never on the list; they're always listed anyway.

**Watch out:** recent plans aren't a system's plans in the shared sense: they're only the plan
files this machine has used. Another team member opening the same system folder sees the plans
in its plans folder, and their own recent plans, not these.

**In code:**

- **Domain** — `IRecentPlans` (`src/Core/VizArchitect.Core/Settings/IRecentPlans.cs`); added to
  the open system's plans when it's read by `SystemSessions`
  (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`) and kept up to date after a save by
  `OpenSystem` (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`).
- **Data** — `JsonRecentPlans` (`src/Core/VizArchitect.Core/Settings/JsonRecentPlans.cs`), one
  `recent-plans.json` file on the machine, next to the code location settings file
  (`VizArchitectCoreOptions.RecentPlansFilePath`,
  `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs`).
- **UI** — listed after the plans folder's plans, with their path, in Open Plan…
  (`OpenPlanDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/OpenPlanDialogViewModel.cs`).
- **API** — `PlanDto.IsRecent` and `PlanDto.FilePath` (`src/Core/VizArchitect.Core.Api/PlanDto.cs`);
  the `recent` field of `plan list` and `plan show` in the command-line app
  (`src/Apps/VizArchitect.App.Cli/Commands/PlanCommands.cs`,
  `src/Apps/VizArchitect.App.Cli/Commands/ResultFields.cs`).

**Related:**

- **belongs to** [System](../map/system.md) — per machine
- **lists many** [Plan](plan.md) — those whose plan files are kept outside the plans folder, up
  to 10, newest first

**Sources:** [Request 017](../../../specs/017-plans-outside-system-folder/request.md),
[Request 017 architecture](../../../specs/017-plans-outside-system-folder/architecture/system-architecture.md),
[Plan](plan.md), `src/Core/VizArchitect.Core/Settings/`,
`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`,
`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`,
`src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs`,
`src/Core/VizArchitect.Core.Api/PlanDto.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/OpenPlanDialogViewModel.cs`,
`src/Apps/VizArchitect.App.Cli/`
