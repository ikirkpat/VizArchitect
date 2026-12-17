# VizArchitect.Core (with CodePort and Core.Api): class diagram

Covers actions 1–9. The child side (`ReadWorker` and what starts it) waits on D1. It's shown here only
as the port `ICodeReads`, which every option implements.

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
    +StopAll()
  }
  class ICodeReads["«port» ICodeReads [NEW]"] {
    +Read(adapterId, fullPath, progress, cancel) Task~CodeReadResult~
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
  class ICodeAdapter["«CodePort» ICodeAdapter"] {
    +Read(path, progress)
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
  BuildUnitProgress --> RunCounts
  BuildUnitProgress ..> GenerationProgressDto
  BuildUnitProgress ..> CodeReadProgress
  GenerationProgressDto --> GenerationStage
```

Notes:

- `GenerationRun` no longer calls `ICodeAdapter.Read`. It still uses each adapter's `ProjectOf`
  (a path-only call) in the parent, for matching.
- `BuildUnitProgress` passes a `ProjectsFound` report to `GenerationRun.OnProjectsFound` instead of
  the caller. It reports every other kind on to the caller under `RunCounts.ReportLock`, with the
  run's done and total counts.
- `ICodeReads` is registered in DI. Its production implementation (which program it starts) is D1.
  Core's unit tests use an in-memory fake that runs the fake adapters and can finish reads in any
  order.
