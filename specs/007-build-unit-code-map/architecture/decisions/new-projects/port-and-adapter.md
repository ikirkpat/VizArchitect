# Option: Port + adapter projects

## Changes

| Layer / project | Files | What changes |
|---|---|---|
| `src/Core/VizArchitect.CodePort` [NEW] | `ICodeAdapter`, `CodeReadResult`, `CodeNodeInfo`, `CodeLinkInfo`, `CodePackageInfo`, `CodeNodeShape`, `CodeLinkKind` | The language-neutral port. References `VizArchitect.Domain.Common` only. |
| `src/Adapters/VizArchitect.CodePort.Net` [NEW] | `CSharpCodeAdapter`, `ProjectLoader`, `SymbolReader`, `CallFinder`, `ServiceCollectionExtensions.AddCSharpCodeAdapter` | Reads a `.csproj` with Roslyn; references CodePort and Roslyn packages. |
| `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` [NEW] | `CSharpCodeAdapterTests` + sample projects under `TestProjects/` | Reads real sample C# projects from disk. |
| `VizArchitect.Core` | `Generating/CodeGeneration`, `Editing/Changes/GenerateCodeChange` | References CodePort; gets every `ICodeAdapter` from DI. |
| `VizArchitect.App.Desktop` | `App.axaml.cs` | References CodePort.Net only to call `AddCSharpCodeAdapter()` at startup. |
| `VizArchitect.sln`, `Directory.Packages.props` | | Three projects; Roslyn packages. |

## API contract change

None beyond the main design (`IOpenSystem.GenerateCode`, `LanguageAdapters`, …).

## Trade-offs

- ✅ Matches design notes D1, D2 and D4.1 exactly; Core stays free of Roslyn and MSBuild.
- ✅ A later TypeScript adapter is one more `VizArchitect.CodePort.TypeScript` project; nothing in
  Core changes.
- ✅ Core's unit tests use a fake `ICodeAdapter`; only the adapter's own tests touch real C#.
- ⚠️ Three new projects to set up and document (two module docs, one test suite doc).
- ⚠️ CodePort is a public contract; for now it can change freely (design note D1.3).

## Shape

```mermaid
flowchart LR
  App[VizArchitect.App.Desktop] -->|AddVizArchitectCore| Core[VizArchitect.Core]
  App -->|AddCSharpCodeAdapter| Net[VizArchitect.CodePort.Net NEW]
  Core -->|ICodeAdapter| Port[VizArchitect.CodePort NEW]
  Net -.->|implements| Port
  Net --> Roslyn[(Roslyn + MSBuild packages)]
  Port --> Common[VizArchitect.Domain.Common]
  Tests[CodePort.Net.IntegrationTests NEW] --> Net
```

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Id: ItemId
    Name: string
    Read(projectFilePath) Task~CodeReadResult~
  }
  class CSharpCodeAdapter
  class CodeGeneration
  ICodeAdapter <|.. CSharpCodeAdapter
  CodeGeneration --> ICodeAdapter
```

Flow (generate one build unit):

```mermaid
flowchart LR
  VM[Code level / component level VM] --> Api[IOpenSystem.GenerateCode]
  Api --> Gen[Core CodeGeneration]
  Gen -->|Read path| Port[ICodeAdapter]
  Port -.-> Net[CSharpCodeAdapter: Roslyn]
  Net --> Disk[(.csproj and .cs files)]
  Gen --> Apply[OpenSystem.Apply GenerateCodeChange]
```
