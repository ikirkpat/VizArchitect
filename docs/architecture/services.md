# Services

Every deployable or independently-run project in the repo, what it does, and how it ships. See
[Service-Level Diagram](service-level-diagram.md) for how these connect to each other.

## Deployed Services

| Service | Purpose | Tech Stack | Source | Deployment |
|---|---|---|---|---|
| **VizArchitect.App.Cli** | Command-line app for AI agents (or people) to look at and change a system in a system folder, one command per run, answering in JSON or text; takes turns editing with the desktop app through the system's edit lock, holding it for a session an agent starts and ends; ships its reference docs (a man page it can print or install, a command reference, an answers and failures reference, and how-to guides) in a `docs/` folder beside the executable; `map show` gives each box's file and line; runs any command under a plan (`--plan`, or `VIZARCHITECT_PLAN`; `--no-plan` to skip it), naming the plan as `planId` at the root of every answer and giving every item a `planStatus`; starts, edits and deletes plans with `system edit`, shows them with `system show`, reverts a plan's changes with each group's `revert`, and plans code items and packages with `code add/edit/move/remove` and `package add/edit/remove`; shows a method flow with `flow show` and plans changes to it with `flow add/edit/move/remove/revert` | .NET 10, System.CommandLine, Roslyn (through VizArchitect.CodePort.Net) | `src/Apps/VizArchitect.App.Cli` | Run on the user's own machine from source with `dotnet run`; no packaging or CI yet; `docs/cli/` is copied to `docs/` beside the executable on build |
| **VizArchitect.App.Desktop** | Desktop app for creating, opening, editing and saving systems, the external systems they talk to, their components and the components' build units, and for reading a build unit's C# code into a map of its namespaces or folders, files, types and members, scoping into a method, property with code or operator to see its method flow (its member uses in order, decisions, loops, try blocks, exits and inner functions, expanding down to external members, starting with only its own steps open, with copies highlighted on select, class boxes that open their type, and editable in a plan), opening a box's code in the architect's code editor (Open in Editor, Ctrl+G; Edit → Code Editor…), moving back and forward between the levels visited (Back with a list of past places, Forward; Alt+Left, Alt+Right and the mouse's back and forward buttons), read-only (with a banner) while another app holds the system's edit lock, reloading what other apps save; opens the system file it's started with (its first argument), as an "open with" does, or, given a `.vap` plan file, opens that plan's system with the plan open; starts, opens, edits and deletes plans (Plan menu), showing the system as planned with each change colored green, red or yellow, a collapsible change list to jump from, a palette to add items, and a details panel for planned code items | .NET 10, Avalonia 12, CommunityToolkit.Mvvm, Roslyn (through VizArchitect.CodePort.Net) | `src/Apps/VizArchitect.App.Desktop` | Desktop app each user runs on their own machine; no packaging or CI yet (run from source with `dotnet run`) |

## Manually-Run CLI Tools

Not wired into CI/CD. Treat them as first-class participants when reasoning about data flow or
access.

| Tool | Purpose | Tech Stack | Source |
|---|---|---|---|

## Dev/CI-Only Tooling

Never deployed; these exist only to support local development or CI.

| Project | Purpose | Source |
|---|---|---|
| VizArchitect.Core.Tests | Unit tests for VizArchitect.Core, plus the shared Core fakes; no CI pipeline yet | `tests/Core/VizArchitect.Core.Tests` |
| VizArchitect.Core.IntegrationTests | Integration tests of Core's JSON store and settings against real temporary files; no CI pipeline yet | `tests/Core/VizArchitect.Core.IntegrationTests` |
| VizArchitect.App.Desktop.Tests | Unit tests for the desktop app's view models and box layout, using the Core.Api fakes from VizArchitect.App.Fakes; no CI pipeline yet | `tests/Apps/VizArchitect.App.Desktop.Tests` |
| VizArchitect.App.Fakes | The Core.Api fakes (`FakeSystemSessions`, `FakeOpenSystem`, `FakeMachineSettings`) shared by the app test projects; no CI pipeline yet | `tests/Apps/VizArchitect.App.Fakes` |
| VizArchitect.App.Cli.Tests | Unit tests for the command-line app's commands and output, against the Core.Api fakes; no CI pipeline yet | `tests/Apps/VizArchitect.App.Cli.Tests` |
| VizArchitect.App.Desktop.UiTests | Headless Avalonia UI tests of the desktop app, against the Core.Api fakes; no CI pipeline yet | `tests/Apps/VizArchitect.App.Desktop.UiTests` |
| VizArchitect.Core.PerformanceTests | Times Core's slow map actions against a copy of `sample_systems/MiRead`, failing over the targets, which are for release builds; explicit tests, run only on demand (`-c Release -- xUnit.Explicit=only`); no CI pipeline yet | `tests/Core/VizArchitect.Core.PerformanceTests` |
| VizArchitect.CodePort.Net.IntegrationTests | Integration tests of the C# adapter, reading sample C# projects from disk with the .NET SDK; no CI pipeline yet | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |

## Shared Libraries

Referenced by the services above and not independently deployed.

| Library | Purpose | Referenced By |
|---|---|---|
| `VizArchitect.CodePort` | The language-neutral port Core reads code through: `ICodeAdapter` and the records a read hands back (`CodeReadResult`, `CodeNodeInfo`, `CodeLinkInfo`, `CodeTargetInfo`, `CodePackageInfo`, `CodeLinkKind`, `CodeSpotInfo`, `CodeFlowInfo`, `CodeStepInfo`, `CodeBranchInfo`); and `ICodePlanningHelp`, a language's planning help (kinds, their labels and detail fields, and planned code keys), with `CodePlanningInfo`, `CodeKindHelp`, `CodeDetailField` | VizArchitect.Core, VizArchitect.CodePort.Net |
| `VizArchitect.CodePort.Net` | The C# language adapter: reads a `.csproj` with `MSBuildWorkspace` and Roslyn into public nodes (with each type's and member's file and line), calls, inheritance, project references and touched package nodes, and each shown method's flow (member uses in order, decisions, loops, try blocks, exits, inner functions, with private helpers walked in line); registered with `AddCSharpCodeAdapter`; and `CSharpPlanningHelp` (C# kinds and details, and doc-comment-ID keys for planned items), registered by the same `AddCSharpCodeAdapter` | VizArchitect.App.Desktop (for `AddCSharpCodeAdapter` only), VizArchitect.App.Cli (for `AddCSharpCodeAdapter` only), VizArchitect.CodePort.Net.IntegrationTests |
| `VizArchitect.Core` | Product logic shared by every front end: systems, their external systems, components, build units and the links between them, generating build units' code through language adapters and working out each code level of the map, where each type and member is written, each box's place on disk (`CodeSpotFinder`, `IDiskProbe`), and this machine's code editor pick, method flows (saved on their member's code node, built into a tree by `Flows/MethodFlowBuilder`, planned per step with `FlowStepEntry`, adding and removing "calls" link entries as uses come and go), the built-in integration catalog, unsaved changes, system folder and code location storage, the system's edit lock (with a heartbeat and edit sessions), and watching the system folder; plans, kept as item overlays on the actual state (`Planning/`: `Plan`, `PlanEntry`, `PlanEditor`, `OverlayMerge`, `PlannedSystem`) and saved as `plans/<id>.vap` (each naming its system file), with the open plan as a mode of the open system, plan statuses and flags, and language planning help through `ICodePlanningHelp`; implements `VizArchitect.Core.Api` and registers itself with `AddVizArchitectCore` | VizArchitect.App.Desktop (for `AddVizArchitectCore` only), VizArchitect.App.Cli (for `AddVizArchitectCore` only), VizArchitect.Core.Tests, VizArchitect.Core.IntegrationTests |
| `VizArchitect.Core.Api` | The contract front ends use to work with Core: `ISystemSessions`, `IOpenSystem`, `IMachineSettings` and their DTOs, and `SystemFileFormat` (the system file's `.vas` extension) | VizArchitect.Core, VizArchitect.App.Desktop, VizArchitect.App.Desktop.Tests, VizArchitect.App.Desktop.UiTests, VizArchitect.App.Cli, VizArchitect.App.Fakes, VizArchitect.App.Cli.Tests |
| `VizArchitect.Domain.Common` | The value types and errors shared across the app–Core boundary: `ItemId`, `CodePath`, `CodeKey`, `CodeLocationSource`, `CodeGrouping`, `CodeNodeKind`, `FlowNodeKind`, `CodeOwnership`, `ItemKind`, `IntegrationIcon`, `PlanStatus`, `DomainRuleException`, `EditLockedException`, `SystemFolderException` | VizArchitect.Core, VizArchitect.Core.Api, VizArchitect.CodePort, VizArchitect.App.Desktop, VizArchitect.App.Cli |
