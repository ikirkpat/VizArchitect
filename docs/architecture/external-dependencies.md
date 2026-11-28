# External Dependencies

Data stores and outside systems the platform depends on. See
[Service-Level Diagram](service-level-diagram.md) for how services connect to these.

## Data Stores

### System folder
A folder the user picks, holding one system: `system.json` at the root (format version, ID, name,
description, optional shared code location as a relative path, last refreshed time, and the "calls
out to" links that start at the system, each by its source point, target system ID, target point
and pattern IDs), one
`components/<component-id>.json` per component, recording its owner's ID, and one
`build-units/<component-id>.<build-unit-id>.json` per build unit, recording its owner component's
ID, its code path relative to the code location, and the links that start at it (each by its
source point, target build unit, target point and pattern IDs), and one
`external-systems/<id>.json` per external system, recording its owner system's ID and the links
that start at it, in the same shape as the system's links. `system.json`'s format version is 4;
folders written as version 1, 2 or 3 still open. All files are indented JSON. Written by `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/`) only on File →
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

## External Systems

None. VizArchitect.App.Desktop makes no network calls and talks to no outside system.
