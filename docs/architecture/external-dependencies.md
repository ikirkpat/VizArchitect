# External Dependencies

Data stores and outside systems the platform depends on. See
[Service-Level Diagram](service-level-diagram.md) for how services connect to these.

## Data Stores

### System folder
A folder the user picks, holding one system: one system file at the root, `<system-id>.vas`
("VizArchitect System"; any `.vas` name opens, but a folder with none or with more than one isn't a
system folder; it's renamed to the system's ID whenever it's written), holding the format version,
ID, name,
description, optional shared code location as a relative path, last refreshed time, the code
grouping (namespace or folder), and the "calls
out to" links that start at the system, each by its source point, target system ID, target point
and pattern IDs), one
`components/<component-id>.json` per component, recording its owner's ID, and one
`build-units/<component-id>.<build-unit-id>.json` per build unit, recording its owner component's
ID, its code path relative to the code location, its language adapter's ID, and the links that
start at it (each by its source point, target build unit, target point and pattern IDs; a link
found in code is marked `fromCode` and may point at a build unit in another component), one
`code/<component-id>.<build-unit-id>.json` per generated build unit, recording when it was last
generated, why its code wasn't found if it wasn't, its public namespaces, folders, files, types and
members (each by a key the language adapter makes, with its kind, kind label, name and its
namespace and folder parents, and for types and members the file they're written in (a path inside
the code location) and the line, written as `null` when absent), and the "calls", "inherits" and "implements" links that start in it,
one `external-packages/<name>@<version>.json` per external package, recording its name, version,
whether it's a platform library, and only the namespaces, types and members the system's code
touches, one
`package-groups/<id>.json` per package group, recording its ID, name, description, the package
names in it and its home level, and one
`external-systems/<id>.json` per external system, recording its owner system's ID and the links
that start at it, in the same shape as the system's links, one
`regions/<id>.json` per region, recording its ID, name, description, shape (solid or hollow), color,
the region it's nested in, the region in its middle, its number if it's a sub-region, its home level,
the nodes placed in it, its position, rotation, size, middle size, place and share on each level, and
the links that start at it (regions are always kept in the system folder, whatever `codeArtifacts`
says), and one `plans/<name>.vap` per plan kept in the plans folder (`<plan-id>.vap` by default; a plan
file can also be kept anywhere outside the folder)
(`.vap`, short for "VizArchitect Plan"): its ID, the path of the system file from the plan file
(`systemFile`, such as `../shop.vas`, rewritten when a new system ID renames the system file), title, description, links, created and updated times, and its entries (one per item the
plan adds, removes or changes, naming the item as the actual state does), and its threads
(`threads`: one per thread, with its ID, its place (the items it's on, each a plan item or a line
between two items with a pattern, or the item it's inside, or the world view), and its notes in
order, each with its ID, Markdown text, author name, whether an agent wrote it, and when it was
written and last edited). The system file's format
version is 12, which adds `regions/`; folders without it open with no regions. Version 11 added
`codeArtifacts` (where the system's code artifacts are saved); folders without it open as This
system's files. Folders written as version 1 to 4 still open, with no
generated code, and folders without `plans/` or `package-groups/` still open. The folder holds
`code/`, `flows/`, `external-packages/` and `package-groups/`, and the system file's
`lastRefreshedAt`, only when the system is set to This system's files. For This machine only, code
artifacts left in the folder are never read. Folders with only
`system.json` (from before the `.vas` file) aren't system folders. All files are indented JSON. Written by `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/`) by the desktop on
File → Save and by the command-line app after each change command, and only by the holder of the
edit lock; only the files the changes touch are written, each through a temporary file and a move.
Threads are the exception: either app writes them right away, without the edit lock, through
`JsonPlanNoteStore`; every write of a plan file rereads its threads and writes only if the file
didn't change since, retrying up to 5 times (`PlanFileRetry`). A plan file with no `threads` reads
as having none.
Read when the system is opened, and by the command-line app on every command. Also holds
`.vizarchitect.lock` while an app holds the system's edit lock: a JSON record of the holder
(`desktop`, `cli-session` or `cli-command`), its ID, machine, since and last activity, written by
`JsonEditLockStore` (`src/Core/VizArchitect.Core/Storage/`). It's created only if missing,
refreshed every 30 seconds by the desktop while it protects unsaved work and on each command in a
session, and deleted when let go. It's ignored when checking a folder is empty and when stamping,
and teams should keep it out of version control. While a system is open, Core watches the folder
and its subfolders for changes. It's local disk in every environment; integration and headless UI
tests use a temporary folder instead. People share it outside the app (git, a file share, a zip).
Used by VizArchitect.App.Desktop and VizArchitect.App.Cli.

### Machine code artifacts folders
One folder per system set to This machine only, per user, by default
`<LocalApplicationData>/VizArchitect/code-artifacts/<system-id>` (`%LOCALAPPDATA%` on Windows,
`~/Library/Application Support` on macOS, `~/.local/share` on Linux), or any folder the user picks
in Edit System. Never shared. Holds `code-artifacts.json` (format version, system ID, last
refreshed time) and the same `code/`, `flows/`, `external-packages/` and `package-groups/` files
the system folder would. Written on save by `JsonSystemFolderStore`, while holding the system
folder's edit lock; deleted from the Code Artifacts on This Machine… dialog, which takes away only
those files, and the folder too if that empties it. Tests use a temporary folder. Used by
VizArchitect.App.Desktop and VizArchitect.App.Cli.

### Machine code artifacts folder list (`code-artifacts-folders.json`)
One JSON file per user beside `code-locations.json`, never shared. Maps each system file's full
path to its code artifacts folder on this machine. Written by `JsonCodeArtifactsFolders`
(`src/Core/VizArchitect.Core/Settings/`) when a default is picked, on save (a new folder, or a
renamed system file) and on delete. Tests use a file in a temporary folder or an in-memory fake.
Used by VizArchitect.App.Desktop and VizArchitect.App.Cli.

### Machine code location settings (`code-locations.json`)
One JSON file per user at `<app-data>/VizArchitect/code-locations.json` (the OS's application data
folder), never shared. Holds, for each system folder's full path on this machine, the code
location kept on this machine only and which code location (machine or shared) the user picked.
Written right away by `JsonCodeLocationSettings` (`src/Core/VizArchitect.Core/Settings/`) when the
user sets it, not on File → Save; read each time a system is opened. The path comes from
`VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`, used by both apps; Core watches
its folder while a system is open and re-reads it when the other app changes it. Tests use a file
in a temporary folder or an in-memory fake. Used by VizArchitect.App.Desktop and
VizArchitect.App.Cli.

### Machine code editor settings (`code-editor.json`)
One JSON file per user at `<app-data>/VizArchitect/code-editor.json`, never shared. Holds the code
editor the user picked on this machine (an editor ID and, for Other…, the command they typed) and
whether the "pick an editor" hint has been shown. Written right away by `JsonCodeEditorSettings`
(`src/Core/VizArchitect.Core/Settings/`) through `SafeFileWriter`; read on each Open in Editor.
The path is `VizArchitectCoreOptions.CodeEditorSettingsFilePathInUse()`: the
`CodeEditorSettingsFilePath` option if set, else `code-editor.json` beside the code location
settings file (neither app sets it, so it's the same place as
`DefaultCodeEditorSettingsFilePath()`). Tests use a temporary file, `FakeCodeEditorSettings` or
`FakeMachineSettings`. Used by VizArchitect.App.Desktop.

### Machine recent plans (`recent-plans.json`)
One JSON file per user at `<app-data>/VizArchitect/recent-plans.json`, never in a system folder.
Keyed by system file path, it holds the 10 plan files outside a plans folder that each system used
most recently on this machine. Written by `JsonRecentPlans` (`src/Core/VizArchitect.Core/Settings/`)
through `SafeFileWriter` when a plan outside the plans folder is opened, started, saved or copied;
read by both apps through `IOpenSystem.Plans`. The path is
`VizArchitectCoreOptions.RecentPlansFilePathInUse()`: the `RecentPlansFilePath` option if set, else
`recent-plans.json` beside the code location settings file. Tests use a temporary file. Used by
VizArchitect.App.Desktop and VizArchitect.App.Cli.

### The user's code
The code each build unit's code path points to, inside the system's code location: for C#, a
`.csproj` and the `.cs` files it compiles. Read only, and only when the user generates or
refreshes a build unit; never written. Read by `CSharpCodeAdapter`
(`src/Adapters/VizArchitect.CodePort.Net/`) through MSBuild and Roslyn. Its integration tests
use sample projects in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/`.
For TypeScript, a folder, `package.json` or `tsconfig.json`, the tsconfig files it points at
inside the build unit's folder, and every file they include. Read by `TypeScriptCodeAdapter`
(`src/Adapters/VizArchitect.CodePort.TypeScript/`) through the Node reader; its integration tests
use sample projects in
`tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/TestProjects/`.
Each code level also checks that its boxes' files exist (and whether a build unit's code path is a
folder), through `IDiskProbe` (`FileSystemDiskProbe`). Used by VizArchitect.App.Desktop and VizArchitect.App.Cli.

## External Systems

### .NET SDK
The .NET SDK installed on the user's machine, which `MSBuildWorkspace` finds and runs in its own
build host process to evaluate a C# project exactly as `dotnet build` does. No network calls. If
it's missing, or the project hasn't been restored, the build unit gets a "code not found" reason
instead of contents. Used by VizArchitect.App.Desktop and VizArchitect.App.Cli through
`VizArchitect.CodePort.Net`.

### Node.js
Node.js on the user's `PATH`, which `NodeReader` starts with the TypeScript reader
(`typescript-reader/reader.js` beside the app, with the TypeScript 6.x compiler bundled in) to
read a TypeScript build unit. The project's own `typescript` package is never loaded, so any
TypeScript version reads. No network calls. If Node.js is missing, or the project's packages
aren't installed, the build unit gets a "code not found" reason instead of contents. Building
the app also needs Node.js and npm, to bundle the reader. Used by VizArchitect.App.Desktop and
VizArchitect.App.Cli through `VizArchitect.CodePort.TypeScript`.

### The architect's code editor
The editor the architect picked on this machine (VS Code, Rider, Visual Studio, or another one's
command), or the OS's default app for the file. The desktop starts it as a process, with the file
and line, on Open in Editor (`ProcessCodeEditorLauncher` in
`src/Apps/VizArchitect.App.Desktop/Launching/`), and never talks to it afterwards. Not found or
not startable → an error message pointing to Edit → Code Editor…. Used by
VizArchitect.App.Desktop.

### git
The user's own git, if installed. Each app starts it (`git -C <code location> config user.email`,
then `git config --global user.email`) to name a note's author (`GitNoteAuthorFinder` in
`src/Apps/VizArchitect.App.Desktop/Launching/` and `src/Apps/VizArchitect.App.Cli/Running/`).
Read only, with a 2-second timeout; missing git or no email falls back to the login name. Used by
VizArchitect.App.Desktop and VizArchitect.App.Cli.
