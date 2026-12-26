# Service-Level Diagram

Two diagrams, split for readability: internal services and data stores first, then external
system integrations. Dashed arrows are non-HTTP or lower-frequency relationships (MSBuild evaluation, starting the TypeScript reader, starting the code editor, asking git for the author's email). See
[Services](services.md) and [External Dependencies](external-dependencies.md) for detail behind
each node, and [Open Questions](open-questions.md) for caveats called out inline below.

## Internal Services & Data Stores

```mermaid
flowchart TB
    subgraph Clients["Clients"]
        DesktopApp["VizArchitect.App.Desktop\n(Avalonia desktop app)"]
        CliApp["VizArchitect.App.Cli\n(command-line app)"]
    end

    subgraph Stores["Data Stores"]
        SystemFolder[("System folder\n<system-id>.vas (v12) + components/ + build-units/ + external-systems/ + regions/ + plans/ (+ threads) + .vizarchitect.lock\n+ code/ + flows/ + external-packages/ + package-groups/ when This system's files")]
        CodeArtifactsFolders[("Machine code artifacts folders\n<LocalApplicationData>/VizArchitect/code-artifacts/<id>/: code-artifacts.json + code/ + flows/ + external-packages/ + package-groups/")]
        CodeArtifactsList[("Machine code artifacts folder list\ncode-artifacts-folders.json")]
        CodeLocations[("Machine code location settings\ncode-locations.json")]
        UserCode[("The user's code\n.csproj + .cs, or tsconfig / package.json + .ts / .tsx / .js, read only (checked to exist on each level)")]
        EditorSettings[("Machine code editor settings\ncode-editor.json")]
        GenerationSettings[("Machine generation settings\ngeneration.json (build units at once)")]
        DotNetSdk[(".NET SDK\nfound by MSBuildWorkspace")]
        NodeJs[("Node.js + the project's node_modules\nstarted with the TypeScript reader")]
    end

    CodeEditor[["Architect's code editor\n(VS Code, Rider, Visual Studio, other, or the default app)"]]
    Git[["git\n(optional; author's email)"]]

    DesktopApp -->|"local file I/O: read on Open and when it changes, write on Save while holding the edit lock; plan comments written right away without it"| SystemFolder
    DesktopApp -->|"local file I/O: read on Open and when it changes, write on Save while holding the edit lock (This machine only)"| CodeArtifactsFolders
    DesktopApp -->|"local file I/O: read on Open, write when a default folder is picked, on Save and on delete"| CodeArtifactsList
    DesktopApp -->|"local file I/O: read on Open, write right away"| CodeLocations
    DesktopApp -->|"local file I/O: read only, on Generate / Refresh, up to the generation limit of build units at once"| UserCode
    DesktopApp -->|"local file I/O: read on each Generate / Refresh"| GenerationSettings
    DesktopApp -.->|"MSBuild evaluates projects"| DotNetSdk
    DesktopApp -.->|"starts node with the TypeScript reader"| NodeJs
    DesktopApp -->|"local file I/O: read on Open in Editor, write right away"| EditorSettings
    DesktopApp -.->|"starts a process with file + line"| CodeEditor
    DesktopApp -.->|"starts git config user.email"| Git
    CliApp -->|"local file I/O: read per command, write after each change while holding the edit lock; `comment` writes right away without it"| SystemFolder
    CliApp -->|"local file I/O: read per command, write after each change while holding the edit lock (This machine only)"| CodeArtifactsFolders
    CliApp -->|"local file I/O: read on Open, write when a default folder is picked"| CodeArtifactsList
    CliApp -->|"local file I/O: read, write right away"| CodeLocations
    CliApp -->|"local file I/O: read only, on code generate / refresh-all, up to the generation limit of build units at once"| UserCode
    CliApp -->|"local file I/O: read on code generate / refresh-all"| GenerationSettings
    CliApp -.->|"MSBuild evaluates projects"| DotNetSdk
    CliApp -.->|"starts node with the TypeScript reader"| NodeJs
    CliApp -.->|"starts git config user.email"| Git
```

**Caveats baked into this diagram:**
- Each app runs in its own process on the user's machine; the two share only the files. There's no server, no network call, and no shared database: the data stores are plain files on local disk, read and written through each app's own copy of the `VizArchitect.Core` module.
- Both apps may have one system folder open at once, but only the holder of the system's edit lock (`.vizarchitect.lock`) may change it. The desktop holds it while it has unsaved work; the command-line app holds it for an agent's session or one change command. The other app can only read; the desktop shows a read-only banner. A lock whose holder has gone quiet past its limit (2 minutes, or 10 for a session) is stale and is replaced by the next app to take it.
- A system folder may hold plans (`plans/<id>.vap`, each naming its system file), each a difference from the actual state. Either app can show the system as a plan would leave it; changing a plan takes the edit lock like any change.
- A system set to This machine only keeps its code artifacts in a folder on each machine, found through that machine's `code-artifacts-folders.json` by the system file's full path. The first app that needs one for a system picks a default (`<LocalApplicationData>/VizArchitect/code-artifacts/<system-id>`, then `-2`, …) and records it right away. Both apps on a machine share the list and the folders; the system folder's edit lock covers both, and both are stamped and watched.
- Both apps on a machine share the machine code location settings file, so a code location set in one is used by the other.
- Each user has their own machine code location settings file in their app-data folder; it's never shared between people. A system folder can be shared between people (through git, a file share, a zip), but that happens outside the app.
- The app isn't packaged or run by any CI pipeline yet; it's run from source.
- The app reads the user's code only when they generate or refresh a build unit, through the C# adapter (`VizArchitect.CodePort.Net`), which needs the .NET SDK installed and the project restored, or the TypeScript adapter (`VizArchitect.CodePort.TypeScript`), which needs Node.js and the project's packages installed; it never writes it.
- Generating reads up to the machine's generation limit of build units at once (5 by default), each on its own task inside the app, so a C# Refresh All can start several MSBuild build hosts and `node` readers at once. The run keeps the lock and applies everything as one change. Both apps share `generation.json`, which has no screen yet and is edited by hand.
- The desktop starts the architect's code editor as a separate process; it never talks to it after that. The command-line app only reports file and line.
- The code editor pick is per machine and used only by the desktop.
- Comments (threads in a plan file) are the one write that skips the edit lock. Either app writes them right away; every plan file write rereads the file's threads and writes only if the file didn't change meanwhile, retrying up to 5 times, so neither app's notes are lost.
- Both apps may start `git` to read the user's email for a note's author; without git they use the login name.

## External System Integrations

```mermaid
flowchart LR
```

**Caveats baked into this diagram:**
- None drawn: neither app talks to an external system. Its only outside dependencies are NuGet packages built into it (Avalonia, Avalonia.Controls.ColorPicker, CommunityToolkit.Mvvm).

## Relationship Reference

| From | To | Mechanism | Notes |
|---|---|---|---|
| VizArchitect.App.Desktop | System folder | Local file I/O (JSON) + edit lock file + folder watcher | `JsonSystemFolderStore`, `JsonEditLockStore` and `FileSystemFolderWatcher` in `VizArchitect.Core`; opened by the system file the user picks (its folder is the system folder), watched while open |
| VizArchitect.App.Desktop | Machine code artifacts folders | Local file I/O (JSON) + folder watcher | `JsonSystemFolderStore` with a `SystemPlaces` whose `ArtifactsFolder` is this machine's folder; resolved by `CodeArtifactsPlaces` |
| VizArchitect.App.Desktop | Machine code artifacts folder list | Local file I/O (JSON) | `JsonCodeArtifactsFolders` in `VizArchitect.Core`; path from `VizArchitectCoreOptions.CodeArtifactsFoldersFilePathInUse()` |
| VizArchitect.App.Desktop | Machine code location settings | Local file I/O (JSON) | `JsonCodeLocationSettings` in `VizArchitect.Core`; path from `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath`, watched while a system is open |
| VizArchitect.App.Desktop | The user's code | Local file I/O (read only) | `CSharpCodeAdapter` in `VizArchitect.CodePort.Net`, or `TypeScriptCodeAdapter` in `VizArchitect.CodePort.TypeScript` through the Node reader, called by Core's `CodeGeneration` through `ICodeReads` (`TaskCodeReads`), one task per build unit, up to the generation limit at once; path = code location + code path; each level checks its boxes' files exist (`FileSystemDiskProbe`) |
| VizArchitect.App.Desktop | Machine code editor settings | Local file I/O (JSON) | `JsonCodeEditorSettings` in `VizArchitect.Core`; path from `VizArchitectCoreOptions.CodeEditorSettingsFilePathInUse()`: `code-editor.json` beside the code location settings file |
| VizArchitect.App.Desktop | Machine generation settings | Local file I/O (JSON) | `JsonGenerationSettings` in `VizArchitect.Core`; `generation.json` beside the code location settings file; missing or bad → 5 |
| VizArchitect.App.Desktop | Architect's code editor | Process start | `ProcessCodeEditorLauncher`; the command from `KnownCodeEditors` or the Other… command, or the OS default app |
| VizArchitect.App.Desktop | git | Process start | `GitNoteAuthorFinder` (`Launching/`), `git -C <code location> config user.email`, then `--global`; 2 s timeout |
| VizArchitect.App.Desktop | .NET SDK | MSBuild in its own build host process (`MSBuildWorkspace`) | Found on the machine; missing SDK or unrestored project → the build unit's "code not found" reason |
| VizArchitect.App.Desktop | Node.js | Process start (`node typescript-reader/reader.js <path>`), JSON lines on standard output | `NodeReader` in `VizArchitect.CodePort.TypeScript`; `node` found on the `PATH`; missing Node.js or uninstalled packages → the build unit's "code not found" reason |
| VizArchitect.App.Cli | System folder | Local file I/O (JSON) + edit lock file | `JsonSystemFolderStore` and `JsonEditLockStore` in `VizArchitect.Core`; system file from `--system`, or the one `.vas` file in the current folder |
| VizArchitect.App.Cli | Machine code artifacts folders | Local file I/O (JSON) | As for the desktop |
| VizArchitect.App.Cli | Machine code artifacts folder list | Local file I/O (JSON) | Same file as the desktop |
| VizArchitect.App.Cli | Machine code location settings | Local file I/O (JSON) | Same file as the desktop, from `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath` |
| VizArchitect.App.Cli | The user's code | Local file I/O (read only) | `CSharpCodeAdapter` or `TypeScriptCodeAdapter`, as for the desktop, called by Core's `CodeGeneration` through `ICodeReads` (`TaskCodeReads`), one task per build unit, up to the generation limit at once; each level checks its boxes' files exist (`FileSystemDiskProbe`) |
| VizArchitect.App.Cli | Machine generation settings | Local file I/O (JSON) | Same file as the desktop, through `JsonGenerationSettings`; missing or bad → 5 |
| VizArchitect.App.Cli | .NET SDK | MSBuild in its own build host process (`MSBuildWorkspace`) | As for the desktop |
| VizArchitect.App.Cli | Node.js | Process start, as for the desktop | As for the desktop |
| VizArchitect.App.Cli | git | Process start | `GitNoteAuthorFinder` (`Running/`), as for the desktop |
