# Architecture doc changes

No new service, shared module or test suite.

## `docs/architecture/services.md`

- **Deployed Services → `VizArchitect.App.Desktop`**, Purpose: add "Edit → Edit System... picks
  where the system's code artifacts are saved (**Save code artifacts to...**: This machine only, with
  this machine's folder, or This system's files) as unsaved work, and File → Save asks whether to
  move, delete or leave the code artifacts already saved in the old place; a hint above the map
  offers Refresh All Code when a This machine only system has no code artifacts on this machine;
  Edit → Code Artifacts on This Machine… lists every system's code artifacts folder on this machine,
  with its size and whether its system file is still there, and deletes them".
- **Deployed Services → `VizArchitect.App.Cli`**, Purpose: add "`system show` reports
  `codeArtifacts` (`machine` / `systemFiles`) and, for `machine`, this machine's
  `codeArtifactsFolder`; the command-line app can't change either".
- **Shared Libraries → `VizArchitect.Core`**, Purpose: add "saving each system's code artifacts
  (generated code, method flows, external packages, package groups and the last refreshed time) in
  its system folder or in a code artifacts folder on this machine, as the system's choice says,
  with this machine's list of those folders (`code-artifacts-folders.json`) and a default folder per
  system under `LocalApplicationData/VizArchitect/code-artifacts/`".
- **Shared Libraries → `VizArchitect.Core.Api`**, Purpose: add "`SetCodeArtifactsPlace`,
  `CodeArtifactsFolderHolds`, `PendingCodeArtifactsMove`, `Save`'s carry-over and
  `DeleteMachineCodeArtifacts` on `IOpenSystem`; `CodeArtifactsFolders` and `DeleteCodeArtifacts`
  on `IMachineSettings`".
- **Shared Libraries → `VizArchitect.Domain.Common`**, Purpose: add "`CodeArtifactsStorage` and
  `CodeArtifactsCarryOver`".

## `docs/architecture/service-level-diagram.md`

**Internal Services & Data Stores** diagram:

- Change node `SystemFolder` label to `"System folder\n<system-id>.vas (v11, codeArtifacts) + components/ + build-units/ + external-systems/ + plans/ (+ threads) + .vizarchitect.lock\n+ code/ + flows/ + external-packages/ + package-groups/ when This system's files"`.
- Add node `CodeArtifactsFolders[("Machine code artifacts folders\n<LocalApplicationData>/VizArchitect/code-artifacts/<id>/: code-artifacts.json + code/ + flows/ + external-packages/ + package-groups/")]`.
- Add node `CodeArtifactsList[("Machine code artifacts folder list\ncode-artifacts-folders.json")]`.
- Add arrows:
  - `DesktopApp -->|"local file I/O: read on Open and when it changes, write on Save while holding the edit lock (This machine only)"| CodeArtifactsFolders`
  - `CliApp -->|"local file I/O: read per command, write after each change while holding the edit lock (This machine only)"| CodeArtifactsFolders`
  - `DesktopApp -->|"local file I/O: read on Open, write when a default folder is picked, on Save and on delete"| CodeArtifactsList`
  - `CliApp -->|"local file I/O: read on Open, write when a default folder is picked"| CodeArtifactsList`

**Caveats** — add:

- "A system set to This machine only keeps its code artifacts in a folder on each machine, found
  through that machine's `code-artifacts-folders.json` by the system file's full path. The first
  app that needs one for a system picks a default (`<LocalApplicationData>/VizArchitect/code-artifacts/<system-id>`,
  then `-2`, …) and records it right away. Both apps on a machine share the list and the folders;
  the system folder's edit lock covers both, and both are stamped and watched."

**Relationship Reference** — add rows:

| From | To | Mechanism | Notes |
|---|---|---|---|
| VizArchitect.App.Desktop | Machine code artifacts folders | Local file I/O (JSON) + folder watcher | `JsonSystemFolderStore` with a `SystemPlaces` whose `ArtifactsFolder` is this machine's folder; resolved by `CodeArtifactsPlaces` |
| VizArchitect.App.Desktop | Machine code artifacts folder list | Local file I/O (JSON) | `JsonCodeArtifactsFolders` in `VizArchitect.Core`; path from `VizArchitectCoreOptions.CodeArtifactsFoldersFilePathInUse()` |
| VizArchitect.App.Cli | Machine code artifacts folders | Local file I/O (JSON) | As for the desktop |
| VizArchitect.App.Cli | Machine code artifacts folder list | Local file I/O (JSON) | Same file as the desktop |

## `docs/architecture/external-dependencies.md`

- **Data Stores → System folder**: add "Holds `code/`, `flows/`, `external-packages/` and
  `package-groups/`, and the system file's `lastRefreshedAt`, only when the system is set to This
  system's files (`codeArtifacts`, format version 11). For This machine only, code artifacts left in
  the folder are never read."
- Add **Data Stores → Machine code artifacts folders**: "One folder per system set to This machine
  only, per user, by default `<LocalApplicationData>/VizArchitect/code-artifacts/<system-id>`
  (`%LOCALAPPDATA%` on Windows, `~/Library/Application Support` on macOS, `~/.local/share` on Linux),
  or any folder the user picks in Edit System. Never shared. Holds `code-artifacts.json` (format
  version, system ID, last refreshed time) and the same `code/`, `flows/`, `external-packages/` and
  `package-groups/` files the system folder would. Written on save by `JsonSystemFolderStore`, while
  holding the system folder's edit lock; deleted from the Code Artifacts on This Machine… dialog.
  Tests use a temporary folder. Used by VizArchitect.App.Desktop and VizArchitect.App.Cli."
- Add **Data Stores → Machine code artifacts folder list (`code-artifacts-folders.json`)**: "One
  JSON file per user beside `code-locations.json`, never shared. Maps each system file's full path
  to its code artifacts folder on this machine. Written by `JsonCodeArtifactsFolders`
  (`src/Core/VizArchitect.Core/Settings/`) when a default is picked, on save (a new folder, or a
  renamed system file) and on delete. Tests use a file in a temporary folder or an in-memory fake.
  Used by VizArchitect.App.Desktop and VizArchitect.App.Cli."

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

- **Views → Windows and dialogs**: add "`SystemDetailsDialog` — Edit System's ID, name and
  description, plus **Save code artifacts to...** (This machine only / This system's files (may
  highly increase Git repository size)) and, for This machine only, the folder with Browse…" and
  "`CodeArtifactsDialog` — Edit → Code Artifacts on This Machine…: each system file, its folder, its
  size and whether its system file is missing, with Delete".
- **View Models → Main window and map**: `SystemMapViewModel` adds "`ShowsNoCodeArtifactsHint`
  (the hint above the map with Refresh All Code)"; `AppSessionViewModel` adds "`SaveOpenSystem` asks
  move / delete / leave when `PendingCodeArtifactsMove` says the old place holds code artifacts;
  `ShowCodeArtifactsCommand`".
- **View Models → Dialog view models**: `SystemDetailsDialogViewModel` "also picks where code
  artifacts are saved, warns when the picked folder already holds code artifacts, and calls
  `SetCodeArtifactsPlace`"; add `CodeArtifactsDialogViewModel` and `CodeArtifactsEntryViewModel`.
- **Dialog service**: add `PickCodeArtifactsFolder` and `AskCodeArtifactsCarryOver`;
  `CreateDialogFor` maps `SystemDetailsDialogViewModel` to `SystemDetailsDialog` before
  `ItemDetailsDialogViewModel`.
- **Data stores**: add the machine code artifacts folders and their list, through Core.

## `docs/architecture/components/vizarchitect-app-desktop/component-diagram.md`

- **Static View**: add `CodeArtifactsDialogViewModel → IMachineSettings` and
  `SystemDetailsDialogViewModel → IDialogService` arrows.

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- **Output**: `SystemOutput` adds `codeArtifacts` and `codeArtifactsFolder`.

## `docs/architecture/modules/VizArchitect.Core.md`

- **Project layout**: add `Settings/ICodeArtifactsFolders.cs`, `Settings/JsonCodeArtifactsFolders.cs`,
  `Editing/CodeArtifactsPlaces.cs`, `Editing/Changes/SetCodeArtifactsPlaceChange.cs`,
  `Storage/SystemPlaces.cs`, `Storage/CodeArtifactsFileDocument.cs`.
- **Every change goes through `OpenSystem.Apply`**: add "`SetCodeArtifactsPlaceChange` writes the
  system file and carries this machine's folder, which reaches `code-artifacts-folders.json` only at
  `Save`. Like generating and the code location, it always changes the actual state, never an open
  plan. `Save(folderPath, carryOver)` first works out the new `SystemPlaces`; when they changed it
  moves, deletes or leaves the old place's code artifacts on disk (`Move` clears the new place
  first), then writes the pending files and reads the system again. A save that renames the system
  file re-keys this machine's entry. `GenerateCodeChange` writes `ItemRef.TheLastRefresh` instead of
  `ItemRef.TheSystem` after a Refresh All."
- **Ports**: add `ICodeArtifactsFolders` (`Settings/`), registered by `AddVizArchitectCore` with
  `CodeArtifactsFoldersFilePathInUse()` (`code-artifacts-folders.json` beside the code location
  settings file), and `VizArchitectCoreOptions.CodeArtifactsRoot` (default
  `<LocalApplicationData>/VizArchitect/code-artifacts`).
- **The system folder: one JSON file per item**: add "`Load`, `Save` and `StampOf` take a
  `SystemPlaces`; `FilePathOf` sends code, flow, external package and package group files and
  `TheLastRefresh` to `ArtifactsFolder`, which is the system folder for This system's files. A
  code artifacts folder holds `code-artifacts.json` (`CodeArtifactsFileDocument`: format version,
  system ID, last refreshed time) and the same kind folders. The system file records
  `codeArtifacts` (`machine` / `systemFiles`, missing → system files) and leaves `lastRefreshedAt`
  out for This machine only." Change the format version paragraph: "now `11`, which adds
  `codeArtifacts`; version 10 and older folders open as This system's files."
- **Every file write goes through `SafeFileWriter`**: add `JsonCodeArtifactsFolders`.
- **Testing**: add "stores take a `SystemPlaces`; tests for This machine only point
  `ArtifactsFolder` and `CodeArtifactsRoot` at temporary folders".

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- **Project layout**: add DTOs `CodeArtifactsFolderCheckDto`, `CodeArtifactsMoveDto`,
  `CodeArtifactsFolderDto`.
- **One method per user action**: add "`SetCodeArtifactsPlace` and `DeleteMachineCodeArtifacts`
  are writes; `CodeArtifactsFolderHolds` and `PendingCodeArtifactsMove` are reads; `Save` takes a
  `CodeArtifactsCarryOver` (default `Leave`). `IMachineSettings` adds `CodeArtifactsFolders` (read)
  and `DeleteCodeArtifacts` (write, may throw `EditLockedException`)." `SystemDto` gains
  `CodeArtifacts`, `CodeArtifactsFolder` and `HasNoCodeArtifacts`.

## `docs/architecture/modules/VizArchitect.Domain.Common.md`

- Add `CodeArtifactsStorage` (`Machine`, `SystemFiles`) and `CodeArtifactsCarryOver` (`Move`,
  `Delete`, `Leave`) to its list of shared value types.

## Outside `docs/architecture/` (for `/mich-implement`)

- `docs/cli/commands.md` and `docs/cli/vizarchitect.1`: `system show` prints `codeArtifacts` and
  `codeArtifactsFolder`.
- `docs/domain/`: the domain changes listed in [request.md](../request.md#domain-changes).
