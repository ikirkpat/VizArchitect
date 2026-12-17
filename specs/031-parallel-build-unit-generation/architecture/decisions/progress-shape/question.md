# D3: What does one progress report carry now that several build units are read at once?

## Decision (2026-12-17)

Option A, [one build unit per report](per-unit-events.md).

## What this decision is solving

The loading screen must show an overall "X of Y build units done" and one line for each build unit
being read (BC4). The CLI log keeps one line per stage and per member, mixed across build units
(BC5). Today's `GenerationProgressDto` describes the single build unit being read.

| Today | Where |
|---|---|
| `GenerationProgressDto(BuildUnitName, BuildUnitNumber, BuildUnitTotal, Stage, MemberName?, MemberNumber, MemberTotal)` | `src/Core/VizArchitect.Core.Api/GenerationProgressDto.cs:16-23` |
| `BuildUnitProgress` adds name, number and the run's total to each adapter report | `src/Core/VizArchitect.Core/Generating/BuildUnitProgress.cs:36-50` |
| `IOpenSystem`: reports come in order, one at a time | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:306-308` |
| Desktop keeps only the latest report, posting at most one UI update at a time | `src/Apps/VizArchitect.App.Desktop/ViewModels/GenerationProgressViewModel.cs:47-110` |
| CLI writes one stderr line per report, under a lock | `src/Apps/VizArchitect.App.Cli/Output/ProgressLog.cs:35-77` |

## What's fixed whatever is picked

- Core still passes progress through the `IProgress<GenerationProgressDto>` the app hands to
  `GenerateCode` / `RefreshAllCode`. Core serializes the reports, so the app still gets one at a time,
  even though they come from several children.
- The counts are: **done** (build units whose read has ended, however it ended) and **total** (the
  run's build units right then; it can rise).
- CLI lines keep their shape, with `[done/total]` in place of `[number/total]`.

## The question

> "Should each report still describe one build unit (with a 'finished' report when its read ends),
> or should each report be a snapshot of the whole run?"

## Why it matters

The DTO is the Core.Api contract both apps code against
([VizArchitect.Core.Api](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md)). The CLI
log is naturally per event. The loading screen is naturally a snapshot. Whichever shape crosses the
boundary, the other app must rebuild the shape it needs.

## Options

| Option | File | Summary |
|---|---|---|
| A. One build unit per report | [per-unit-events.md](per-unit-events.md) | The DTO keeps one build unit, gains its key, the done count and a `Finished` stage. The desktop keeps a line per started, unfinished build unit. |
| B. Whole-run snapshots | [run-snapshots.md](run-snapshots.md) | Each report holds done, total and a list of the build units being read with their stage and member. The CLI logs the one that changed. |

## Recommendation

**A.** It's the smallest change to the contract and to the CLI (its lines stay one per event). The
desktop already keeps state between reports, so it can just as easily keep a small dictionary of
lines. B is better if more front ends need the whole picture, for example a future progress panel.
