# Architecture doc changes

No new service, module or test suite. Changed docs, per file:

## `docs/architecture/services.md`

- **VizArchitect.App.Cli**, Purpose: after "… `code generate` / `refresh-all`" wording, add:
  "`code generate` and `code refresh-all` write a progress log to standard error (a line for each
  stage of each build unit and each member read, with build unit and member counts), leaving the
  one answer on standard output unchanged;"
- **VizArchitect.App.Desktop**, Purpose: after "reading a build unit's C# code into a map…", add:
  "showing what's being read while code generates (the build unit and its count in the run, the
  stage, and the member and its count) on the loading screen;"
- **Shared Libraries**:
  - `VizArchitect.CodePort`: add `CodeReadProgress` to the records, and "`Read` takes an
    `IProgress<CodeReadProgress>` it reports each stage and member to".
  - `VizArchitect.CodePort.Net`: add "reports progress while it reads: Loading project, then each
    stage with its member count and each member as `Type.Member`".
  - `VizArchitect.Core`: in "generating build units' code through language adapters", add "passing
    their progress on to the caller with the build unit and the run's counts".
  - `VizArchitect.Core.Api`: add "`GenerationProgressDto`, and the `IProgress` that
    `GenerateCode` and `RefreshAllCode` report it to".
  - `VizArchitect.Domain.Common`: add `GenerationStage` to the list.

## `docs/architecture/service-level-diagram.md`

No change: no new store, process or connection.

## `docs/architecture/modules/VizArchitect.CodePort.md`

- **Project layout**: add `CodeReadProgress.cs` to the read records.
- **The ports only read and describe; Core decides**: the signature becomes
  `Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress);` and
  add: "While it reads, an adapter reports its progress: each `GenerationStage` as it starts it,
  with how many members it goes through (0 for a stage that doesn't go member by member), and each
  member as it reaches it, named `Type.Member`. It reports on the thread it reads on, in order."
- **Testing**: `FakeCodeAdapter` can report scripted progress.

## `docs/architecture/modules/VizArchitect.CodePort.Net.md`

- **Project layout → Reading**: add `ReadProgress` (counts a stage's members up front, names a
  member `Type.Member`, and reports through the `IProgress` passed to `Read`).
- New section **Progress follows the stages**: "`CSharpCodeAdapter` reports Loading project before
  it loads; `ProjectReader` then reports Reading members, Finding calls, Finding inheritance (start
  only, since it goes type by type) and Reading method flows, each with its member total, and
  each member as it reaches it."
- **Testing**: `CSharpCodeAdapterTests` checks the reports for a sample project.

## `docs/architecture/modules/VizArchitect.Core.md`

- **`Generating/`**: add "`GenerationRun` hands each adapter a `BuildUnitProgress`, which adds the
  build unit's name, its number and the run's total right then (read, plus the one being read,
  plus queued; it rises when a build unit is added), and passes every report straight to the
  caller's `IProgress<GenerationProgressDto>`."

## `docs/architecture/modules/VizArchitect.Core.Api.md`

- DTO list: add `GenerationProgressDto`.
- After the threading paragraph, add: "`GenerateCode` and `RefreshAllCode` take an
  `IProgress<GenerationProgressDto>` and report every stage start and every member to it on the
  run's background thread, in order. The caller's `IProgress` decides the thread it's handled on."

## `docs/architecture/modules/VizArchitect.Domain.Common.md`

- Add `GenerationStage` (the stages of reading a build unit, shared by the port and Core.Api).

## `docs/architecture/components/vizarchitect-app-cli/conventions.md`

- **Interface Design**, first paragraph, add: "A command may also write a progress log to standard
  error while it runs (`code generate`, `code refresh-all`); standard output still holds only the
  one answer."
- **Design Patterns → Output**: add "**Logs go through `CommandCall.Log`.** `ProgressLog` writes one
  line per report to it straight away, under a lock, so lines stay in order; words come from
  `CliText`."

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- Add `ProgressLog` (Output): writes generation progress lines to standard error.
- `CommandCall` (Running): now carries `Log`, the standard error writer.

## `docs/architecture/components/vizarchitect-app-desktop/conventions.md`

- **Slow reads in the background**: after "Code generation keeps its own busy overlay
  (`IsGenerating`)", add ", which shows `GenerationProgressViewModel`: it keeps only the latest
  report from Core and posts at most one update at a time to the UI thread."

## `docs/architecture/components/vizarchitect-app-desktop/components.md`

- Add `GenerationProgressViewModel` (ViewModels): the loading screen's build unit, stage and
  member lines, fed by Core's progress reports.
