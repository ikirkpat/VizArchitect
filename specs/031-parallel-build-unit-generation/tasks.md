# Tasks: Generate build units side by side (031)

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(D1: reads on tasks in the app; D2: early notice, no answer; D3: one build unit per report; D4:
cancel through the port).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <test project> --filter "FullyQualifiedName~<Class>[.<Test>]"` |
| Core unit suite | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Core integration suite | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests` |
| C# adapter integration | `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |
| TypeScript adapter integration | `dotnet test tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests` |
| Desktop view model units | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| CLI units | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Headless UI | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Performance (on demand) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Before writing any code, load the `mich-write-code` skill (AGENTS.md).

Suites (from each suite's **When to use**): **unit** (Core classes, Domain.Common, desktop view
models, CLI commands and output), **integration** (Core `Settings/` file I/O, adapters reading
real code), **headless UI** (what the map / loading screen shows), **performance** (could
noticeably change speed on large systems). The **release** suite isn't needed: no dependency
changes outside `dotnet build`.

---

## Phase 1: Setup

- [x] T001 Confirm the branch is `refactor/parallel-build-unit-generation` and the full suite is green
  before starting: `dotnet test VizArchitect.sln`. Note any test that already fails, so it isn't
  blamed on this work.
  - Note: green except 4 tests that already failed before any change, all in `TypeScriptLinksTests`
    (`Read_Workspace_ReportsEachLinkedProjectByItsFolder`,
    `Read_Workspace_PlacesFarEndsInLinkedProjectsWithThatProjectsKeys`,
    `Read_Packages_PutsBuiltInsInTheECMAScriptDomAndNodePlatformLibraries`,
    `Read_Packages_GivesOnePackagePerNameAndInstalledVersionWithOnlyTouchedNodes`). Likely the
    worktree's path, which is inside the hidden `.claude/` folder. Not caused by this work.

## Phase 2: Foundational (blocks every action)

The language port gets its `CancellationToken` (D4) first, because every action calls `Read`
through it. The token isn't used yet, so this changes no behavior.

- [x] T002 Change `ICodeAdapter.Read` to `Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel)` in
  `src/Core/VizArchitect.CodePort/ICodeAdapter.cs`, and update its doc comment ("may be called for
  several projects at once; stops early and throws `OperationCanceledException` when `cancel` is
  set").
- [x] T003 [P] Pass the new parameter through, unused for now, in
  `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs` and
  `src/Adapters/VizArchitect.CodePort.TypeScript/TypeScriptCodeAdapter.cs`.
- [x] T004 [P] Update the fakes and callers to the new signature:
  `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs`,
  `src/Core/VizArchitect.Core/Generating/GenerationRun.cs` (pass `CancellationToken.None`), and
  every adapter test that calls `Read` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/`
  and `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/`.
- [x] T005 Re-run the existing suites: `dotnet test VizArchitect.sln`. All must pass unchanged.

---

## Phase 3: A1 — Read one build unit on a task (flow `read-one-build-unit.md`; breakdown 3, 8.2)

**Goal:** a read runs on `Task.Run` behind the new `ICodeReads` port. An exception the adapter
throws becomes that read's problem (BC6, narrowed).
**Test on its own:** `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~TaskCodeReadsTests"`.

- [x] T006 [A1] Add the port `src/Core/VizArchitect.Core/Generating/ICodeReads.cs`:
  `Task<CodeReadResult> Read(ItemId adapterId, string fullPath, IProgress<CodeReadProgress> progress, CancellationToken cancel)`
  (no behavior, so no test).
- [x] T007 [P] [A1] RED (unit): `TaskCodeReadsTests.Read_AdapterAnswers_ReturnsItsResult` in
  `tests/Core/VizArchitect.Core.Tests/Generating/TaskCodeReadsTests.cs`, using `FakeCodeAdapter`.
  Fails today: `TaskCodeReads` doesn't exist.
- [x] T008 [P] [A1] RED (unit): `TaskCodeReadsTests.Read_AdapterThrows_ReturnsAProblemNamingTheError`
  (the fake throws `InvalidOperationException("boom")`; the result's `Problem` holds "boom" and the
  "Reading this build unit's code failed" text). Fails today: no class, and today the exception
  escapes the run.
- [x] T009 [P] [A1] RED (unit): `TaskCodeReadsTests.Read_RunsOffTheCallingThread` (the fake records
  `Environment.CurrentManagedThreadId`; it differs from the test's). Fails today: no class.
  - Changed: renamed to `Read_AdapterBlocksItsThread_ReturnsToTheCallerAtOnce`. Comparing thread
    IDs was flaky, because the pool can reuse the caller's thread once it awaits. The test now
    blocks the adapter's thread and checks that `Read` still returns to the caller.
- [x] T010 [A1] GREEN: add `src/Core/VizArchitect.Core/Generating/TaskCodeReads.cs`. It finds the adapter by ID
  and runs `Task.Run(() => adapter.Read(fullPath, progress, cancel), cancel)`. It catches any
  exception except `OperationCanceledException` into `CodeReadResult.WithProblem`, using a new
  `CodeGeneration.ReadFailedProblemFormat` ("Reading this build unit's code failed: {0}") in
  `CodeGeneration.cs`.
- [x] T011 [A1] REFACTOR: tidy `TaskCodeReads` (names, doc comments per `docs/conventions/csharp-code-style.md`);
  re-run `TaskCodeReadsTests`.

## Phase 4: A2 — Start a run and read side by side (flow `start-and-read.md`; breakdown 1, 2, 3, 3.1, 3.2, 3.3, 5)

**Goal:** a run reads up to the generation limit at once (the caller's, or `generation.json`'s, or
5). It maps results in today's order, so the outcome is identical to reading one after another.
**Test on its own:** `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~CodeGenerationTests|FullyQualifiedName~ReadPoolTests"`
and `dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~JsonGenerationSettingsTests"`.

### The machine setting (3.1, 3.1.1, 3.1.2)

- [x] T012 [P] [A2] RED (integration): `JsonGenerationSettingsTests.BuildUnitsAtOnce_FileSaysThree_GivesThree`
  in `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonGenerationSettingsTests.cs` (writes
  `{"buildUnitsAtOnce":3}` to a `TempFolder`). Fails today: no `JsonGenerationSettings`.
- [x] T013 [P] [A2] RED (integration): `JsonGenerationSettingsTests.BuildUnitsAtOnce_NoFile_GivesFive`.
  Fails today: no class.
- [x] T014 [P] [A2] RED (integration): `JsonGenerationSettingsTests.BuildUnitsAtOnce_BadValue_GivesFive`
  (a theory over `0`, `-2`, `"abc"`, `2.5`, a missing property, and a file that isn't JSON). Fails
  today: no class.
- [x] T015 [A2] GREEN: add `src/Core/VizArchitect.Core/Settings/IGenerationSettings.cs` (`int BuildUnitsAtOnce()`)
  and `JsonGenerationSettings.cs` (reads on each call, never throws for a missing or bad file, and
  gives 5). Add `GenerationSettingsFilePathInUse()` (`generation.json` beside the code location
  settings file) to `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs`.
  - Changed: `BuildUnitsAtOnce()` returns `Task<int>`, like the other machine settings ports
    (`ICodeEditorSettings`), since it reads a file. Also added an optional
    `GenerationSettingsFilePath`, matching the other settings files.
- [x] T016 [A2] REFACTOR: line `JsonGenerationSettings` up with `JsonCodeEditorSettings` (same
  file-reading shape), and add `FakeGenerationSettings` to `tests/Core/VizArchitect.Core.Tests/Fakes/`.
  Re-run the settings tests.
  - Changed: instead of a test-only fake, Core has a small real `FixedGenerationSettings`
    (`src/Core/VizArchitect.Core/Settings/`). `OpenSystemApi` needs one too, as its default when
    no settings are passed in, so the tests below use it wherever they named `FakeGenerationSettings`.

### The read pool (3, 3.2)

- [x] T017 [P] [A2] RED (unit): `ReadPoolTests.ReadOf_MoreReadsThanTheLimit_NeverRunsMoreThanTheLimitAtOnce`
  in `tests/Core/VizArchitect.Core.Tests/Generating/ReadPoolTests.cs`. It uses a new
  `ControllableCodeReads` fake in `tests/Core/VizArchitect.Core.Tests/Fakes/` (each read waits on a
  `TaskCompletionSource` the test completes, and it records the most running at once): limit 2, 5
  reads, then the highest count running at once is 2. Fails today: no `ReadPool`.
- [x] T018 [P] [A2] RED (unit): `ReadPoolTests.ReadOf_AReadEnds_TheNextWaitingOneStarts`. Fails today: no class.
- [x] T019 [P] [A2] RED (unit): `ReadPoolTests.ReadOf_SameAdapterAndPathTwice_ReadsOnce` (both
  calls get the same task; the fake saw one read). Fails today: no class.
- [x] T020 [A2] GREEN: add `src/Core/VizArchitect.Core/Generating/ReadPool.cs`. It takes an
  `ICodeReads`, a limit and the run's `CancellationToken`. It holds a `SemaphoreSlim(limit)` and a
  dictionary of reads keyed by (adapter ID, full path). `ReadOf(adapterId, fullPath, progress)` starts
  a read (it waits for a slot, then calls `ICodeReads.Read`, then frees the slot) or returns the
  existing one.
- [x] T021 [A2] REFACTOR: tidy `ReadPool`; re-run `ReadPoolTests`.

### The run in today's order (3, 3.3, 5)

- [x] T022 [A2] Switch `CodeGenerationTests`' helper (`tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs:698`)
  to build `CodeGeneration` with a `TaskCodeReads` over the fake adapters and a
  `FakeGenerationSettings` (5). Wire `CodeGeneration`'s constructor to take
  `(IReadOnlyList<ICodeAdapter> adapters, ICodeReads reads, IGenerationSettings settings, Func<DateTimeOffset> now)`,
  with `GenerationRun` still reading one at a time through `ICodeReads`. No behavior change: re-run
  `CodeGenerationTests`, and every existing test must pass.
- [x] T023 [P] [A2] RED (unit): `CodeGenerationTests.Run_ReadsFinishOutOfOrder_GivesTheSameResultAsInOrder`.
  With `ControllableCodeReads`, the test finishes three requested reads in reverse order. Each
  reports a never-before-seen project with the same file name, so naming adds a number. The planned
  build units' IDs and names, each build unit's code, and the packages must equal a run where reads
  finish in order. Fails today: the run awaits each read before starting the next, so the reverse
  finish never happens and the test times out. Give it a short timeout so it fails rather than hangs.
- [x] T024 [P] [A2] RED (unit): `CodeGenerationTests.Run_ThreeRequestedWithLimitTwo_ReadsTwoAtOnce`.
  Fails today: reads are one at a time (the highest count running at once is 1).
- [x] T025 [P] [A2] RED (unit): `CodeGenerationTests.Run_NoLimitGiven_UsesTheMachineSetting`
  (`FakeGenerationSettings` 3, six build units, highest count at once 3). Fails today: the setting
  isn't read.
- [x] T026 [P] [A2] RED (unit): `CodeGenerationTests.Run_LimitGiven_OverridesTheMachineSetting`
  (setting 5, `buildUnitsAtOnce: 1`, highest count 1, and the reads happen in request order). Fails
  today: no parameter.
- [x] T027 [P] [A2] RED (unit): `CodeGenerationTests.Run_LimitBelowOne_ThrowsArgumentOutOfRange`.
  Fails today: no parameter.
- [x] T028 [P] [A2] Guard test (unit): `CodeGenerationTests.Run_BuildUnitWithNoCodePath_GetsItsProblemWithoutARead`
  (the fake reads see no call for it; it gets `NoCodePathProblem`). Passes today: this guards that
  a unit that can't be read takes no slot (3.1.1).
- [x] T029 [A2] GREEN: rework `src/Core/VizArchitect.Core/Generating/GenerationRun.cs`.
  - `ReadAll` creates a `ReadPool`, starts every queued item's read as it's queued (`StartRead`),
    then runs `MapInOrder`. `MapInOrder` dequeues in order, awaits that item's read, and maps it
    with today's `Mapped` / `OwnerOfProject` (which still enqueue chained and planned items, and so
    start their reads).
  - Items with a problem before reading skip the pool.
  - Planned build units are read by (their adapter, full path), so an early read of the same
    project is reused.
  - Add the `int? buildUnitsAtOnce` parameter to `CodeGeneration.Run` / `RunAll` in
    `src/Core/VizArchitect.Core/Generating/CodeGeneration.cs` (null → `settings.BuildUnitsAtOnce()`;
    < 1 → `ArgumentOutOfRangeException`).
  - Also: `RunAll_ReadsEveryBuildUnitWithAdapterAndPath` now checks which paths were read, not the
    order the adapter started them, since requested reads now start side by side. The order of
    what's kept is still request order, and T023 proves it. `ReadPool` is created in
    `CodeGeneration.RunFor` and handed to `GenerationRun`.
- [x] T030 [A2] GREEN: add `int? buildUnitsAtOnce = null` to `GenerateCode` and `RefreshAllCode` in
  `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` and
  `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`. Register `IGenerationSettings`
  (`JsonGenerationSettings`) and `ICodeReads` (`TaskCodeReads`) in
  `src/Core/VizArchitect.Core/ApiAdapters/ServiceCollectionExtensions.cs`, and pass them to
  `CodeGeneration`. Update `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.cs` to the new
  signatures, recording the limit it was given.
- [x] T031 [A2] REFACTOR: split `GenerationRun` if it grows past what the C# code style allows
  (for example, move the read starting into a small partial file); keep `RunPackages` and naming
  untouched. Re-run `dotnet test tests/Core/VizArchitect.Core.Tests`.

## Phase 5: A3 — A read finds another build unit (flow `use-another-build-unit.md`; breakdown 4, 4.1–4.4)

**Goal:** adapters report the projects they reference as soon as they open the project, and the run
starts any read today's rules would chain, right away (D2). Loops still finish.
**Test on its own:** `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~CodeGenerationTests.Run_ProjectsFound"`
plus the two adapter integration filters below.

- [x] T032 [A3] GREEN (no behavior yet): add `ProjectPaths` (nullable) and `static ProjectsFound(IReadOnlyList<string> paths)`
  to `src/Core/VizArchitect.CodePort/CodeReadProgress.cs`. Let `FakeCodeAdapter` script a
  projects-found report. The `Stage` of that report is `LoadingProject`.
- [x] T033 [P] [A3] RED (unit): `CodeGenerationTests.Run_ProjectsFoundForANeverGeneratedBuildUnit_StartsItsReadBeforeTheFinderEnds`
  (`ControllableCodeReads` holds A's read open after A reports B; B's read has started). Fails
  today: projects found go to the caller as progress and nothing starts B.
- [x] T034 [P] [A3] RED (unit): `CodeGenerationTests.Run_ProjectsFoundForAnAlreadyGeneratedBuildUnit_DoesNotReadIt`.
  Fails today: the report reaches the caller's progress (assert the caller saw no projects-found
  report, and B wasn't read).
- [x] T035 [P] [A3] RED (unit): `CodeGenerationTests.Run_ProjectsFoundForAProjectWithNoBuildUnit_ReadsItOnceAndPlansItAsToday`
  (the early read is reused by the planned build unit; same ID and name as `Run_ReferencedMissing…`
  today). Fails today: no early read, so the read count is taken at the wrong time. Assert that the
  read started before A ended.
- [x] T036 [P] [A3] Guard test (unit): `CodeGenerationTests.Run_ReferenceLoopWithProjectsFound_ReadsEachOnceAndFinishes`
  (A and B report each other; limit 1). It passes once T029 is in because nothing waits on a
  dependency. It guards against freezing (4.4).
- [x] T037 [A3] GREEN: in `src/Core/VizArchitect.Core/Generating/BuildUnitProgress.cs`, send a
  report with `ProjectPaths` to a callback instead of the caller. Add
  `GenerationRun.OnProjectsFound(item, paths)`. For each path inside the code location, run the same
  owner lookup as `ExistingOrPlanned`, but without planning or enqueuing: an existing never-generated
  build unit, or a project with no build unit (read with the finder's adapter), gets
  `ReadPool.ReadOf` now. Guard the run's shared state with one lock, since reports come from read
  threads.
- [x] T038 [A3] REFACTOR: share the owner lookup between `ExistingOrPlanned` and `OnProjectsFound`
  (one private method answering "which build unit, if any, and does it need a read"). Re-run
  `CodeGenerationTests`.
- [x] T039 [P] [A3] RED (integration): `CSharpCodeAdapterTests.Read_ProjectWithAReference_ReportsProjectsFoundBeforeReadingMembers`
  in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs` (using
  its `RecordingProgress`; the projects-found report comes before the first `ReadingMembers` report
  and matches the result's `ProjectReferences`). Fails today: the adapter never sends it.
- [x] T040 [P] [A3] RED (integration): `TypeScriptCodeAdapterTests.Read_ProjectWithAReference_ReportsProjectsFoundBeforeReadingMembers`
  in `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/TypeScriptCodeAdapterTests.cs`.
  Fails today: the reader writes no `projects` line.
  - Note: this test, like the 4 `TypeScriptLinksTests` noted under T001, can't pass in this repo
    yet. The sample's `Workspace/packages/ui` folder was never committed: the root `.gitignore`
    line `**/[Pp]ackages/*` (a Visual Studio rule) ignores it, so the reader stops with a "not
    installed" problem. Checked by hand instead: on a copy with `packages/ui` rebuilt, the reader's
    first line is `{"projects":[…libs/util, …packages/ui, …shared]}`, before Reading members, and
    it matches the result's `projectReferences`.
- [x] T041 [A3] GREEN (C#): report `CodeReadProgress.ProjectsFound` right after `OpenProjectAsync`
  in `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs` / `CSharpCodeAdapter.cs`, from the
  loaded project's references (the same paths `TargetResolver.ProjectReferences` gives).
- [x] T042 [A3] GREEN (TypeScript): write a `{"kind":"projects","paths":[…]}` line after loading in
  `src/Adapters/VizArchitect.CodePort.TypeScript/reader/src/projectLoader.ts` (with its type in
  `reader/src/output.ts`), and turn it into `ProjectsFound` in
  `src/Adapters/VizArchitect.CodePort.TypeScript/ReaderOutput.cs`. Rebuild the reader (npm build).
  - Changed: the reader sends the line from `projectReader.ts`, through a callback `main.ts`
    passes in (only `main.ts` writes output), right after it notes the projects from the tsconfig
    references and imports. That's before Reading members. The TypeScript reader finds some links
    only while resolving calls, so the line holds the projects known by then. `CodeReadProgress`'s
    doc says so, and the result still holds them all. Both adapters send the report only when
    there's at least one project.
- [x] T043 [A3] REFACTOR: tidy both adapters' new code; re-run both adapter integration suites.

## Phase 6: A4 — A run that goes wrong partway (flow `failures.md`; breakdown 8.1, 8.3)

**Goal:** a read's problem keeps the run going. A run that throws partway cancels every read still
going, through the token (D4), waits for them to stop, and keeps nothing.
**Test on its own:** `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~CodeGenerationTests.Run_Fails|FullyQualifiedName~CodeGenerationTests.Run_ChainedBuildUnitFails"`
plus the adapter cancel tests.

- [x] T044 [P] [A4] Guard test (unit): `CodeGenerationTests.Run_OneOfSeveralReadsHasAProblem_TheOthersAreKept`
  (limit 3; the middle one's fake answers a problem; the others' code is applied and the problem is
  saved). Passes once T029 is in: it guards 8.1 under parallel reads.
- [x] T045 [P] [A4] RED (unit): `CodeGenerationTests.Run_MappingThrowsWhileReadsAreGoing_CancelsThemAndKeepsNothing`.
  Use a `FakeCodeAdapter` scripted to give a result whose mapping breaks a rule, plus a second read
  held open by `ControllableCodeReads` that records its token. The run throws, the held read's token
  was cancelled, the system is unchanged, and `IsGenerating` is false. Fails today: no token is
  cancelled.
  - Changed: named `Run_ThrowsWhileReadsAreGoing_CancelsThemAndKeepsNothing`. Nothing in mapping
    breaks a rule partway, so one read throws an unexpected error (`ControllableCodeReads.Fail`)
    while the other is held open. That's the same run-fails-partway path.
- [x] T046 [P] [A4] RED (unit): `CodeGenerationTests.Run_Fails_WaitsForCancelledReadsToStopBeforeThrowing`
  (the held read only ends when the test lets it; the run's task hasn't finished before then).
  Fails today: no `WhenIdle`.
- [x] T047 [A4] GREEN: add `CancelAll()` (cancels the pool's `CancellationTokenSource`; no new read
  starts) and `WhenIdle()` to `src/Core/VizArchitect.Core/Generating/ReadPool.cs`. In
  `GenerationRun.ReadAll`, catch any exception, then `CancelAll`, await `WhenIdle` (ignoring
  `OperationCanceledException`), and rethrow. A cancelled read's `OperationCanceledException` is
  never turned into a problem (T010 already lets it through).
- [x] T048 [A4] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`.
- [x] T049 [P] [A4] RED (integration): `CSharpCodeAdapterTests.Read_CancelledWhileReading_ThrowsOperationCanceled`
  (cancel from the first `ReadingMembers` progress report). Fails today: the token is ignored (T003).
- [x] T050 [P] [A4] RED (integration): `TypeScriptCodeAdapterTests.Read_CancelledWhileReading_ThrowsAndStopsNode`
  (cancel on the first progress report; assert it throws and the `node` process has exited). Fails
  today: the token is ignored.
  - Changed: named `Read_CancelledWhileReading_ThrowsOperationCanceled`. It checks the throw only;
    "the node process has exited" has no simple way to be seen from a test. `NodeReader` still
    kills the process tree when cancelled. Both adapter test projects got a small
    `CancellingProgress` helper.
- [x] T051 [A4] GREEN (C#): pass `cancel` to `OpenProjectAsync` / `GetCompilationAsync` in
  `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs`. Call `cancel.ThrowIfCancellationRequested()`
  per member in `ProjectReader.cs` (with the stages). Let `ProjectLoader`'s catch rethrow
  cancellation (it already skips it).
- [x] T052 [A4] GREEN (TypeScript): in `src/Adapters/VizArchitect.CodePort.TypeScript/NodeReader.cs`,
  register `cancel` to `process.Kill(true)`, and throw `OperationCanceledException` when the read
  ends cancelled.
- [x] T053 [A4] REFACTOR: tidy; re-run both adapter integration suites.

## Phase 7: A5 — Two runs kept apart (flow `guard-runs.md`; breakdown 9)

**Goal:** prove the guards still hold with reads running side by side.
**Test on its own:** `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~CodeGenerationTests.Generate_While"`.

- [x] T054 [P] [A5] Guard test (unit): `CodeGenerationTests.GenerateCode_WhileAParallelRunIsReading_IsRefused`
  (the first run's reads are held open by `ControllableCodeReads`; the second gets "Code is already
  being generated. Wait for it to finish."). Passes today: it guards 9.1.
- [x] T055 [P] [A5] Guard test (unit): `CodeGenerationTests.GenerateCode_WhileReadsAreGoing_HoldsTheEditLock`
  (`FakeEditLockStore` shows the lock held until the held reads end and the run applies). Passes
  today: it guards 9.2.

## Phase 8: A6 — Show progress on the loading screen (flow `show-progress.md`; breakdown 6, 6.1–6.5)

**Goal:** reports name their build unit, with the run's done and total counts, plus a `Finished`
report (D3). The loading screen shows "X of Y build units done" and one line per build unit being
read.
**Test on its own:** `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~GenerationProgressViewModelTests"`
and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~GenerateCodeTests"`.

### Core reports (shared with A7)

- [x] T056 [P] [A6] RED (unit): `CodeGenerationTests.Run_EachReport_NamesItsBuildUnitAndTheRunsDoneCount`
  (via the existing `RecordingProgress`; with 2 build units, the first report of each has
  `BuildUnitsDone` 0, and after one finishes the other's next report has 1). Fails today: the DTO
  has no `BuildUnit` / `BuildUnitsDone`.
- [x] T057 [P] [A6] RED (unit): `CodeGenerationTests.Run_AReadEnds_ReportsFinishedForThatBuildUnit`
  (also when its read has a problem). Fails today: `GenerationStage.Finished` doesn't exist.
- [x] T058 [P] [A6] RED (unit): `CodeGenerationTests.Run_ReportsFromParallelReads_ComeOneAtATime`
  (a `RecordingProgress` that throws if `Report` is entered while another call is inside it, limit 3).
  Fails today: the reports aren't serialized (with T029 in, reads run on several threads).
- [x] T059 [A6] GREEN: add `Finished` to `src/Core/VizArchitect.Domain.Common/GenerationStage.cs`.
  In `src/Core/VizArchitect.Core.Api/GenerationProgressDto.cs`, add `BuildUnit` (`BuildUnitRef`)
  and replace `BuildUnitNumber` with `BuildUnitsDone`. Add `src/Core/VizArchitect.Core/Generating/RunCounts.cs`
  (done, total, report lock). `BuildUnitProgress` reports under the lock and gets `Finished()`,
  which `GenerationRun` calls when a read's outcome is known. Update existing tests that read
  `BuildUnitNumber` (`CodeGenerationTests`, `GenerateCodeChange`-adjacent ones, and the app fakes'
  `RecordingProgress`) to the new fields.
  - Changed: the DTO keeps `BuildUnitNumber`, which now means the read's own number in the run
    (unique, in the order reads started), and adds `BuildUnitsDone`. It doesn't add a
    `BuildUnitRef`: an early read of a project with no build unit yet starts before the run has
    named it, so there's no ref to give. The desktop keys its lines by the read's number instead.
    The total counts every read started (early ones included) plus build units that can't be read;
    done counts ended reads plus those.
- [x] T060 [A6] REFACTOR: tidy `BuildUnitProgress` / `RunCounts`. Fix the compile of
  `src/Apps/VizArchitect.App.Cli/Output/ProgressLog.cs` by mapping `BuildUnitsDone` into the
  existing format for now (A7 changes the format properly), and the desktop's
  `GenerationProgressViewModel` likewise. Re-run `dotnet test VizArchitect.sln`.

### Desktop

  - Changed: no stopgap mapping was needed, since `BuildUnitNumber` stayed. Both apps now skip
    `Finished` reports, because the CLI's stage-name lookup and the desktop's stage switch would
    otherwise throw on them. So T072 below is a guard test.
- [x] T061 [P] [A6] RED (unit): `GenerationProgressViewModelTests.Report_TwoBuildUnits_ShowsALineForEach`
  in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/GenerationProgressViewModelTests.cs`.
  Fails today: the view model keeps only the latest report.
- [x] T062 [P] [A6] RED (unit): `GenerationProgressViewModelTests.Report_Finished_RemovesThatBuildUnitsLine`.
  Fails today: no lines.
- [x] T063 [P] [A6] RED (unit): `GenerationProgressViewModelTests.Report_ShowsXOfYBuildUnitsDone`
  ("2 of 5 build units done"). Fails today: no `OverallText`.
- [x] T064 [P] [A6] RED (unit): `GenerationProgressViewModelTests.Report_ManyReportsBeforeTheUiRuns_PostsOneUpdateAndAppliesThemAll`
  (with the existing `QueuedSynchronizationContext` pattern: three build units' reports queued, one
  post, every line right). Fails today: only the latest report is applied.
- [x] T065 [P] [A6] Guard test (unit): `GenerationProgressViewModelTests.Clear_RemovesEveryLineAndTheOverallText`.
  Today's `Clear` passes on today's fields; extend the assertion once lines exist (6.4).
- [x] T066 [A6] GREEN: rework `src/Apps/VizArchitect.App.Desktop/ViewModels/GenerationProgressViewModel.cs`.
  It keeps the reports received since the last UI post. On post, it applies them to an
  `ObservableCollection<BuildUnitProgressLineViewModel>` keyed by `BuildUnit` (adding a line on
  first sight and removing it on `Finished`), and sets `OverallText`. Add
  `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitProgressLineViewModel.cs` (`BuildUnitText`,
  `StageText`, `MemberText`, `HasMember`), and the texts ("{0} of {1} build units done") in
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`.
- [x] T067 [A6] REFACTOR: move per-line text building from the view model into
  `BuildUnitProgressLineViewModel`; re-run `GenerationProgressViewModelTests`.
- [x] T068 [A6] RED (headless UI): `GenerateCodeTests.RefreshAll_WhileTwoBuildUnitsAreRead_ShowsALineForEachAndTheDoneCount`
  in `tests/Apps/VizArchitect.App.Desktop.UiTests/GenerateCodeTests.cs` (`FakeOpenSystem` reports
  for two build units and holds the run open). Fails today: the loading screen shows one build unit.
  - Changed: named `GenerateCode_WhileTwoBuildUnitsAreRead_ShowsALineForEachAndTheDoneCount`. The
    fake's `RefreshAllCode` can't be held open, so the test uses Generate Code with two reports and
    the fake's gate. It shows the same loading screen. The existing overlay test now finds the
    texts on the screen, since the lines' controls are made from a template and have no names.
- [x] T069 [A6] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`, under
  "Generating code…", show `OverallText`, then an `ItemsControl` over `Lines` (each line: build unit,
  stage, and member when `HasMember`).
- [x] T070 [A6] REFACTOR: tidy the XAML (reuse the existing loading screen styles); re-run
  `GenerateCodeTests`.

## Phase 9: A7 — The CLI's limit option and log (flow `parallel-and-log.md`; breakdown 3.1.3, 7, 7.1–7.4)

**Goal:** `--parallel <n>` on `code generate` / `code refresh-all`, refused under 1. Log lines read
`[done/total]`, with no line for `Finished`, and the answer is unchanged.
**Test on its own:** `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~ProgressLogTests|FullyQualifiedName~CodeCommandsTests"`.

- [x] T071 [P] [A7] RED (unit): `ProgressLogTests.Report_MemberReached_WritesDoneOverTotal`
  in `tests/Apps/VizArchitect.App.Cli.Tests/Output/ProgressLogTests.cs` (`BuildUnitsDone` 2,
  `BuildUnitTotal` 13 → line starts `[2/13]`). Fails today: T060's stopgap mapping still writes the
  old number. Write the stopgap so this differs, for example `BuildUnitsDone + 1`.
- [x] T072 [P] [A7] RED (unit): `ProgressLogTests.Report_Finished_WritesNoLine`. Fails today: every
  report writes a line.
- [x] T073 [P] [A7] RED (unit): `CodeCommandsTests.Generate_WithParallel_PassesTheLimitToTheRun`
  in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/CodeCommandsTests.cs`
  (`code generate app/core --parallel 3`; `FakeOpenSystem` recorded 3). Fails today: unknown option.
- [x] T074 [P] [A7] RED (unit): `CodeCommandsTests.RefreshAll_WithParallel_PassesTheLimitToTheRun`.
  Fails today: unknown option.
- [x] T075 [P] [A7] RED (unit): `CodeCommandsTests.Generate_WithParallelBelowOne_IsAUsageFailureAndReadsNothing`
  (a theory over `0`, `-1` and `x`; the answer is the usage failure and `FakeOpenSystem` saw no
  generate). Fails today: unknown option (also a usage failure, so assert on the option-specific
  message to keep it red).
  - Changed: split in two. The theory covers `0` and `-1` and checks the option's own message,
    which is red until T078. A non-number (`x`) is its own test,
    `Generate_WithParallelNotANumber_IsAUsageFailureAndReadsNothing`. The parser refuses it with
    its own message, so the test checks only the usage failure, and it was already a usage failure
    before (the option was unknown then).
- [x] T076 [P] [A7] Guard test (unit): `CodeCommandsTests.Generate_WithoutParallel_PassesNoLimit`
  (null reaches the run, so the machine setting is used). Passes once T030 is in.
- [x] T077 [P] [A7] Guard test (unit): `CodeCommandsTests.Generate_WithParallel_AnswerIsUnchanged`
  (the stdout JSON equals the one without the option). Guards 7.4.
  - Changed: compares the answer's shape and its build units, not the raw text, because each run
    stamps its own "last generated" time.
- [x] T078 [A7] GREEN: add `OptionNames.Parallel` (`--parallel`) in
  `src/Apps/VizArchitect.App.Cli/Commands/OptionNames.cs`. Add `ParallelOption()` (an
  `Option<int?>` with a validator refusing < 1) to `BuildGenerate` and `BuildRefreshAll` in
  `src/Apps/VizArchitect.App.Cli/Commands/CodeCommands.cs`, passing it to
  `GenerateCode` / `RefreshAllCode`. Add the option description and the refusal message to
  `src/Apps/VizArchitect.App.Cli/Text/CliText.cs`.
- [x] T079 [A7] GREEN: write `[done/total]` from `BuildUnitsDone` and skip `Finished` in
  `src/Apps/VizArchitect.App.Cli/Output/ProgressLog.cs`.
- [x] T080 [A7] REFACTOR: tidy; re-run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.

---

## Final phase: Polish

> **Paused here (2026-12-17), at the user's request.** T001–T082 are done. Start again at T083.

### Handoff notes for the next session (written 2026-12-17)

The next session runs on another computer, and only git carries over. What it needs to know:

- **Branch, not main.** All of this work is on `refactor/parallel-build-unit-generation`, pushed
  to `origin`. The user asked for a separate branch for this refactor, so it's an exception to
  the AGENTS.md "main only" rule. Check out that branch before continuing, and don't merge it
  into main until the user says so.
- **Test state at the pause.** `dotnet test VizArchitect.sln`: everything passes except 5 tests
  in `VizArchitect.CodePort.TypeScript.IntegrationTests`. Four of them already failed before
  this work, all in `TypeScriptLinksTests` (see T001). The fifth is T040's
  `Read_ProjectWithAReference_ReportsProjectsFoundBeforeReadingMembers`. They all fail for one
  reason: the root `.gitignore` rule `**/[Pp]ackages/*` (line 208) keeps
  `TestProjects/Workspace/packages/ui` out of git. On a machine where that folder happens to
  exist as an untracked folder, they may pass. The lasting fix is to un-ignore that one sample
  folder and commit it: ask the user first, since it changes `.gitignore`.
- **What T083 needs, and what isn't in git.** The timing test (`GenerationTimingTests`, Release,
  `-- xUnit.Explicit=only`) needs two things:
  - `MIREAD_SOURCE` set to MiRead's source. On the first computer that was `~/Projects/MiRead`.
  - A MiRead system folder at `sample_systems/MiRead`. `sample_systems/` is git-ignored. On the
    first computer the only MiRead system folder was an untracked `sample_systems/temp` (it holds
    `miread.vas`) in the main checkout. It was copied to `sample_systems/MiRead` for the run,
    then deleted. The other computer may have neither. If it doesn't, ask the user where its
    MiRead system folder is.
- **What T083 found, and what to do next.** One run gave: five at once 164.5 s, one at a time
  183.7 s (only about 10% faster), both over the 90 s target. The next step is a per-build-unit
  timing run. Record, for each read: when it started, when it reached Reading members (its
  project loaded), and when it finished. `GenerationProgressDto.BuildUnitNumber` tells reads
  apart, and every read ends with a `GenerationStage.Finished` report. That shows whether one
  big build unit sets the total time, or whether something stops reads from really overlapping.
  Possible causes, none checked yet: MSBuild BuildHost start-up per read, CPU limits, or other
  jobs running on the machine during the run. Discuss the result with the user before
  checking off T083: the 90 s target may need updating, or the design may need another look.
- **Design changes made while building** are noted under their tasks (look for "Changed:"). The
  ones T084 (architecture docs) must carry into `docs/architecture/` in place of what
  `architecture/doc-changes.md` says:
  - `GenerationProgressDto` keeps `BuildUnitNumber` (now "the read's number in the run") and adds
    `BuildUnitsDone`. It has no `BuildUnitRef` (T059).
  - `IGenerationSettings.BuildUnitsAtOnce()` returns `Task<int>`. There's also a
    `FixedGenerationSettings` (T015, T016).
  - The TypeScript reader writes its `projects` line from `projectReader.ts`, before Reading
    members, with the projects it knows so far (T042).
  - `ReadPool` has `CancelAll` and `WhenIdle`, but no `HasRead`. `GenerationRun` keeps its own
    reads by project, for counting and for the `Finished` report.
  - `OpenSystemApi` takes an optional `CodeGeneration`. `SystemSessionsApi` builds it from DI's
    `ICodeReads` and `IGenerationSettings`.
- **Reported by the user (2026-12-17): the loading screen hangs after every read is done.** In
  the desktop app, on a Refresh All of MiRead, the loading screen stayed on "Generating code… /
  19 of 19 build units done", with no build unit lines left, for about a minute before the run
  ended. It did end. The user asked only for a note for now, to look at and fix when work picks
  back up.
  - **Found and fixed (2026-12-18):** it was mapping MiRead.Tests' links. `ReadMapping.Links`
    dropped duplicate links with `List.Contains`, which compares each new link against every
    link kept so far. MiRead.Tests reads 98,075 links, so that one step took about 168 s. The
    code had been on `main` since spec 007; before this refactor it was hidden behind "build
    unit N of 19". Mapping holds the run's lock, so in a one-at-a-time run the next read (MiAdminConsole.Shared)
    also waited on it, which looked like a 163 s project load. The fix keeps a `HashSet` next to
    the list: same links, same order. Guarded by
    `CodeGenerationTests.Run_SameLinkReadTwice_KeepsOneInTheOrderFirstRead` and timed by
    `GenerationTimingTests.Generate_OfMiReadsTestProject_TakesSixtySecondsAtMost` (228 s before,
    46 s after). The wait after the last read is now 0.6 s in Core. Not yet checked in the
    desktop app itself.
  - The notes below were written before it was found:
  - **Fact:** the desktop app doesn't write to disk when a run ends. It keeps the result as unsaved
    work until File → Save. Only the CLI saves straight away. So in the desktop, the wait isn't
    saving to disk, though the CLI may have its own wait there. The user's idea is that saving
    may need to run in parallel too; worth checking for the CLI.
  - **Guesses, not checked:** what runs after the last read's `Finished` report:
    - the rest of `GenerationRun.MapInOrder`, which maps reads one at a time in queue order and
      may still have finished reads waiting
    - `GenerateCodeChange` being applied to the system
    - the `Changed` event, and the map's reload and snapshot rebuild that follow it
  - **What to measure first:** time each of those steps on a MiRead Refresh All, and compare with
    `main` to see whether this wait is new or was always there, just hidden behind "build unit
    19 of 19". The screen gives no sign of what it's doing then. Consider a "Saving what was
    read…" line, but that's a behavior change, so ask the user first.
  - **Link to T083:** this wait may also be part of why the run is only about 10% faster: time
    spent after the reads doesn't shrink however many reads run at once.
- **Re-running `/mich-implement`.** The first session's run is paused, and its tracker state
  stays behind on the first computer. A new run starts tracking from this file: its open tasks
  are T084–T087.

- [x] T081 [P] Thread-safety check (integration): `CSharpCodeAdapterTests.Read_TwoProjectsAtOnce_GiveTheSameResultsAsOneAtATime`
  (two sample projects read with `Task.WhenAll` on one `CSharpCodeAdapter`, compared to reading them
  one after another). Write it as RED first. If it passes straight away, mark it a guard test. If it
  fails, fix the shared state it finds in `src/Adapters/VizArchitect.CodePort.Net/` before going on.
- [x] T082 [P] Same for TypeScript: `TypeScriptCodeAdapterTests.Read_TwoProjectsAtOnce_GiveTheSameResultsAsOneAtATime`.
  - Note: passed the first time and on 3 more runs, so it's a guard test. No shared state was
    found.
- [x] T083 RED (performance): `GenerationTimingTests.RefreshAll_OfMiReadFiveAtOnce_IsFasterThanOneAtATime`
  in `tests/Core/VizArchitect.Core.PerformanceTests/GenerationTimingTests.cs` (times
  `RefreshAllCode(progress, 1)` against `RefreshAllCode(progress, 5)` on the MiRead copy; five at
  once must be faster, and still within today's 90 s target). Fails before A2 (no parameter). Run it
  in Release on demand, and record both times in the task's check-off note.
  - Note: the test is written but not done. One run, with `MIREAD_SOURCE=~/Projects/MiRead` and a
    local copy of the untracked `sample_systems/temp` MiRead system as `sample_systems/MiRead`
    (not committed): **five at once took 164.5 s, one at a time took 183.7 s.** That's only
    about 10% faster, and both runs are well over the 90 s target, even one at a time, which
    reads the way the app used to. Two open questions before checking this off:
    1. Why the gain is small. My guess is that one large build unit's read takes most of the
       time, so reading others alongside it helps little. A per-read timing run (start, loaded,
       end for each build unit) was started and stopped unfinished at the pause.
    2. Whether 90 s still fits this machine and sample. Other jobs were running at the time.
  - Done (2026-12-18, second computer, `MIREAD_SOURCE=~/Projects/OAISD/MiRead`). Both open
    questions are answered: the small gain came from one slow mapping step that runs after the
    reads (see the hang note above), not from the reads. With that fixed:
    - On the 14-unit `sample_systems/MiRead`: five at once 14.9 s, one at a time 56.3 s. The test
      passes.
    - On the 19-unit system at `~/Projects/OAISD/MiRead/docs/architecture/vizarchitect_system`
      (the one the first computer used, copied in as `sample_systems/MiRead` for the run only):
      five at once 40.8 s, one at a time 105.5 s. Five at once is within the 90 s target; one at
      a time isn't. Five at once is now limited by MiRead.Tests' own read (about 40 s).
- [x] T084 [P] Docs: apply every change in [architecture/doc-changes.md](architecture/doc-changes.md)
  to `docs/architecture/` (services.md, service-level-diagram.md, modules: Core, Core.Api, CodePort,
  CodePort.Net, CodePort.TypeScript, and both apps' components.md).
- [x] T085 [P] Docs: the domain change in [request.md](request.md) (**Domain changes**) to
  `docs/domain/map/build-unit.md` **Rules** (the generation limit rule, the unexpected-failure rule,
  and "is added to the run" in place of "is generated first").
- [x] T086 [P] Docs: CLI reference: `--parallel <n>` and the `[done/total]` log in
  `docs/cli/commands.md` (the `code generate` and `code refresh-all` entries) and the progress log
  note in `docs/cli/guides/read-code.md`, as the CLI conventions require.
- [x] T087 Run the full suite: `dotnet test VizArchitect.sln`. Everything passes. Then run the
  `mich-revise-code-style` skill on the branch's changes, and re-run the full suite if it changed
  anything.
  - Note (2026-12-18): full suite passed (3,055 tests, TypeScript integration tests included on
    this computer). `mich-revise-code-style` ran three rounds on `5624024..HEAD`: 5, 4 and 4
    findings, all resolved, one commit each (`46e76fa`..`7745c38`). Among them: `ReadPool` no
    longer keeps its own read-once map (`GenerationRun` does), `GenerationLimit.Minimum` (new, in
    Core.Api) names the lowest limit, and `GenerationRun.WouldChain` holds the chaining check.
    The full suite passed again after (3,054 tests; the `ReadPool` read-once test went with its
    map).

---

## Dependencies (action completion order)

```text
Setup (T001) → Foundational (T002–T005)
  → A1 read one build unit (T006–T011)
    → A2 start and read side by side (T012–T031)
      → A3 a read finds another build unit (T032–T043)
      → A4 failures and cancelling (T044–T053)   [needs A2's ReadPool; independent of A3]
      → A5 guards (T054–T055)                    [needs A2]
      → A6 progress reports + loading screen (T056–T070)  [needs A2]
        → A7 CLI option and log (T071–T080)      [needs A6's DTO and A2's parameter]
  → Polish (T081–T087)                           [T081/T082 can start right after A1]
```

## Parallel examples

- **Foundational:** T003 and T004 (different projects).
- **A1:** T007, T008, T009 (same new test file, but independent tests, written together).
- **A2:** the settings slice (T012–T016) in parallel with the pool slice (T017–T021); RED tests
  T023–T028 together.
- **A3:** the Core slice (T033–T038) in parallel with the adapter slices (T039, T041) and (T040, T042).
- **A4:** the Core slice (T044–T048) in parallel with the adapter slices (T049, T051) and (T050, T052).
- **A5:** T054 and T055 together, alongside A3 or A4.
- **A6:** the Core reports (T056–T060) first, then the view model slice (T061–T067) in parallel with
  writing T068.
- **A7:** T071–T077 together.
- **Polish:** T081, T082, T084, T085 and T086 together.

## Implementation strategy

1. **Smallest useful increment: Setup, Foundational, A1, A2.** Build units are read side by side,
   with the machine setting and the same results as today. Progress still shows (the stopgap
   mapping from T060 comes with A6; until A6, the existing progress keeps working on the old fields,
   so do T059–T060 straight after A2 if the mixed-up single line is confusing). Run T081, T082 and
   T083 here, early: they prove the adapters are thread safe and the speed-up is real before anything
   else is built on it.
2. **A3:** chained build units start early.
3. **A4 + A5:** failure and cancelling, plus the guards.
4. **A6, then A7:** the new loading screen, then the CLI option and log.
5. **Polish:** docs, the full suite, and the code style pass.

## Summary

| | Count |
|---|---|
| Total tasks | 87 |
| Setup / Foundational | 1 / 4 |
| A1 read one build unit | 6 |
| A2 start and read side by side | 20 |
| A3 a read finds another build unit | 12 |
| A4 failures and cancelling | 10 |
| A5 two runs kept apart | 2 |
| A6 progress and loading screen | 15 |
| A7 CLI option and log | 10 |
| Polish | 7 |

Test suites: every suite used has a **When to use** section; none is missing or `TBD`.

## Completion checks

Re-checked 2026-12-18, after T083's fix (a test-first timing test and a guard unit test for
`ReadMapping.Links`, noted under T083) and the code style rounds (noted under T087). All still
hold.

- [x] C1 every action with a flow chart has a phase. (start-and-read → A2, read-one-build-unit → A1,
  use-another-build-unit → A3, failures → A4, guard-runs → A5, show-progress → A6,
  parallel-and-log → A7.)
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
  (`ICodeReads` T006, `TaskCodeReads` T010, `ReadPool` T020/T047, `GenerationRun` T029/T037/T047,
  `CodeGeneration` T022/T029, `IGenerationSettings` / `JsonGenerationSettings` /
  `VizArchitectCoreOptions` T015, `OpenSystemApi` / `IOpenSystem` / DI T030, `CodeReadProgress`
  T032, `BuildUnitProgress` / `RunCounts` / `GenerationProgressDto` / `GenerationStage` T059,
  `ICodeAdapter` T002, adapters T041/T042/T051/T052, `GenerationProgressViewModel` /
  `BuildUnitProgressLineViewModel` / `MapText` / view T066/T069, `CodeCommands` / `OptionNames` /
  `CliText` T078, `ProgressLog` T079. D1 C → A1; D2 A → A3; D3 A → A6; D4 B → T002, A4. No tables
  or HTTP endpoints.)
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite. (Unit: Core, view models, CLI. Integration: `JsonGenerationSettings`,
  both adapters' projects-found, cancelling and concurrent reads. Headless UI: the loading screen,
  T068. Performance: T083. Release: not called for.)

**Fixed while checking:**

- The adapters' thread safety (an assumption in D1) had no test. T081 and T082 were added.
- The loading screen is "what the map shows", so the headless UI suite calls for it. T068 was added.
- The DTO change breaks both apps' compile before A6 and A7 change them. T060 adds a stopgap mapping,
  and T071 is worded so it stays red until A7's real change.
- The token parameter changes no behavior until A4, so it moved to Foundational (re-run only), and
  its behavior is tested in A4 (T049, T050).
