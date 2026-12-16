# VizArchitect.App.Desktop Components

A [C4](https://c4model.com/) **Component**-level view of the VizArchitect desktop app (`src/Apps/VizArchitect.App.Desktop`, plus the `VizArchitect.Core` module it's built on, `src/Core/VizArchitect.Core`), a desktop app each user runs on their own machine — one level deeper than the
[service-level view](../../service-level-diagram.md), which treats it as a single box.
This directory decomposes that box into the internal building blocks that collaborate inside it,
and how they're wired together.

This view covers the desktop app's own code and shows `VizArchitect.Core` as the boxes the app
calls. How Core is laid out inside, and the rules for changing it, are in the
[VizArchitect.Core module doc](../../modules/VizArchitect.Core.md). For the general code rules,
see [docs/conventions](../../../conventions/README.md); the design this code was built from is in
[specs/001-initialize-system-components](../../../../specs/001-initialize-system-components/architecture/system-architecture.md),
and the code wins where the two differ.

## Contents

- [Component Diagram](component-diagram.md) — the component/dependency diagram, plus a concrete
  request traced end-to-end through every layer. Start here.
- [Components](components.md) — reference detail for every component: what it is, what it's
  responsible for, and how it connects to its neighbors.
- [Conventions](conventions.md) — how the service's interface is designed, how its code is
  organized, and the design patterns it uses.
- [Authorization](authorization.md) — how callers are understood in terms of what they may
  access, where and how authorization checks are made, how failures are reported, and how
  it's tested.
- [Open Questions](open-questions.md) — gaps in error handling, small drifts from the code style
  conventions, and layering points worth confirming with the team.

## At a Glance

The app is MVVM (Model–View–ViewModel) on Avalonia, organized in technical-layer folders. Views
are Avalonia XAML windows and controls that only bind to view models. View models hold the screen
state and commands, and call `VizArchitect.Core.Api` (`ISystemSessions`, `IOpenSystem`) for every product rule and every file read or
write. They never touch a window directly: they ask the user things through `IDialogService`, so
they can be tested without a screen. The app also opens a box's code in the architect's code
editor (`Launching/`). `App.axaml.cs` wires everything together by hand.

| Layer folder | Holds |
|---|---|
| `Program.cs`, `App.axaml(.cs)` | Startup: makes a `ServiceCollection`, calls `AddVizArchitectCore`, takes `ISystemSessions` from it, and builds the app session and the primary main window by hand; the primary window then shows a main window (with its own dialog and toast services) for each window the session opens. |
| `Views/` | Avalonia windows and controls (`.axaml` plus code-behind). |
| `Text/` | The static text classes (`WindowText`, `MapText`, `DialogText`), used by both views and view models. |
| `Map/` | The map drawing: `MapCanvas` draws the current level's boxes and handles pan, zoom, dragging, double-click and right-click menus; `LevelScreenState` keeps one level's `MapViewport` (zoom and pan) and `BoxPlacements` (box positions); `GroupLayout` places boxes group by group in columns or rows. |
| `ViewModels/` | Screen state and commands (CommunityToolkit.Mvvm): the app session shared by every window, each window, its tabs, the map, each dialog, and the unsaved-work guard. |
| `Launching/` | `ICodeEditorLauncher` and `ProcessCodeEditorLauncher`, which open a file at a line in the code editor picked on this machine (`KnownCodeEditors`) or the OS default app. |
| `Dialogs/` | `IDialogService` and its real Avalonia implementation (folder pickers, message boxes, the app's dialogs). |
| `VizArchitect.Core.Api` (separate module) | The interfaces and DTOs the app calls: `ISystemSessions`, `IOpenSystem`, `SystemDto` and the rest. |
| `VizArchitect.CodePort` (separate module) | The language-neutral port Core reads code through: `ICodeAdapter` and the read result records. |
| `VizArchitect.CodePort.Net` (separate module) | The C# adapter (Roslyn, MSBuild). The app references it only to call `AddCSharpCodeAdapter`. |
| `VizArchitect.CodePort.TypeScript` (separate module) | The TypeScript adapter (a Node.js reader with its own bundled TypeScript compiler). The app references it only to call `AddTypeScriptCodeAdapter`. |
| `VizArchitect.Domain.Common` (separate module) | The value types and errors shared across the boundary: `ItemId`, `CodePath`, `CodeLocationSource`, `DomainRuleException`, `SystemFolderException`. |
| `VizArchitect.Core` (separate module) | Implements Core.Api: systems, components, build units, domain rules, unsaved changes, and reading and writing the system folder and the machine settings file. The app references it only to call `AddVizArchitectCore`. |
