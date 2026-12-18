# Option A: One build unit per report

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `GenerationStage.cs` | `[CHANGED]` adds `Finished` (the build unit's read has ended, however it ended) |
| Core.Api | `GenerationProgressDto.cs` | `[CHANGED]` `BuildUnit` (`BuildUnitRef`) added; `BuildUnitNumber` → `BuildUnitsDone` |
| Core | `Generating/BuildUnitProgress.cs` | `[CHANGED]` takes the run's done and total counts; reports `Finished`; serializes reports under the run's lock |
| Desktop | `ViewModels/GenerationProgressViewModel.cs` | `[CHANGED]` keeps a line per build unit (by `BuildUnit`) from its first report until `Finished`; overall "X of Y build units done" |
| Desktop | `ViewModels/BuildUnitProgressLineViewModel.cs` | `[NEW]` one line: name, stage, member and its count |
| Desktop | `Views/SystemMapView.axaml`, `MapText.cs` | `[CHANGED]` the overall line and a list of build unit lines |
| CLI | `Output/ProgressLog.cs`, `CliText.cs` | `[CHANGED]` `[done/total]`; a `Finished` report writes no line |

## API contract change

```text
GenerationProgressDto [CHANGED]
  BuildUnit: BuildUnitRef            [NEW]
  BuildUnitName: string
  BuildUnitsDone: int                [NEW, replaces BuildUnitNumber]
  BuildUnitTotal: int
  Stage: GenerationStage             (+ Finished)
  MemberName: string?
  MemberNumber: int
  MemberTotal: int
```

## Trade-offs

- ✅ Small change to the contract; the CLI barely changes.
- ✅ Each report is still cheap to make (no list copied per member).
- ⚠️ The desktop must keep its lines in step with `Finished` reports. A missed one would leave a
  line up until the run ends, but the run's end clears everything anyway.

## Class diagram

```mermaid
classDiagram
  class GenerationProgressDto["GenerationProgressDto [CHANGED]"] {
    +BuildUnit
    +BuildUnitsDone
    +BuildUnitTotal
    +Stage
    +MemberName
  }
  class GenerationProgressViewModel["GenerationProgressViewModel [CHANGED]"] {
    +OverallText
    +Lines
    +Report(dto)
  }
  class BuildUnitProgressLineViewModel["BuildUnitProgressLineViewModel [NEW]"]
  class ProgressLog["ProgressLog [CHANGED]"]
  GenerationProgressViewModel *-- BuildUnitProgressLineViewModel
  GenerationProgressViewModel ..> GenerationProgressDto
  ProgressLog ..> GenerationProgressDto
```

## Flow: showing progress (breakdown 6, 7)

```mermaid
flowchart LR
  subgraph Core
    BUP["BuildUnitProgress (per read)"] --> Lock["run's report lock"]
  end
  subgraph Desktop
    VM["GenerationProgressViewModel\nlines by BuildUnit"] --> Screen["loading screen"]
  end
  subgraph Cli
    PL["ProgressLog"] --> Err["stderr line [done/total]"]
  end
  Lock -. "dto" .-> VM
  Lock -. "dto" .-> PL
```
