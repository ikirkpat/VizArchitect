# D2 option A: progress parameter on the generate calls

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | [CHANGED] `GenerateCode(buildUnits, IProgress<GenerationProgressDto> progress)`, `RefreshAllCode(IProgress<GenerationProgressDto> progress)` |
| Core.Api | `GenerationProgressDto.cs` | [NEW] record |
| Core | `OpenSystemApi.cs` | [CHANGED] passes progress to `CodeGeneration` |
| Core | `CodeGeneration.cs`, `GenerationRun.cs` | [CHANGED] take and report progress |
| App.Fakes | `FakeOpenSystem.cs` | [CHANGED] can report scripted progress |
| Desktop | `SystemMapViewModel.cs` | [CHANGED] `RunGeneration` makes a `Progress<GenerationProgressDto>` that updates `GenerationProgressViewModel` |
| CLI | `CodeCommands.cs` | [CHANGED] passes a `ProgressLog` built from the call |

## API contract change

No HTTP endpoints. Core.Api change only:

```
GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits, IProgress<GenerationProgressDto> progress) : Task   [CHANGED]
RefreshAllCode(IProgress<GenerationProgressDto> progress) : Task                                         [CHANGED]
GenerationProgressDto(string BuildUnitName, int BuildUnitNumber, int BuildUnitTotal,
  GenerationStage Stage, string? MemberName, int MemberNumber, int MemberTotal)                          [NEW]
```

## Trade-offs

- ✅ Scoped to the run that asked; no subscription to clean up.
- ✅ Each app picks its own threading.
- ⚠️ Every caller must pass something (a test can pass a no-op).

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    GenerateCode(buildUnits, progress) [CHANGED]
    RefreshAllCode(progress) [CHANGED]
  }
  class GenerationProgressDto {
    <<record>> [NEW]
  }
  class SystemMapViewModel [CHANGED]
  class ProgressLog [NEW]
  SystemMapViewModel --> IOpenSystem : Progress~T~ on UI thread
  ProgressLog ..|> IProgress~GenerationProgressDto~
  IOpenSystem --> GenerationProgressDto
```

## Flow

```mermaid
flowchart LR
  App[App starts a run] -- "GenerateCode(units, progress)" --> Api[OpenSystemApi] --> Gen[CodeGeneration] --> Run[GenerationRun]
  Run -- "progress.Report(dto)" --> App
```
