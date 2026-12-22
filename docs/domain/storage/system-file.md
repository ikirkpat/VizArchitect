# System File

A system file is the one file at the top of a [System Folder](system-folder.md) that describes the
system: its details, its links to other systems, its shared code location and its code artifacts
storage choice. It's what marks a
folder as a system folder, and it's what people pick to open a system, in the desktop app's
File → Open… (Ctrl+O) or with the command-line app's `--system`. Its name ends in `.vas`, short for
"VizArchitect System", and is the system's ID, such as `orders-api.vas`. The app writes it at the
system's first save, and renames it whenever the system's ID changes.

**Also known as:** "root index file" (before request 013); `system.json` (its old, fixed name);
`ItemRef.TheSystem` and `SystemFileDocument` in the code.

**Rules:**
- A system folder holds exactly one `.vas` file. A folder with none, or with more than one, can't
  be opened as a system, and the user is told why.
- File → Open… opens a `.vas` file as a system and a `.vap` file as a plan. Picking any other file
  is refused, with a message saying system files end in `.vas` and plan files in `.vap`.
- The app names it after the system's ID. Any `.vas` name still opens, but the next save that
  writes it renames it to match the ID.
- When the system's ID changes, the file is renamed at the next save (straight away in the
  command-line app). The new file is written before the old one is deleted, so a save that stops
  part-way never leaves the folder without one.
- What it holds is exactly what `system.json` held: only its name changed. The other files in the
  folder keep their names.
- It holds when the system's code was last read only when the system is set to This system's files.
- Its path is what each machine matches the system's code artifacts folder by; when this machine
  renames it, this machine's entry follows.
- A folder that already holds a `.vas` file can't take a new system.
- In the command-line app, a command with no `--system` uses the one `.vas` file in the current
  folder, and is refused if there's none or several.
- Folders saved before request 013, which have `system.json` and no `.vas` file, aren't system
  folders; people rename the file by hand.

**Watch out:** the system file is not the system folder. People open the file, but the app keeps
working on the folder that holds it, which also holds the components, build units, code, external
packages, external systems and the edit lock.

**In code:**

- **Domain** — no class of its own: `SystemSessions.Open`, `StartEditSession`, `EndEditSession`
  and `SystemFileIn` take or find it (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`).
- **Data** — `ItemRef.TheSystem` (`src/Core/VizArchitect.Core/Storage/ItemRef.cs`), written as
  `<system-id>.vas` with the shape `SystemFileDocument`
  (`src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs`) by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`), which also finds it
  (`SystemFileIn`), checks it (`FolderOf`) and deletes any other `.vas` file after writing it.
- **UI** — "Open a system or plan file" from File → Open…, showing "VizArchitect system or plan"
  (`*.vas`, `*.vap`) files (`AvaloniaDialogService.PickSystemOrPlanFileToOpen`), and "Open a system
  file" from Choose Another System…, showing "VizArchitect system" (`*.vas`) files
  (`AvaloniaDialogService.PickSystemFileToOpen`,
  `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`, with wording in
  `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`).
- **API** — `ISystemSessions.Open`, `StartEditSession`, `EndEditSession` and `SystemFileIn`, and
  `SystemFileFormat.Extension` (`src/Core/VizArchitect.Core.Api/ISystemSessions.cs`,
  `src/Core/VizArchitect.Core.Api/SystemFileFormat.cs`).
- **Other** — the command-line app's `--system` option (`CliOptions`,
  `src/Apps/VizArchitect.App.Cli/Commands/CliOptions.cs`; `SystemFolderRunner.SystemFilePathOf`,
  `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs`).

**Related:**

- **belongs to** [System Folder](system-folder.md) — one per folder, at its top
- **describes** [System](../map/system.md) — its details, its links to other systems, its shared
  code location and its code artifacts storage choice
- **is matched to** [Code Artifacts Folder](code-artifacts-folder.md) — on each machine, by its path
- **is pointed to by** [Plan File](plan-file.md) — as the default system to open the plan with

**Sources:** [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 013](../../../specs/013-system-file-extension/request.md),
[Request 013 architecture](../../../specs/013-system-file-extension/architecture/system-architecture.md),
`src/Core/VizArchitect.Core/Storage/`, `src/Core/VizArchitect.Core/Editing/SystemSessions.cs`,
`src/Core/VizArchitect.Core.Api/ISystemSessions.cs`, `src/Core/VizArchitect.Core.Api/SystemFileFormat.cs`,
`src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`,
`src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs`
