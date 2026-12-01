# Architecture doc changes

No new service, module or test suite.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after "reading a build unit's C# code into a map of its
  namespaces or folders, files, types and members," add "opening a box's code in the architect's
  code editor (Open in Editor, Ctrl+G; Edit → Code Editor…),".
- **VizArchitect.App.Cli**, Purpose: add "; `map show` gives each box's file and line".
- **Shared Libraries**:
  - `VizArchitect.CodePort`: add `CodeSpotInfo` to the record list.
  - `VizArchitect.Core`: add "where each type and member is written, each box's place on disk
    (`CodeSpotFinder`, `IDiskProbe`), and this machine's code editor pick".
  - `VizArchitect.Core.Api`: "`ISystemSessions`, `IOpenSystem` and their DTOs" becomes
    "`ISystemSessions`, `IOpenSystem`, `IMachineSettings` and their DTOs".
  - `VizArchitect.CodePort.Net`: "into public nodes" becomes "into public nodes (with each type's
    and member's file and line)".

## `service-level-diagram.md`

- Internal diagram: add a store node `EditorSettings[("Machine code editor settings\ncode-editor.json")]`,
  an arrow `DesktopApp -->|"local file I/O: read on Open in Editor, write right away"| EditorSettings`,
  and change `UserCode`'s label to "The user's code\n.csproj + .cs, read only (checked to exist on
  each level)".
- Add a node `CodeEditor[["Architect's code editor\n(VS Code, Rider, Visual Studio, other, or the default app)"]]`
  and the arrow `DesktopApp -.->|"starts a process with file + line"| CodeEditor`.
- Caveats: add "The desktop starts the architect's code editor as a separate process; it never
  talks to it after that. The command-line app only reports file and line." and "The code editor
  pick is per machine and used only by the desktop."
- Relationship Reference: add rows
  - `VizArchitect.App.Desktop | Machine code editor settings | Local file I/O (JSON) | JsonCodeEditorSettings in VizArchitect.Core; path from VizArchitectCoreOptions.DefaultCodeEditorSettingsFilePath`
  - `VizArchitect.App.Desktop | Architect's code editor | Process start | ProcessCodeEditorLauncher; the command from KnownCodeEditors or the Other… command, or the OS default app`
  - The two "The user's code" rows: add "; each level checks its boxes' files exist (`FileSystemDiskProbe`)".

## `external-dependencies.md`

- **System folder**: in the `code/…json` description, "(each by a key the language adapter makes,
  with its kind, kind label, name and its namespace and folder parents)" adds ", and for types and
  members the file they're written in (a path inside the code location) and the line".
- New data store, **Machine code editor settings (`code-editor.json`)**: "One JSON file per user at
  `<app-data>/VizArchitect/code-editor.json`, never shared. Holds the code editor the user picked
  on this machine (an editor ID and, for Other…, the command they typed) and whether the 'pick an
  editor' hint has been shown. Written right away by `JsonCodeEditorSettings`
  (`src/Core/VizArchitect.Core/Settings/`) through `SafeFileWriter`; read on each Open in Editor.
  The path comes from `VizArchitectCoreOptions.DefaultCodeEditorSettingsFilePath()`. Tests use a
  temporary file or `FakeMachineSettings`. Used by VizArchitect.App.Desktop."
- **The user's code**: add "Each code level also checks that its boxes' files exist (and whether a
  build unit's code path is a folder), through `IDiskProbe`."
- New external system, **The architect's code editor**: "The editor the architect picked on this
  machine (VS Code, Rider, Visual Studio, or another one's command), or the OS's default app for
  the file. The desktop starts it as a process, with the file and line, on Open in Editor, and
  never talks to it afterwards. Not found or not startable → an error message pointing to
  Edit → Code Editor…. Used by VizArchitect.App.Desktop."

## `modules/VizArchitect.CodePort.md`

- **Project layout**: add `CodeSpotInfo.cs` to the record list.
- **Results are language-neutral records**: add "A type or member names where it's written
  (`Spot`: the file's full path and the 1-based line of its name); for a type split over several
  files, the first by path order, the same file its folder parent is. Other nodes have none."

## `modules/VizArchitect.CodePort.Net.md`

- **Each node gets both parents**: add "`SymbolReader` also gives each type and member its `Spot`:
  the type's first file by path order and the line of its name there, and a member's own file and
  line."

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add `IMachineSettings.cs`, `CodeSpotDto`, `CodeEditorDto`.
- **One method per user action; writes return nothing**: add "`IMachineSettings` holds this
  machine's code editor pick: `CodeEditor` and `HasShownEditorHint` are reads; `SetCodeEditor` and
  `MarkEditorHintShown` are writes returning `Task`. It needs no open system."
- Add to the `CodeMapFor` sentence: "Each box carries its `Spot`: where its code is on this machine
  (full path, path inside the code location, line) or why not (`Problem`), or null when it has
  nothing to open."
- **Testing**: add `FakeMachineSettings` to the fakes in `tests/Apps/VizArchitect.App.Fakes/`, and
  `FakeOpenSystem`'s scripted boxes can carry a `Spot`.

## `modules/VizArchitect.Core.md`

- **Project layout**:
  - `Systems/`: add "`CodeSpot` (a node's file inside the code location and line), held on
    `CodeNode`".
  - Add **`CodeSpots/`**: "`CodeSpotFinder` fills each box of a worked-out code map with its spot,
    or a problem (`NoCodeLocationProblem`, `CodeNotFoundProblem`, `RefreshNeededProblem`), or none
    when the box has nothing to open; it reads the disk only through `IDiskProbe`. Called by
    `OpenSystemApi.CodeMapFor` right after `CodeMapBuilder`, which stays disk-free. Read only."
  - `Storage/`: add "`IDiskProbe` (`FileSystemDiskProbe`) says whether a path is a file or a
    folder"; `CodeNodeFileDocument` gains `file` and `line`.
  - `Settings/`: add "`ICodeEditorSettings` / `JsonCodeEditorSettings`, this machine's code editor
    pick, in its own file".
  - `ApiAdapters/`: add `MachineSettingsApi`; `VizArchitectCoreOptions` gains
    `CodeEditorSettingsFilePath` and `DefaultCodeEditorSettingsFilePath()`.
- **Write methods return nothing**: add `ICodeEditorSettings`' `Set…` methods to the list.
- **Ports with one JSON implementation each**: add `IDiskProbe` and `ICodeEditorSettings` to the
  list of ports.
- **The system folder**: add "A code node's `file` and `line` are optional; nodes saved before
  they existed load without them (format version 5 unchanged)."
- **Testing**: add `FakeDiskProbe` and `FakeCodeEditorSettings` to the fakes; `CodeSpotFinder`
  unit tested in `CodeSpots/`; `JsonCodeEditorSettings` integration tested in `Settings/`.

## `components/vizarchitect-app-desktop/`

- **`conventions.md`**:
  - Interface Design › The screen: in the Edit menu list, add "Code Editor… (pick the editor Open
    in Editor uses on this machine; works with no system open and while read-only)". In
    "Right-click menus", add "Open in Editor (Ctrl+G / Cmd+G) on build units whose code path is a
    file, code files, types and members of owned build units, shown before Hide; not on
    namespaces, folders, packages or components". In "Menu items have shortcuts", add "Open in
    Editor is Ctrl+G (Cmd+G) on the map, shown in the box menu". In "Only one app edits a system
    at a time", add Open in Editor to what stays on.
  - Organization › Layers: add **Launching** (`Launching/`): "starts outside programs the app
    hands off to: `ICodeEditorLauncher` and `ProcessCodeEditorLauncher`, which opens a file at a
    line in the picked code editor (`KnownCodeEditors`) or the OS default app. The interface
    depends on Core.Api DTOs only; view models use it so they can be tested with a fake."
  - Thematic Rules: "Only Core and the language adapters … The app asks it for `ISystemSessions`"
    becomes "… for `ISystemSessions` and `IMachineSettings`".
  - Design Patterns: add **Launching** › "**Behind an interface, failures as `IOException`.** A
    launcher turns a program that can't be started into an `IOException` with a message for the
    user, so commands catch it like any file error."
- **`components.md`**:
  - Startup › Composition root: gets `IMachineSettings` and builds `ProcessCodeEditorLauncher`.
  - Views › Windows and dialogs: add `CodeEditorDialog`. UI text: the new `MapText`, `WindowText`
    and `DialogText` entries.
  - View Models › Main window and map: `MapLevelViewModel` gains `OpenInEditorCommand` and
    `OpenInEditorMenuItem()`; `MapBoxViewModel` gains `Spot`; `MapMenuItemViewModel` gains
    `ShortcutKey`; `MainWindowViewModel` gains `PickCodeEditorCommand`; add `CodeEditorPicker`.
    Dialog view models: add `CodeEditorDialogViewModel`.
  - New section **Launching (`Launching/`)**: `ICodeEditorLauncher`, `ProcessCodeEditorLauncher`,
    `KnownCodeEditors`.
  - VizArchitect.Core.Api …: add `IMachineSettings`, `CodeSpotDto`, `CodeEditorDto`. Data stores:
    add the code editor settings file and the architect's code editor.
- **`component-diagram.md`** › Static View: add the `Launching` component (view models → it →
  the code editor process) and the `IMachineSettings` arrow from view models to Core.Api.
- **`README.md`** › At a Glance: add "opens a box's code in the architect's code editor".

## `components/vizarchitect-app-cli/`

- **`components.md`** › Output › `OutputMapper`, output records: add `CodeOutput`, carried by
  `BoxOutput.Code`.
- **`conventions.md`**: no change (the answer shape rules already cover it).

## Test suites

No new suite. Coverage lands in the existing ones:
- Unit: `CodeSpotFinder`, `ReadMapping`, `MachineSettingsApi`; desktop view models with
  `ScriptedCodeEditorLauncher` and `FakeMachineSettings`; CLI `map show` output.
- Integration: `SymbolReader` spots against a new partial-class sample project; `CodeFiles`
  round trip with file and line; `JsonCodeEditorSettings`; `FileSystemDiskProbe`.
- Headless UI: the menu item, Ctrl+G and the Code Editor dialog.
