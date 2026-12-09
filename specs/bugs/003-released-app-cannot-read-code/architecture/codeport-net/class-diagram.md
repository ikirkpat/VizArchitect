# Class diagram: VizArchitect.CodePort.Net (and the read path into it)

```mermaid
classDiagram
  class BuildUnit {
    CodePath
    LanguageAdapterId
  }
  class CodeLocation {
    path
  }
  class GenerationRun {
    Read(WorkItem) ReadOutcome
  }
  class ICodeAdapter {
    <<interface>>
    Read(projectFilePath) CodeReadResult
  }
  class CSharpCodeAdapter {
    Read(projectFilePath) CodeReadResult
    CannotLoadFormat
  }
  class ProjectLoader {
    Load(projectFilePath) LoadedProject
    [CHANGED] any failure but cancellation → WithProblem
  }
  class LoadedProject {
    Problem
    WithProblem(problem)$
  }
  class CodeReadResult {
    Problem
    WithProblem(problem)$
  }

  BuildUnit --> CodeLocation : code path inside
  GenerationRun --> BuildUnit : reads
  GenerationRun --> ICodeAdapter : through its Language Adapter
  ICodeAdapter <|.. CSharpCodeAdapter
  CSharpCodeAdapter --> ProjectLoader
  ProjectLoader --> LoadedProject
  CSharpCodeAdapter --> CodeReadResult
```

Only `ProjectLoader.Load`'s `catch` filter changes (D2). `BuildUnit` (in a Component of a System),
`CodeLocation` and `GenerationRun` are in VizArchitect.Core and unchanged; they're shown for the
read path.

## Tests

| Project | Class | Change |
|---|---|---|
| `VizArchitect.CodePort.Net.IntegrationTests` | `ProcessEnvironmentCollection` [NEW] | Collection with `DisableParallelization = true` for tests that change the process environment |
| `VizArchitect.CodePort.Net.IntegrationTests` | `NoDotnetTests` [NEW] | `Read_NoDotnetOnPath_ReturnsCannotLoadProblem` (D4) |
| `VizArchitect.App.Cli.ReleaseTests` [NEW project] | `PublishedCliTests` [NEW] | One explicit test: `./build.sh cli`, then the published CLI reads `TestProjects/Hello` with no `codeProblem` (D3) |
