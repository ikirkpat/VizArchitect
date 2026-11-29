# Services

Every deployable or independently-run project in the repo, what it does, and how it ships. See
[Service-Level Diagram](service-level-diagram.md) for how these connect to each other.

## Deployed Services

| Service | Purpose | Tech Stack | Source | Deployment |
|---|---|---|---|---|
| **VizArchitect.App.Desktop** | Desktop app for creating, opening, editing and saving systems, the external systems they talk to, their components and the components' build units, and for reading a build unit's C# code into a map of its namespaces or folders, files, types and members | .NET 10, Avalonia 12, CommunityToolkit.Mvvm, MSAGL, Roslyn (through VizArchitect.CodePort.Net) | `src/Apps/VizArchitect.App.Desktop` | Desktop app each user runs on their own machine; no packaging or CI yet (run from source with `dotnet run`) |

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
| VizArchitect.App.Desktop.Tests | Unit tests for the desktop app's view models and box layout, plus the fakes of the Core.Api interfaces; no CI pipeline yet | `tests/Apps/VizArchitect.App.Desktop.Tests` |
| VizArchitect.App.Desktop.UiTests | Headless Avalonia UI tests of the desktop app, against the Core.Api fakes; no CI pipeline yet | `tests/Apps/VizArchitect.App.Desktop.UiTests` |
| VizArchitect.CodePort.Net.IntegrationTests | Integration tests of the C# adapter, reading sample C# projects from disk with the .NET SDK; no CI pipeline yet | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |

## Shared Libraries

Referenced by the services above and not independently deployed.

| Library | Purpose | Referenced By |
|---|---|---|
| `VizArchitect.CodePort` | The language-neutral port Core reads code through: `ICodeAdapter` and the records a read hands back (`CodeReadResult`, `CodeNodeInfo`, `CodeLinkInfo`, `CodeTargetInfo`, `CodePackageInfo`, `CodeLinkKind`) | VizArchitect.Core, VizArchitect.CodePort.Net |
| `VizArchitect.CodePort.Net` | The C# language adapter: reads a `.csproj` with `MSBuildWorkspace` and Roslyn into public nodes, calls, inheritance, project references and touched package nodes; registered with `AddCSharpCodeAdapter` | VizArchitect.App.Desktop (for `AddCSharpCodeAdapter` only), VizArchitect.CodePort.Net.IntegrationTests |
| `VizArchitect.Core` | Product logic shared by every front end: systems, their external systems, components, build units and the links between them, generating build units' code through language adapters and working out each code level of the map, the built-in integration catalog, unsaved changes, system folder and code location storage; implements `VizArchitect.Core.Api` and registers itself with `AddVizArchitectCore` | VizArchitect.App.Desktop (for `AddVizArchitectCore` only), VizArchitect.Core.Tests, VizArchitect.Core.IntegrationTests |
| `VizArchitect.Core.Api` | The contract front ends use to work with Core: `ISystemSessions`, `IOpenSystem` and their DTOs | VizArchitect.Core, VizArchitect.App.Desktop, VizArchitect.App.Desktop.Tests, VizArchitect.App.Desktop.UiTests |
| `VizArchitect.Domain.Common` | The value types and errors shared across the app–Core boundary: `ItemId`, `CodePath`, `CodeKey`, `CodeLocationSource`, `CodeGrouping`, `CodeNodeKind`, `CodeOwnership`, `ItemKind`, `IntegrationIcon`, `DomainRuleException`, `SystemFolderException` | VizArchitect.Core, VizArchitect.Core.Api, VizArchitect.CodePort, VizArchitect.App.Desktop |
