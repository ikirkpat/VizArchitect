# Code Artifacts Storage

Code artifacts storage is a system's choice of where its code artifacts are saved. Code artifacts
are everything the product saves from reading a system's code: the namespaces, code folders, code
files, types and members below its build units, their method flows and the links between them, the
external packages they use, the package groups those packages are in, and when the code was last
read. The choice is **This machine only**, which keeps them in a folder on each machine and out of
the repository, or **This system's files**, which shares them in the system folder with everyone
who gets it. An architect picks it in Edit System, and the whole team shares the pick.

**Also known as:** "Save code artifacts to..." in the desktop app; `CodeArtifactsStorage` in the
code; `codeArtifacts` in the system file and the command-line app.

**Rules:**
- Every system has exactly one choice, saved or not.
- A new system starts with This machine only. A system saved before the choice existed has This
  system's files, until someone switches it.
- The choice covers code artifacts only. Build units and everything above them, the links between
  build units and between systems, regions, the placements of nodes in them, and plans are always kept in
  the system folder. A machine without a placed node keeps its placement but can't show it.
- Changing it is unsaved work until the next File → Save, and needs the
  [Edit Lock](edit-lock.md). Only the desktop app can change it; the command-line app shows it.
- When a save moves where code artifacts are kept and the old place holds some, the user is asked
  whether to move them, delete them or leave them. Cancelling saves nothing.
- Moving them replaces any code artifacts already in the new place.
- With This machine only, a machine that hasn't read the code shows nothing generated and "Never
  refreshed", with a hint that offers to refresh all code.
- Code artifacts left in the system folder are never read while the choice is This machine only.
- Changing it always changes the system itself, never an open plan.

**Watch out:** this isn't where the code is. That's the [Code Location](code-location.md), which has
its own "on this machine only" or "shared" choice; the two choices don't affect each other.

**In code:**

- **Domain** — `CodeArtifactsStorage`
  (`src/Core/VizArchitect.Domain.Common/CodeArtifactsStorage.cs`), held by `SoftwareSystem`
  (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`) and changed by
  `SetCodeArtifactsPlaceChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/SetCodeArtifactsPlaceChange.cs`). What happens to
  the old place's code artifacts is `CodeArtifactsCarryOver`
  (`src/Core/VizArchitect.Domain.Common/CodeArtifactsCarryOver.cs`).
- **Data** — the `codeArtifacts` field of the system file (`SystemFileDocument`,
  `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs`); `SystemPlaces`
  (`src/Core/VizArchitect.Core/Storage/SystemPlaces.cs`) says which folder each file goes to.
- **UI** — the "Save code artifacts to..." choice in the "Edit system" dialog
  (`SystemDetailsDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemDetailsDialogViewModel.cs`), the move, delete
  or leave question (`CodeArtifactsCarryOverDialog`,
  `src/Apps/VizArchitect.App.Desktop/Views/CodeArtifactsCarryOverDialog.axaml.cs`), and the hint
  above the map (`SystemMapViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`).
- **API** — `IOpenSystem.SetCodeArtifactsPlace` and `Save`
  (`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`), and `SystemDto.CodeArtifacts`
  (`src/Core/VizArchitect.Core.Api/SystemDto.cs`).
- **Other** — the command-line app's `system show` (`SystemOutput`,
  `src/Apps/VizArchitect.App.Cli/Output/SystemOutput.cs`).

**Related:**

- **belongs to** [System](../map/system.md) — exactly one per system
- **is held in** [System Folder](system-folder.md) — in its system file
- **uses** [Code Artifacts Folder](code-artifacts-folder.md) — one per machine, for This machine
  only
- **saves the code artifacts of** [Actual State](../map/actual-state.md)
- **saves** [External Package](../map/external-package.md)
- **saves** [Package Group](../map/package-group.md)

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md),
[Request 032 architecture](../../../specs/032-machine-only-generated-code/architecture/system-architecture.md),
`src/Core/VizArchitect.Domain.Common/`, `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/`
