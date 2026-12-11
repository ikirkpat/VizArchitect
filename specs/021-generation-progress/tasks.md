# Tasks: show progress while code is generated

**Focused tests:** `dotnet test <project> --filter "FullyQualifiedName~<Class>"`
**Full suite:** `dotnet test VizArchitect.sln`

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Phase 1: Foundational

Goal: the shared types and signatures every action needs. No behavior changes; the existing suites
must still pass.

- [x] T001 Add `GenerationStage` enum in `src/Core/VizArchitect.Domain.Common/GenerationStage.cs`, `CodeReadProgress` record in `src/Core/VizArchitect.CodePort/CodeReadProgress.cs`, `GenerationProgressDto` in `src/Core/VizArchitect.Core.Api/GenerationProgressDto.cs`; add the `IProgress` parameter to `ICodeAdapter.Read`, `IOpenSystem.GenerateCode`/`RefreshAllCode`, `CodeGeneration.Run`/`RunAll`, `GenerationRun`, and every implementation, fake (`FakeCodeAdapter`, `FakeOpenSystem`) and caller; add list-backed `RecordingProgress<T>` test helpers in `tests/Core/VizArchitect.Core.Tests/Fakes/`, `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/`, `tests/Apps/VizArchitect.App.Fakes/`; then run the full suite

## Phase 2: A2 Reporting progress (C# adapter)

Goal: while it reads a project, the C# adapter reports Loading project, then each stage with its
member total, then each member as `Type.Member`. Test on its own: read the `Calls` sample and check
the reports.

- [x] T002 [A2] RED (integration suite): in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs` add `Read_Calls_ReportsEachStageInOrder`, `Read_Calls_ReportsEachMemberAsTypeAndName` and `Read_Calls_FindingInheritanceReportsNoMembers`; they fail today because the adapter reports nothing
- [x] T003 [A2] GREEN: add `ReadProgress` in `src/Adapters/VizArchitect.CodePort.Net/ReadProgress.cs`, `SymbolReader.ShownMembersOf`, `NodeNames.ProgressNameOf`; report Loading project in `CSharpCodeAdapter.Read`, and each stage and member from `ProjectReader`, `SymbolReader`, `CallFinder` and `FlowReader`
- [x] T004 [A2] REFACTOR: the three member loops now share `SymbolReader.ShownMembersOf`; no further cleanup needed

## Phase 3: A1 + A2 Starting a run and reporting progress (Core)

Goal: a run passes each adapter report to the caller's progress, adding the build unit's name, its
number and the run's total right then. Test on its own: `CodeGenerationTests` with a scripted fake
adapter.

- [x] T005 [A2] RED (unit suite): in `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs` add `Run_ReportsEachAdapterReportWithTheBuildUnitAndRunCounts` and `Run_ChainedBuildUnit_RaisesTheRunTotal`; let `FakeCodeAdapter` (`tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs`) script progress per path; they fail today because `GenerationRun` hands the adapter a progress that goes nowhere
- [x] T006 [A2] GREEN: add `BuildUnitProgress` in `src/Core/VizArchitect.Core/Generating/BuildUnitProgress.cs`; in `GenerationRun.cs` keep each work item's name and pass a `BuildUnitProgress` (name, number = read + 1, total = read + 1 + queued) to `adapter.Read`
- [x] T007 [A2] REFACTOR: `GenerationRun` keeps the count rule in one `ProgressFor` method; no further cleanup needed

## Phase 4: A5 A run that fails partway

Goal: when a build unit's code can't be read, the run carries on and progress moves on to the next
build unit with the right count. Test on its own: `CodeGenerationTests`.

- [x] T008 [A5] RED (unit suite, guard test): in `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs` add `Run_ChainedBuildUnitFails_ProgressMovesOnToTheNext`; it should pass straight away, since T006 counts every outcome, failed or not

## Phase 5: A3 Showing progress in the desktop

Goal: the loading screen shows the build unit and its count, the stage, and the member and its
count, and nothing from a past run. Test on its own: `GenerationProgressViewModelTests` and
`SystemMapViewModelTests` against `FakeOpenSystem`; one headless UI test for the overlay.

- [x] T009 [A3] RED (unit suite): add `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/GenerationProgressViewModelTests.cs` (member stage, loading project, stage start with no member, two reports before the UI runs post once and show the latest, Clear empties); and in `SystemMapViewModelTests.cs` `GenerateCode_GivesTheRunTheLoadingScreensProgress`, `RefreshAllCode_GivesTheRunTheLoadingScreensProgress`, `GenerateCode_WhenDone_ClearsTheProgress`, with `FakeOpenSystem` (`tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.cs`) keeping the progress it was given and reporting scripted reports; they fail to compile today because `GenerationProgressViewModel` doesn't exist
- [x] T010 [A3] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/GenerationProgressViewModel.cs` (keeps the latest report, posts at most one update to the UI thread at a time) and its words in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`; `SystemMapViewModel` holds one, passes it to `GenerateCode` / `RefreshAllCode`, and clears it before and after a run
- [x] T011 [A3] REFACTOR: in `GenerationProgressViewModel.cs` name every stage in the switch, and put long `string.Format` calls one argument per line
- [x] T012 [A3] RED (headless UI suite): in `tests/Apps/VizArchitect.App.Desktop.UiTests/GenerateCodeTests.cs` add `GenerateCode_WhileRunning_OverlayShowsTheBuildUnitStageAndMember`; it fails to compile today because the overlay has no progress lines (`SystemMapView.ProgressBuildUnitTextName` and the others don't exist)
- [x] T013 [A3] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml` put the three progress lines under "Generating code…" in `BusyOverlay`, bound to `GenerationProgress`; add their name constants to `SystemMapView.axaml.cs`
- [x] T014 [A3] REFACTOR: drop the monospace font from the member line in `SystemMapView.axaml`, since no other screen sets a font; run the desktop unit and headless UI suites

## Phase 6: A4 Showing progress in the command-line app

Goal: `code generate` and `code refresh-all` write one line per report to standard error, and the
one answer on standard output is unchanged. Test on its own: `ProgressLogTests` and
`CodeCommandsTests` through `CliRun`, which now keeps standard error apart.

- [x] T015 [A4] RED (unit suite): add `tests/Apps/VizArchitect.App.Cli.Tests/Output/ProgressLogTests.cs` (loading project, stage start, member lines) and, in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/CodeCommandsTests.cs`, `Generate_WritesEachReportToTheLog_AndOnlyTheAnswerToOutput` and `RefreshAll_WritesEachReportToTheLog`; let `CliRun`/`CliAnswer` keep the log apart; they fail to compile today because `ProgressLog` and `CommandTree.Run(args, output, log)` don't exist
- [x] T016 [A4] GREEN: add `src/Apps/VizArchitect.App.Cli/Output/ProgressLog.cs` and its words in `Text/CliText.cs`; add `Log` to `Running/CommandCall.cs`, set by `Commands/CliOptions.cs` from `InvocationConfiguration.Error`; `CommandTree.Run(args, output, log)` points `Error` at the log; `Program` passes `Console.Error`; `CodeCommands` passes `new ProgressLog(call.Log)`
- [x] T017 [A4] REFACTOR: drop the culture argument from `ProgressLog`'s `string.Format` calls to match the rest of the CLI; run the CLI suite

## Phase 7: Polish

- [x] T018 [A2] RED (performance suite, guard test): add `tests/Core/VizArchitect.Core.PerformanceTests/GenerationTimingTests.cs` with `RefreshAll_OfMiReadWithEveryReportKept_TakesNinetySecondsAtMost`, and `MiReadCopy.OpenWithSource` (used by `OpenRefreshed`); a guard for "showing progress doesn't make generating noticeably slower", so it should pass straight away
- [x] T019 [A4] Update the CLI reference docs for the progress log (no behavior change): `docs/cli/commands.md`, `docs/cli/vizarchitect.1`, `docs/cli/answers-and-failures.md`, `docs/cli/guides/read-code.md`, and `describe`'s text for `code generate` / `code refresh-all` in `src/Apps/VizArchitect.App.Cli/Text/CliText.cs`; run the CLI suite (including `ShippedDocsTests`)
- [x] T020 Update `docs/architecture/` from `architecture/doc-changes.md` (services, CodePort, CodePort.Net, Core, Core.Api, Domain.Common, CLI conventions and components, desktop conventions and components); no domain docs change (the request's **Domain changes** is None); run the full build and suite

## Dependencies

Foundational (T001) → A2 C# adapter (T002–T004) and A2 Core (T005–T007) → A5 (T008) → A3
desktop (T009–T014) and A4 CLI (T015–T017), which don't depend on each other → Polish
(T018–T020).

## Parallel examples

- A3 and A4 can run side by side: they touch only their own app and share only `FakeOpenSystem`'s
  scripted reports.
- In A2, the adapter work (CodePort.Net) and the Core work (`GenerationRun`) touch different
  projects once T001 is in.

## Implementation strategy

Smallest useful increment first: the adapter and Core reporting (A2), testable on their own; then
each app shows it (A3, A4), each shippable alone; then the timing guard and docs.

## Completion checks

- [x] C1 every action with a flow chart has a phase. (A1 and A2: Phases 2–3; A5: Phase 4; A3:
  Phase 5; A4: Phase 6.)
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
  (`GenerationStage`, `CodeReadProgress`, `GenerationProgressDto`, the `IProgress` parameters
  (D1, D2): T001; `ReadProgress`: T003; `BuildUnitProgress`: T006; no rate limit (D3): nothing
  throttles; `GenerationProgressViewModel` and the overlay: T010, T013; `ProgressLog`,
  `CommandCall.Log`: T016. No tables or endpoints.)
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite. (Integration: T002; unit: T005, T008, T009, T015; headless UI:
  T012; performance: T018. Release: not called for, since no new unpackaged dependency.)

**Changed from the design while building:** the CLI log is System.CommandLine's `Error` writer
(`CommandTree.Run(args, output, log)` points `Error` at it) rather than leaving `Error` on
standard output; so an unhandled crash's message now goes to standard error too. The desktop's
member line uses the app's usual font, not a monospace one.
