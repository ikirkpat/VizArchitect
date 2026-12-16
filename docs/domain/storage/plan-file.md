# Plan File

A plan file is the one `.vap` ("VizArchitect Plan") file that holds one [Plan](../planning/plan.md):
its details, its changes and its threads. By default it's kept in its
[System Folder](system-folder.md)'s plans folder, as `plans/<plan-id>.vap`, but a planner can save
it anywhere, such as next to a ticket's other files. It names the [System File](system-file.md) of the system it was made from, by a path
relative to itself, but that system is only the default to open it with: the same plan file can be
opened against another system. People open it from File → Open… (Ctrl+O), Plan → Open Plan…, by
double-clicking it, or with the command-line app's `--plan`.

**Also known as:** `PlanFileDocument` in the data layer, `PlanPlace` for where it's kept,
`PlanFileDto` / `SavedPlanFile` for what it says about its system; "plan place" for how a command
names where a plan file goes.

**Rules:**
- A plan file holds exactly one plan, with its threads. Its name ends in `.vap`; only a `.vap`
  file can be opened as a plan.
- It names its system by a path to the system file. The product always writes a path relative to
  the plan file, wherever the plan is saved; a full path is read too. When the plan is saved, it
  points to the system it was saved with.
- The system it names is only a default. In the desktop app, opening a plan file with no system
  open first asks which system to use: the one it names, or another picked with a file picker. If
  the named system isn't there, only picking a system is offered. With a system open, opening a
  plan file from File → Open… or by double-clicking it opens it against that system without
  asking only if the plan file names that system; otherwise it asks which system to use: the open
  one, the one it names, or another picked with a file picker. If the named system isn't there,
  only the open one or picking another is offered. Plan → Open Plan… always opens against the open
  system.
- A plan file with no place given goes in the plans folder, named after the plan's ID. A place
  that ends in `.vap` is the exact file; any other place is a folder (made if needed), with the
  file named after the plan's ID.
- In the plans folder, no two plan files may hold plans with the same ID; starting, saving or
  copying a plan there next to one with the same ID is refused. Plan files kept elsewhere are told
  apart by their path.
- When a plan's ID changes, a file named after the old ID is renamed to match; a file the planner
  named something else keeps its name.
- Save As (desktop, only while a plan is open) writes the plan, with every thread, to a new file
  and leaves the old file as it was; the app then works on the new file. Copying (command line)
  writes a copy, with every thread, with the same ID that points to the same system file, is
  refused if a file is already there unless told to overwrite, and never needs the
  [Edit Lock](edit-lock.md).
- A plan file kept outside the plans folder joins the system's Recent Plans on this machine when
  either app opens, starts, saves or copies it. Deleting the plan deletes its file wherever it's
  kept and drops it from Recent Plans; copies elsewhere are untouched.
- Only plan files in the plans folder travel with the system folder when the team shares it.
- When another app changes the open plan's file and there's no unsaved work, the desktop app
  reloads it. Notes are written to the file straight away, without the edit lock; the desktop
  shows notes another app wrote even while it has unsaved work, and saving never drops them. A
  plan never saved keeps its notes until its first save.

**Watch out:** a plan file is not the plan's system. It only names a system file as a default, and
the plan inside it can be opened against another system; its changes are then checked against that
system's actual state, and any that don't line up are flagged, never changed.

**In code:**

- **Domain** — `PlanPlace` (`src/Core/VizArchitect.Core/Planning/PlanPlace.cs`): in the plans
  folder by file name, or anywhere else by full path.
- **Data** — `PlanFileDocument` (`src/Core/VizArchitect.Core/Storage/PlanFileDocument.cs`), turned
  to and from a plan by `PlanFiles` (`src/Core/VizArchitect.Core/Storage/PlanFiles.cs`), read,
  written and copied by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, through `PlanFileOf`,
  `LoadPlanFile` and `CopyPlanFile` on `ISystemFolderStore`); what it says about its system is
  `SavedPlanFile` (`src/Core/VizArchitect.Core/Storage/SavedPlanFile.cs`).
- **UI** — "Open a plan file" and "Save the plan as" pickers for "VizArchitect plan" (`*.vap`)
  files and the "Open the plan with which system?" question (`AvaloniaDialogService`,
  `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`; `PlanSystemDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanSystemDialogViewModel.cs`; wording in
  `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`); File → Save As…
  (`src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`); a plan file the app is started with is
  handed to the running app (`src/Apps/VizArchitect.App.Desktop/Program.cs`).
- **API** — `PlanFileFormat` and `PlanFileDto` (`src/Core/VizArchitect.Core.Api/PlanFileFormat.cs`,
  `src/Core/VizArchitect.Core.Api/PlanFileDto.cs`); `ISystemSessions.PlanFileOf` and `CopyPlan`
  (`src/Core/VizArchitect.Core.Api/ISystemSessions.cs`); `IOpenSystem.OpenPlanFile` and
  `SavePlanAs` (`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`).
- **Other** — in the command-line app, a plan named by `.vap` path in `--plan`,
  `VIZARCHITECT_PLAN` or a `plan` command (`PlanArgument`,
  `src/Apps/VizArchitect.App.Cli/Running/PlanArgument.cs`), `plan start --path` and `plan copy`
  (`src/Apps/VizArchitect.App.Cli/Commands/PlanCommands.cs`).

**Related:**

- **holds one** [Plan](../planning/plan.md) — its details and changes
- **points to** [System File](system-file.md) — by a path relative to itself; only the default
  system to open it with
- **belongs to** [System Folder](system-folder.md) — when it's saved in the folder's plans folder;
  otherwise it's kept anywhere a planner saves it
- **holds** [Thread](../planning/feedback/thread.md)s — of its plan

**Sources:** [Request 017](../../../specs/017-plans-outside-system-folder/request.md),
[Request 017 architecture](../../../specs/017-plans-outside-system-folder/architecture/system-architecture.md),
[Plan](../planning/plan.md), `src/Core/VizArchitect.Core/Planning/PlanPlace.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Core/VizArchitect.Core/Editing/SystemSessions.cs`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/`,
`src/Apps/VizArchitect.App.Cli/`
