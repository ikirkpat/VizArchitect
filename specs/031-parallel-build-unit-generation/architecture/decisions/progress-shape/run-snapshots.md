# Option B: Whole-run snapshots

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `GenerationProgressDto.cs` | `[CHANGED]` becomes `BuildUnitsDone`, `BuildUnitTotal`, `Reading: IReadOnlyList<BuildUnitReadingDto>`, `Changed: BuildUnitRef` |
| Core.Api | `BuildUnitReadingDto.cs` | `[NEW]` `BuildUnit`, `BuildUnitName`, `Stage`, `MemberName?`, `MemberNumber`, `MemberTotal` |
| Core | `Generating/RunProgress.cs` | `[NEW]` holds every read's latest state; builds a snapshot per report |
| Desktop | `GenerationProgressViewModel.cs`, view | `[CHANGED]` shows the latest snapshot as it is |
| CLI | `Output/ProgressLog.cs` | `[CHANGED]` logs the `Changed` build unit's entry of each snapshot |

## API contract change

```text
GenerationProgressDto [CHANGED]
  BuildUnitsDone: int
  BuildUnitTotal: int
  Reading: BuildUnitReadingDto[]     [NEW]
  Changed: BuildUnitRef              [NEW]
BuildUnitReadingDto [NEW]
  BuildUnit: BuildUnitRef, BuildUnitName: string, Stage: GenerationStage,
  MemberName: string?, MemberNumber: int, MemberTotal: int
```

## Trade-offs

- ✅ The desktop shows exactly what it's given; no state of its own.
- ⚠️ Every member report copies a list (up to the limit long). A Refresh All of MiRead sends tens of
  thousands of reports.
- ⚠️ The CLI has to dig the one changed entry back out of each snapshot.
- ⚠️ A bigger contract change.

## Class diagram

```mermaid
classDiagram
  class GenerationProgressDto["GenerationProgressDto [CHANGED]"] {
    +BuildUnitsDone
    +BuildUnitTotal
    +Reading
    +Changed
  }
  class BuildUnitReadingDto["BuildUnitReadingDto [NEW]"]
  class RunProgress["RunProgress [NEW]"]
  GenerationProgressDto *-- BuildUnitReadingDto
  RunProgress ..> GenerationProgressDto
```

## Flow: showing progress (breakdown 6, 7)

```mermaid
flowchart LR
  RP["RunProgress: update + snapshot"] -. "snapshot" .-> VM["Desktop: show snapshot"]
  RP -. "snapshot" .-> PL["CLI: log Changed entry"]
```
