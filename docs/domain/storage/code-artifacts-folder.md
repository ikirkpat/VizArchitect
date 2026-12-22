# Code Artifacts Folder

A code artifacts folder is the folder on one machine that holds one system's code artifacts while
the system is set to **This machine only**. Each machine has its own, never shared, so generated
code stays out of the team's repository. The app picks a default the first time a machine needs one
for the system, and an architect can pick another in Edit System. Each machine finds a system's
folder through its own list, by the path to the system file. The Code Artifacts on This Machine
dialog lists them all, so people can see how much room they take and delete the ones they don't
need.

**Also known as:** "Folder on this machine" in the "Edit system" dialog; `codeArtifactsFolder` in
the command-line app; `SystemPlaces.ArtifactsFolder` in the code.

**Rules:**
- A system set to This machine only always has one on each machine. When a machine's list has none
  for the system file, the app that needs it, desktop or command-line, picks a default and records
  it.
- The default is in the place the operating system gives an app for one user's own data, named
  after the system's ID, with a number added when that name is taken (`shop`, then `shop-2`).
- Changing the folder is unsaved work until the next File → Save. It's never recorded in the system
  folder.
- Picking a folder that already holds code artifacts warns first. If the user goes ahead, the
  system shows them as its own.
- When this machine renames the system file, its list entry follows. A system folder moved on disk
  has a new path, so it gets a new default folder until the user points it at the old one.
- Both apps on a machine use the same list and folders, and the system's
  [Edit Lock](edit-lock.md) decides which may write to them.
- Deleting one takes away its code artifacts and its list entry, never the system or any other file
  in the folder. The folder goes too if that empties it.
- The open system's can be deleted only with no unsaved work and while no other app holds the edit
  lock. The system then shows nothing generated until it's refreshed.

**Watch out:** this isn't the [System Folder](system-folder.md), which holds the system and is
shared, or the [Code Location](code-location.md), where the code itself is.

**In code:**

- **Domain** — `CodeArtifactsPlaces` (`src/Core/VizArchitect.Core/Editing/CodeArtifactsPlaces.cs`)
  finds or picks a system's folder; `MachineCodeArtifacts`
  (`src/Core/VizArchitect.Core/Editing/MachineCodeArtifacts.cs`) lists and deletes them.
- **Data** — the folder holds `code-artifacts.json` (`CodeArtifactsFileDocument`,
  `src/Core/VizArchitect.Core/Storage/CodeArtifactsFileDocument.cs`) and the code, method flow,
  external package and package group files, written by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`). The machine's list is
  `code-artifacts-folders.json`, kept by `JsonCodeArtifactsFolders`
  (`src/Core/VizArchitect.Core/Settings/JsonCodeArtifactsFolders.cs`).
- **UI** — the folder field in the "Edit system" dialog (`SystemDetailsDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemDetailsDialogViewModel.cs`), and Edit → Code
  Artifacts on This Machine… (`CodeArtifactsDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeArtifactsDialogViewModel.cs`).
- **API** — `SystemDto.CodeArtifactsFolder` (`src/Core/VizArchitect.Core.Api/SystemDto.cs`) and
  `IMachineSettings.CodeArtifactsFolders` and `DeleteCodeArtifacts`
  (`src/Core/VizArchitect.Core.Api/IMachineSettings.cs`).
- **Other** — the command-line app's `system show` (`SystemOutput`,
  `src/Apps/VizArchitect.App.Cli/Output/SystemOutput.cs`).

**Related:**

- **belongs to** [System](../map/system.md) — one per machine, while it's set to This machine only
- **is used by** [Code Artifacts Storage](code-artifacts-storage.md) — when it's This machine only
- **is matched by** [System File](system-file.md) — on each machine, by its path
- **keeps the code artifacts of** [Actual State](../map/actual-state.md)

**Sources:** [Request 032](../../../specs/032-machine-only-generated-code/request.md),
[Request 032 architecture](../../../specs/032-machine-only-generated-code/architecture/system-architecture.md),
`src/Core/VizArchitect.Core/Editing/CodeArtifactsPlaces.cs`,
`src/Core/VizArchitect.Core/Editing/MachineCodeArtifacts.cs`,
`src/Core/VizArchitect.Core/Settings/JsonCodeArtifactsFolders.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`
