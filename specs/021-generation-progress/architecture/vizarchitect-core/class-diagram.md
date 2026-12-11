# VizArchitect.Core (with CodePort, CodePort.Net, Core.Api, Domain.Common): class diagram

```mermaid
classDiagram
  direction LR
  class GenerationStage {
    <<enum, Domain.Common>> [NEW]
    LoadingProject
    ReadingMembers
    FindingCalls
    FindingInheritance
    ReadingMethodFlows
  }
  class CodeReadProgress {
    <<record, CodePort>> [NEW]
    Stage
    MemberName?
    MemberNumber
    MemberTotal
    StageStarted(stage, total)$
    MemberReached(stage, name, number, total)$
  }
  class ICodeAdapter {
    <<interface, CodePort>>
    Read(path, IProgress~CodeReadProgress~) [CHANGED]
  }
  class CSharpCodeAdapter {
    <<CodePort.Net>> [CHANGED]
  }
  class ReadProgress {
    <<internal, CodePort.Net>> [NEW]
    StartStage(stage, members)
    Reached(member)
    NameOf(member)$ Type.Member
  }
  class ProjectReader {
    <<CodePort.Net>> [CHANGED]
  }
  class GenerationProgressDto {
    <<record, Core.Api>> [NEW]
    BuildUnitName
    BuildUnitNumber
    BuildUnitTotal
    Stage
    MemberName?
    MemberNumber
    MemberTotal
  }
  class IOpenSystem {
    <<interface, Core.Api>>
    GenerateCode(units, progress) [CHANGED]
    RefreshAllCode(progress) [CHANGED]
  }
  class OpenSystemApi [CHANGED]
  class CodeGeneration {
    Run(openSystem, units, progress) [CHANGED]
    RunAll(openSystem, progress) [CHANGED]
  }
  class GenerationRun {
    ReadAll(requested) [CHANGED]
  }
  class BuildUnitProgress {
    <<internal>> [NEW]
    Report(CodeReadProgress)
  }

  ICodeAdapter <|.. CSharpCodeAdapter
  CSharpCodeAdapter --> ProjectReader
  ProjectReader --> ReadProgress
  ReadProgress --> CodeReadProgress
  CodeReadProgress --> GenerationStage
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> CodeGeneration
  CodeGeneration --> GenerationRun
  GenerationRun --> ICodeAdapter
  GenerationRun --> BuildUnitProgress
  BuildUnitProgress ..|> IProgress~CodeReadProgress~
  BuildUnitProgress --> GenerationProgressDto : to the app's IProgress
  GenerationProgressDto --> GenerationStage
```

- `BuildUnitProgress` is made by `GenerationRun` for each build unit it reads. It turns each
  adapter report into a `GenerationProgressDto` (adding the build unit's name, its number and the
  run's total right then) and passes it straight to the app's `IProgress`, on the reading thread.
- `ReadProgress` counts a stage's shown members up front (from the shown types), so the total is
  known when the stage starts. Finding inheritance reports only its start (it goes type by type).
- No ER diagram: generating's storage doesn't change.
