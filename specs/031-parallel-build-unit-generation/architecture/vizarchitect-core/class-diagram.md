# VizArchitect.Core (with CodePort and Core.Api): class diagram

Covers actions 1–9.

```mermaid
classDiagram
  direction LR

  class IOpenSystem["«Core.Api» IOpenSystem [CHANGED]"] {
    +GenerateCode(units, progress, buildUnitsAtOnce?)
    +RefreshAllCode(progress, buildUnitsAtOnce?)
  }
  class GenerationProgressDto["«Core.Api» GenerationProgressDto [CHANGED]"] {
    +BuildUnit [NEW]
    +BuildUnitName
    +BuildUnitsDone [NEW]
    +BuildUnitTotal
    +Stage
    +MemberName
  }
  class GenerationStage["«Domain.Common» GenerationStage [CHANGED]"] {
    +Finished [NEW]
  }
  class OpenSystemApi["OpenSystemApi [CHANGED]"]
  class CodeGeneration["CodeGeneration [CHANGED]"] {
    +Run(openSystem, requested, progress, atOnce?)
    +RunAll(openSystem, progress, atOnce?)
  }
  class GenerationRun["GenerationRun [CHANGED]"] {
    +ReadAll(requested)
    +Apply(isRefreshAll)
    -OnProjectsFound(item, paths)
    -MapInOrder()
    -OwnerOfProject(path, user)
  }
  class ReadPool["ReadPool [NEW]"] {
    +ReadOf(adapterId, fullPath, progress) Task~CodeReadResult~
    +CancelAll()
    +WhenIdle()
  }
  class ICodeReads["«port» ICodeReads [NEW]"] {
    +Read(adapterId, fullPath, progress, cancel) Task~CodeReadResult~
  }
  class TaskCodeReads["TaskCodeReads [NEW]"] {
    Task.Run(adapter.Read); exception → problem
  }
  class BuildUnitProgress["BuildUnitProgress [CHANGED]"] {
    +Report(CodeReadProgress)
    +Finished()
  }
  class RunCounts["RunCounts [NEW]"] {
    +Done
    +Total
    +ReportLock
  }
  class IGenerationSettings["«port» IGenerationSettings [NEW]"] {
    +BuildUnitsAtOnce() int
  }
  class JsonGenerationSettings["JsonGenerationSettings [NEW]"]
  class VizArchitectCoreOptions["VizArchitectCoreOptions [CHANGED]"] {
    +GenerationSettingsFilePathInUse() [NEW]
  }
  class ReadMapping
  class RunPackages
  class BuildUnitNaming
  class GenerateCodeChange
  class CodeReadProgress["«CodePort» CodeReadProgress [CHANGED]"] {
    +ProjectPaths [NEW]
    +ProjectsFound(paths)$ [NEW]
  }
  class ICodeAdapter["«CodePort» ICodeAdapter [CHANGED]"] {
    +Read(path, progress, cancel)
    +ProjectOf(path)
  }
  class OpenSystem {
    +BeginGenerating()
    +EndGenerating()
  }

  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi --> CodeGeneration
  CodeGeneration --> IGenerationSettings
  JsonGenerationSettings ..|> IGenerationSettings
  JsonGenerationSettings ..> VizArchitectCoreOptions : file path
  CodeGeneration --> GenerationRun : creates per run
  CodeGeneration --> OpenSystem : begin / end, apply
  GenerationRun --> ReadPool : creates with the limit
  GenerationRun --> ReadMapping
  GenerationRun --> RunPackages
  GenerationRun --> BuildUnitNaming
  GenerationRun --> GenerateCodeChange
  GenerationRun --> BuildUnitProgress : one per read
  GenerationRun ..> ICodeAdapter : ProjectOf only
  ReadPool --> ICodeReads
  TaskCodeReads ..|> ICodeReads
  TaskCodeReads --> ICodeAdapter : Task.Run(Read)
  BuildUnitProgress --> RunCounts
  BuildUnitProgress ..> GenerationProgressDto
  BuildUnitProgress ..> CodeReadProgress
  GenerationProgressDto --> GenerationStage
```

Notes:

- `GenerationRun` no longer calls `ICodeAdapter.Read` itself; `TaskCodeReads` does, on a thread-pool
  task. `GenerationRun` still calls each adapter's `ProjectOf` (a path-only call) for matching.
- `BuildUnitProgress` passes a `ProjectsFound` report to `GenerationRun.OnProjectsFound` instead of
  the caller. It reports every other kind on to the caller under `RunCounts.ReportLock`, with the
  run's done and total counts.
- `ICodeReads` is registered in DI as `TaskCodeReads`. Core's unit tests use a fake that can finish
  reads in any order, to prove results don't depend on it.
- `ReadPool.CancelAll` cancels the run's token; `WhenIdle` ends when every read under way has
  stopped (D4).
