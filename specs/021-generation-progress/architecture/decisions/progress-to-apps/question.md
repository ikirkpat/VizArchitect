# D2: How does generation progress get from Core to the apps?

## Decision (2026-12-11)

Option A, [progress parameter on the generate calls](progress-parameter.md).

## What this decision is solving

Both apps start a run through Core.Api and today only learn it's over when the call returns. They
now need each progress report while the run goes.

| Today | Where |
|---|---|
| `GenerateCode(buildUnits)` and `RefreshAllCode()` return a `Task`; `Changed` is raised once at the end | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:313`, `:323` |
| Core runs them on a background thread | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:440-461` |
| Other events (`Changed`, `FolderChanged`, `NotesChanged`) are posted to the opening thread | `docs/architecture/modules/VizArchitect.Core.Api.md` ("The change event…") |
| Desktop: every generate goes through `RunGeneration`, which sets `IsGenerating` | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:300` |
| CLI: `code generate` and `code refresh-all` call them through `SystemFolderRunner.Change` | `src/Apps/VizArchitect.App.Cli/Commands/CodeCommands.cs:87`, `:109` |

## What's fixed whatever is picked

- What crosses is a `GenerationProgressDto` in Core.Api: `BuildUnitName`, `BuildUnitNumber`,
  `BuildUnitTotal` (the run's total right then), `Stage` (`GenerationStage`), `MemberName?`,
  `MemberNumber`, `MemberTotal`.
- `GenerationRun` adds the build unit and run counts to each adapter report.
- Each app turns the DTO into its own words (`MapText`, `CliText`).

## The question

> "Should the app pass an `IProgress<GenerationProgressDto>` into `GenerateCode` and
> `RefreshAllCode`, or should `IOpenSystem` raise a `GenerationProgressed` event that apps
> subscribe to?"

## Why it matters

Core.Api is the only way the apps reach Core (`VizArchitect.Core.Api.md`). Code Style says writes
return nothing, and both options keep that. Both follow the conventions. The difference is who
gets the reports and on which thread.

## Options

| Option | File | Summary |
|---|---|---|
| A. Progress parameter | [progress-parameter.md](progress-parameter.md) | `GenerateCode(buildUnits, progress)`, `RefreshAllCode(progress)`; only the caller gets reports, on the thread the caller's `IProgress` picks |
| B. Event on the open system | [progress-event.md](progress-event.md) | `event EventHandler<GenerationProgressDto> GenerationProgressed`, posted to the opening thread like `Changed` |

## Recommendation

**A.** The progress belongs to one call, so passing it in keeps it scoped. There's nothing to
subscribe to or forget to remove, and each app controls threading: the desktop uses `Progress<T>`
(it posts to the UI thread), and the CLI uses a small synchronous writer so lines stay in order.
B would be better if a screen that didn't start the run needed to show its progress, but no screen
does today: the desktop shows only the runs it starts.
