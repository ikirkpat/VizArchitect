# Option: Adapter project only

## Changes

| Layer / project | Files | What changes |
|---|---|---|
| `VizArchitect.Core` | `Generating/ICodeAdapter`, `Generating/CodeReadResult` (+ the info records), `Generating/CodeGeneration` | The port lives in Core, next to the code that uses it. |
| `src/Adapters/VizArchitect.CodePort.Net` [NEW] | `CSharpCodeAdapter`, `ProjectLoader`, `SymbolReader`, `CallFinder`, `AddCSharpCodeAdapter` | References Core (for the port) and Roslyn packages. |
| `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` [NEW] | `CSharpCodeAdapterTests` + sample projects | Reads real sample C# projects. |
| `VizArchitect.App.Desktop` | `App.axaml.cs` | Calls `AddCSharpCodeAdapter()`. |

## API contract change

None beyond the main design.

## Trade-offs

- ✅ One fewer project; the port sits next to `CodeGeneration`.
- ✅ Core still has no Roslyn dependency.
- ⚠️ The adapter references all of Core, so it can reach Core's domain types; keeping it to the
  port is a review rule, not a project boundary.
- ⚠️ Drifts from design note D1 (a separate ports-only module); outside adapters later would have
  to take Core as a dependency, and the port would need moving out then.

## Shape

```mermaid
flowchart LR
  App[VizArchitect.App.Desktop] --> Core[VizArchitect.Core<br/>Generating/ICodeAdapter]
  App -->|AddCSharpCodeAdapter| Net[VizArchitect.CodePort.Net NEW]
  Net -->|implements ICodeAdapter| Core
  Net --> Roslyn[(Roslyn + MSBuild packages)]
```

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Read(projectFilePath) Task~CodeReadResult~
  }
  class CSharpCodeAdapter
  class CodeGeneration
  ICodeAdapter <|.. CSharpCodeAdapter
  CodeGeneration --> ICodeAdapter
```

The generate flow is the same as in [port-and-adapter.md](port-and-adapter.md), with the port in
Core.
