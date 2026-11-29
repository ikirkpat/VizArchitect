# External Dependencies

Data stores and outside systems the platform depends on. See
[Service-Level Diagram](service-level-diagram.md) for how services connect to these.

## Data Stores

### System folder
A folder the user picks, holding one system: `system.json` at the root (format version, ID, name,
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
namespace and folder parents), and the "calls", "inherits" and "implements" links that start in it,
one `external-packages/<name>@<version>.json` per external package, recording its name, version,
whether it's a platform library, and only the namespaces, types and members the system's code
touches, and one
`external-systems/<id>.json` per external system, recording its owner system's ID and the links
that start at it, in the same shape as the system's links. `system.json`'s format version is 5;
folders written as version 1 to 4 still open, with no generated code. All files are indented JSON. Written by `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/`) only on File →
Save, and only the files the unsaved changes touch, each through a temporary file and a move.
Read when the system is opened. It's local disk in every environment; integration and headless UI
tests use a temporary folder instead. People share it outside the app (git, a file share, a zip).
Used by VizArchitect.App.Desktop.

### Machine code location settings (`code-locations.json`)
One JSON file per user at `<app-data>/VizArchitect/code-locations.json` (the OS's application data
folder), never shared. Holds, for each system folder's full path on this machine, the code
location kept on this machine only and which code location (machine or shared) the user picked.
Written right away by `JsonCodeLocationSettings` (`src/Core/VizArchitect.Core/Settings/`) when the
user sets it, not on File → Save; read each time a system is opened. The path is built in
`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`; tests use a file in a temporary folder or an
in-memory fake. Used by VizArchitect.App.Desktop.

### The user's code
The code each build unit's code path points to, inside the system's code location: for C#, a
`.csproj` and the `.cs` files it compiles. Read only, and only when the user generates or
refreshes a build unit; never written. Read by `CSharpCodeAdapter`
(`src/Adapters/VizArchitect.CodePort.Net/`) through MSBuild and Roslyn. Its integration tests
use sample projects in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/`.
Used by VizArchitect.App.Desktop.

## External Systems

### .NET SDK
The .NET SDK installed on the user's machine, which `MSBuildWorkspace` finds and runs in its own
build host process to evaluate a C# project exactly as `dotnet build` does. No network calls. If
it's missing, or the project hasn't been restored, the build unit gets a "code not found" reason
instead of contents. Used by VizArchitect.App.Desktop through `VizArchitect.CodePort.Net`.
