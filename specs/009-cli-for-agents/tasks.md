# Tasks: request 009, a command-line app for AI agents

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)

**Test commands**
- Focused: `dotnet test <test project> --filter "FullyQualifiedName~<TestName>"`
  (projects: `tests/Core/VizArchitect.Core.Tests`, `tests/Core/VizArchitect.Core.IntegrationTests`,
  `tests/Apps/VizArchitect.App.Desktop.Tests`, `tests/Apps/VizArchitect.App.Desktop.UiTests`,
  `tests/Apps/VizArchitect.App.Cli.Tests`)
- Full suite: `dotnet test VizArchitect.sln`

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Suites** (from each suite's **When to use**): **Unit**: Core, Domain.Common, desktop view models,
and (after T009) the CLI's commands and output. **Integration**: Core's `Storage`/`Settings` code
against real files. **Headless UI**: each user action that changes a menu item, a dialog or what the
map shows.

**Actions** (from the flows): A1 reach and describe, A2 pick and create a system, A3 look at the
system, A4 change the system, A5 an agent's edit session, A6 the desktop goes read-only and takes
over, A7 the desktop reloads outside changes, A8 both apps share one machine code location.

## Phase 1: Setup

- [x] T001 Add `<PackageVersion Include="System.CommandLine" Version="2.0.0" />` to `Directory.Packages.props` (D4).
- [x] T002 Create the console app `src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj` (`OutputType` Exe, `AssemblyName` `vizarchitect`; references `VizArchitect.Core.Api`, `VizArchitect.Domain.Common`, `VizArchitect.Core`, `VizArchitect.CodePort.Net`; package `System.CommandLine`) with an empty `Program.cs`, and add it to `VizArchitect.sln` under `src/Apps`.
- [x] T003 Create `tests/Apps/VizArchitect.App.Fakes/VizArchitect.App.Fakes.csproj` (class library; references `VizArchitect.Core.Api`, `VizArchitect.Domain.Common`), move `FakeOpenSystem.cs` and `FakeSystemSessions.cs` there from `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/` (namespace `VizArchitect.App.Fakes`), reference it from `VizArchitect.App.Desktop.Tests` and `VizArchitect.App.Desktop.UiTests`, update their `using`s, and add it to the solution (D6). `ScriptedDialogService` and `ShownInfo` stay in the desktop's tests.
- [x] T004 Create `tests/Apps/VizArchitect.App.Cli.Tests/VizArchitect.App.Cli.Tests.csproj` (xunit v3, like the desktop's tests; references the CLI app and `VizArchitect.App.Fakes`) and add it to the solution (D6).
- [x] T005 Run the full suite: the move changes no behavior, so every test still passes.

## Phase 2: Foundational

The CLI's skeleton every command runs through, and the settings path both apps share.

- [x] T006 RED (Unit): `VizArchitectCoreOptionsTests.DefaultCodeLocationSettingsFilePath_IsCodeLocationsJsonInTheAppDataVizArchitectFolder` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/VizArchitectCoreOptionsTests.cs`. Fails today: `DefaultCodeLocationSettingsFilePath` doesn't exist.
- [x] T007 GREEN: add `public static string DefaultCodeLocationSettingsFilePath()` to `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs`; make `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` use it and delete its own `CodeLocationSettingsFileName` and path building.
- [x] T008 REFACTOR: tidy both files; run the Core and desktop unit tests.
- [x] T009 Update the **When to use** of `docs/architecture/test-suites/unit-tests/description.md` to include the CLI's commands and output mapping (tested in `VizArchitect.App.Cli.Tests`), and its infrastructure section to say the Core.Api fakes live in `VizArchitect.App.Fakes` (doc change; D6).
- [x] T010 RED (Unit): `AnswerWriterTests.Ok_WritesOkTrueAndTheResultAsCamelCaseJson`, `Fail_WritesOkFalseWithTheErrorKindAndMessage` and `Ok_WithText_WritesReadableLines` in `tests/Apps/VizArchitect.App.Cli.Tests/Output/AnswerWriterTests.cs`. Fail today: `AnswerWriter` doesn't exist.
- [x] T011 GREEN: `src/Apps/VizArchitect.App.Cli/Output/AnswerWriter.cs` (writes `{ ok, result }` / `{ ok, error: { kind, message, lock? } }` with `JsonSerializerDefaults.Web`, indented; or text lines) and `Output/ErrorOutput.cs`; the error kinds as constants in `Output/ErrorKinds.cs` (D5).
- [x] T012 REFACTOR: `AnswerWriter`.
- [x] T013 RED (Unit): `CliRunTests.UnknownCommand_ExitsTwoWithAUsageError` in `tests/Apps/VizArchitect.App.Cli.Tests/CommandTreeTests.cs`, using a new test helper `tests/Apps/VizArchitect.App.Cli.Tests/CliRun.cs` (builds the command tree over a `FakeSystemSessions`, a working folder and an environment lookup, runs an argument list, and captures output and exit code). Fails today: there's no command tree.
  - *Changed while building:* the test class is `CommandTreeTests`, matching its file, rather than `CliRunTests`.
- [x] T014 GREEN: `src/Apps/VizArchitect.App.Cli/Commands/CommandTree.cs` (root command; global `--folder` and `--text`; parse errors → `usage`, exit 2), `Text/CliText.cs` (every message the app prints), `Startup.cs` (`AddCSharpCodeAdapter`, `AddVizArchitectCore` with `DefaultCodeLocationSettingsFilePath()`), `Program.cs` (builds the services and runs the tree).
- [x] T015 REFACTOR: `CommandTree`, `Startup`, `Program`.
- [x] T016 RED (Unit): `SystemFolderRunnerTests.Read_WithoutFolder_OpensTheCurrentFolder` and `Read_WhenTheFolderCantBeRead_FailsWithKindFolder` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs`. Fail today: `SystemFolderRunner` doesn't exist.
- [x] T017 GREEN: `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs` `Read` (folder from `--folder` or the working folder; `ISystemSessions.Open`; `SystemFolderException` → `folder`, `IOException` / `UnauthorizedAccessException` → `disk`).
  - *Changed while building:* commands hand the runner a `CommandCall` (folder, text flag, output, session) instead of a System.CommandLine parse result, so the runner is tested on its own; `CliOptions.CallFrom` builds it. The runner also maps `FormatException` (text it can't read, such as a scope) to `usage`.
- [x] T018 REFACTOR: `SystemFolderRunner`.

## Phase 3: A1 Reach the product and learn its commands

**Goal:** `vizarchitect describe` lists every command, its arguments, options and result.
**Test on its own:** run `describe` through `CliRun`; it needs no system folder.

- [x] T019 [A1] RED (Unit): `DescribeCommandTests.Describe_ListsEveryCommandWithItsArgumentsOptionsAndResult` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/DescribeCommandTests.cs`. Fails today: there's no `describe` command.
- [x] T020 [A1] GREEN: `src/Apps/VizArchitect.App.Cli/Commands/DescribeCommand.cs` walks `CommandTree`'s commands; each command's result description is kept with it (a small `CommandResult` note set where it's built).
  - *Changed while building:* the result note is a `CliCommand` subclass of System.CommandLine's `Command` with a `Result` property, since System.CommandLine already has a `CommandResult` type. `describe` writes each parameter's `isRequired` (the repo's boolean naming rule) where the contract shows `required`.
- [x] T021 [A1] REFACTOR: `DescribeCommand`, `CommandTree`.

## Phase 4: A2 Pick a system folder, or create a system

**Goal:** `system show` and `system create` work on the named or current folder.
**Test on its own:** `CliRun` over `FakeSystemSessions` with a system put in a folder.

- [x] T022 [P] [A2] RED (Unit): `SystemCommandsTests.Show_PrintsTheSystemsDetails` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/SystemCommandsTests.cs`. Fails today: no `system show`.
- [x] T023 [A2] RED (Unit): `SystemCommandsTests.Create_StartsTheSystemAndSavesItInTheFolder`. Fails today: no `system create`.
- [x] T024 [A2] RED (Unit): `SystemCommandsTests.Create_InAFolderThatIsntEmpty_FailsWithKindRuleAndTheReason`. Fails today: no `system create`.
- [x] T025 [A2] GREEN: `src/Apps/VizArchitect.App.Cli/Commands/SystemCommands.cs` (`show`, `create`: `CheckFolder`, `CreateNew`, `Save(folder)`), `Output/SystemOutput.cs`, `Output/OutputMapper.cs` (`SystemDto` → `SystemOutput`).
- [x] T026 [A2] REFACTOR: `SystemCommands`, `OutputMapper`.

## Phase 5: A3 Look at the system

**Goal:** every read command answers from the folder, and never sees half a save.
**Test on its own:** `CliRun` over a `FakeOpenSystem` with scripted `Current`, code maps, finds and patterns; Core's re-read with `FakeSystemFolderStore`.

- [x] T027 [A3] RED (Unit): `SystemSessionsTests.Open_WhenTheFolderChangesWhileItsRead_ReadsItAgain` in `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs` (`FakeSystemFolderStore` scripts a different stamp after the first load). Fails today: `Open` reads once and has no stamp.
- [x] T028 [A3] RED (Integration): `JsonSystemFolderStoreStampTests.StampOf_ChangesWhenAFileIsWritten_AndIgnoresTheLockFile` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreStampTests.cs`. Fails today: `StampOf` doesn't exist.
- [x] T029 [A3] GREEN: `src/Core/VizArchitect.Core/Storage/FolderStamp.cs`; `ISystemFolderStore.StampOf`; `JsonSystemFolderStore.StampOf` (each file's relative name, size and last write time, leaving out `.vizarchitect.lock` and `*.saving`); `SystemSessions.Open` stamps, loads, stamps again and re-reads (up to three times) if the stamp moved, and keeps the stamp on the `OpenSystem`; `FakeSystemFolderStore` gains scripted stamps.
- [x] T030 [A3] REFACTOR: `SystemSessions`, `JsonSystemFolderStore`.
- [x] T031 [P] [A3] RED (Unit): `ScopeTextTests.Parse_ReadsEveryScopeForm_AndRefusesOthers` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/ScopeTextTests.cs` (`system`, `component:<id>`, `build-unit:<c>/<id>`, `package:<name>@<version>`, `node:<owner>#<key>`). Fails today: `ScopeText` doesn't exist.
- [x] T032 [A3] GREEN: `src/Apps/VizArchitect.App.Cli/Running/ScopeText.cs`.
- [x] T033 [P] [A3] RED (Unit): `ComponentCommandsTests.List_PrintsEveryComponent` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/ComponentCommandsTests.cs`. Fails today: no `component list`.
- [x] T034 [P] [A3] RED (Unit): `BuildUnitCommandsTests.List_WithComponent_PrintsOnlyItsBuildUnits_WithCodeStatus` in `.../Commands/BuildUnitCommandsTests.cs`. Fails today: no `build-unit list`.
- [x] T035 [P] [A3] RED (Unit): `ExternalSystemCommandsTests.List_PrintsEveryExternalSystem` in `.../Commands/ExternalSystemCommandsTests.cs`. Fails today: no `external-system list`.
- [x] T036 [P] [A3] RED (Unit): `LinkCommandsTests.List_WithScope_PrintsTheLinksTouchingIt` and `Targets_PrintsEachTargetsPairsOrRefusedReason` in `.../Commands/LinkCommandsTests.cs`. Fail today: no `link list` / `link targets`.
- [x] T037 [P] [A3] RED (Unit): `MapCommandsTests.Show_AsksForTheScopeWithTheBoxesToOpen_AndPrintsBoxesLinesAndBreakdowns` in `.../Commands/MapCommandsTests.cs` (asserts the `CodeMapRequest` sent to `FakeOpenSystem` and the printed lines). Fails today: no `map show`.
- [x] T038 [P] [A3] RED (Unit): `FindCommandTests.Find_PassesScopeAndEverywhere_AndPrintsItemsBestFirst` in `.../Commands/FindCommandTests.cs`. Fails today: no `find`.
- [x] T039 [P] [A3] RED (Unit): `PatternCommandsTests.List_PrintsPatternsAndThePointsOnEachKind` in `.../Commands/PatternCommandsTests.cs`. Fails today: no `patterns list`.
- [x] T040 [P] [A3] RED (Unit): `CodeLocationCommandsTests.Show_PrintsInUseMachineSharedAndPicked` in `.../Commands/CodeLocationCommandsTests.cs`. Fails today: no `code-location show`.
- [x] T041 [A3] GREEN: the read commands in `src/Apps/VizArchitect.App.Cli/Commands/` (`ComponentCommands`, `BuildUnitCommands`, `ExternalSystemCommands`, `LinkCommands`, `MapCommands`, `FindCommand`, `PatternCommands`, `CodeLocationCommands`), each through `SystemFolderRunner.Read`; their output records in `Output/` (`ComponentOutput`, `BuildUnitOutput`, `ExternalSystemOutput`, `LinkOutput`, `LinkTargetOutput`, `CodeMapOutput`, `BoxOutput`, `LineOutput`, `BreakdownOutput`, `FoundItemOutput`, `PatternOutput`, `CodeLocationOutput`) and their `OutputMapper` methods; registered in `CommandTree`.
  - *Changed while building:* `patterns list` prints `{ patterns: [{ id, name }], points: [{ itemKind, sourcePoints: [{ id, name }] }] }`: Core.Api gives no pattern pairs, loop blocking, roll-up or target points, and the design keeps it unchanged (recorded in the CLI's open questions). `link list` also prints each link's `patternId`, which `link remove` needs. Every `edit` keeps the fields left out.
- [x] T042 [A3] REFACTOR: the read commands and `OutputMapper` (shared option building, no repeated literals).

## Phase 6: A4 Change the system

**Goal:** change commands apply under the same rules, save straight away, and are refused while another app holds the edit lock.
**Test on its own:** Core's `EditLock` and `OpenSystem` with `FakeEditLockStore` and `FakeClock`; the lock file against a temp folder; the CLI's commands through `CliRun` over `FakeOpenSystem`.

- [x] T043 [A4] RED (Unit): `EditLockTests.Take_WhenFree_WritesARecordForTheHolder` in `tests/Core/VizArchitect.Core.Tests/Editing/EditLockTests.cs` (with new `Fakes/FakeEditLockStore.cs`, `Fakes/FakeClock.cs`). Fails today: `EditLock` doesn't exist.
- [x] T044 [A4] RED (Unit): `EditLockTests.Take_WhenAnotherLiveHolderHasIt_ThrowsEditLockedExceptionNamingItAndSince`. Fails today: no `EditLock`.
- [x] T045 [A4] RED (Unit): `EditLockTests.Take_WhenTheHolderIsStale_ReplacesIt` (desktop and one-off command after 2 minutes, a session after 10). Fails today: no `EditLock`.
- [x] T046 [A4] RED (Unit): `EditLockTests.Release_OnlyLetsGoOfTheTakersOwnLock`. Fails today: no `EditLock`.
- [x] T047 [A4] GREEN: `src/Core/VizArchitect.Domain.Common/EditLockedException.cs` (derives from `DomainRuleException`, so every existing catch shows it; carries holder and since); `src/Core/VizArchitect.Core/Storage/IEditLockStore.cs`, `Storage/EditLockRecord.cs` (`IsStale(now)` with the limits as constants); `src/Core/VizArchitect.Core/Editing/IClock.cs`, `Editing/EditLock.cs` (D7).
- [x] T048 [A4] REFACTOR: `EditLock`, `EditLockRecord`.
- [x] T049 [A4] RED (Integration): `JsonEditLockStoreTests.TryTake_CreatesTheFileOnlyIfItsMissing`, `Release_DeletesOnlyWithTheHoldersId` and `Read_RoundTripsTheRecord` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonEditLockStoreTests.cs`. Fail today: `JsonEditLockStore` doesn't exist.
- [x] T050 [A4] RED (Integration): `FolderCheckTests.CheckFolder_WithOnlyTheLockFile_IsUsable` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/`. Fails today: a folder with any file isn't usable.
- [x] T051 [A4] GREEN: `src/Core/VizArchitect.Core/Storage/JsonEditLockStore.cs` (`.vizarchitect.lock`, created with `FileMode.CreateNew`, JSON like the other files; the file name a constant); `FolderCheck`/`JsonSystemFolderStore.CheckFolder` ignore the lock file (D3).
  - *Changed while building:* taking the lock writes the record to a temporary file and moves it into place only if no lock file is there (`File.Move` without overwrite) rather than `FileMode.CreateNew`, so another app never reads half a record.
- [x] T052 [A4] REFACTOR: `JsonEditLockStore`, `JsonSystemFolderStore`.
- [x] T053 [A4] RED (Unit): `OpenSystemTests.Apply_TakesTheEditLockAsItsEditor` in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs`. Fails today: `Apply` doesn't touch a lock.
- [x] T054 [A4] RED (Unit): `OpenSystemTests.Apply_WhenAnotherAppHoldsTheLock_ThrowsAndChangesNothing`. Fails today: `Apply` always applies.
- [x] T055 [A4] RED (Unit): `OpenSystemTests.Apply_WhenTheFolderChangedSinceItWasLoaded_ReadsItAgainFirst`. Fails today: `Apply` doesn't look at the folder.
- [x] T056 [A4] RED (Unit): `OpenSystemTests.Save_AsADesktopOrOneOffCommand_LetsGoOfTheLock`. Fails today: `Save` doesn't touch a lock.
- [x] T057 [A4] RED (Unit): `OpenSystemTests.GenerateCode_WhenAnotherAppHoldsTheLock_ThrowsBeforeReadingAnyCode` (in `Generating/CodeGenerationTests.cs` if the check lands there). Fails today: generating never checks a lock.
- [x] T058 [A4] GREEN: `OpenSystem` takes an editor ID and `EditLock`; `Apply` (and `BeginGenerating`, `SetSharedCodeLocation`) takes the lock, re-reading the folder first if its stamp moved; `Save` lets go unless the editor is a session; `SystemSessions.Open` and `CreateNew` pass the editor.
- [x] T059 [A4] REFACTOR: `OpenSystem`, `SystemSessions`.
- [x] T060 [A4] RED (Unit): `OpenSystemApiTests.EditLockAndCanEdit_ShowAnotherHoldersLock` and `SystemSessionsApiTests.Open_WithAnEditorId_OpensAsThatEditor` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/`. Fail today: no `EditLock`, `CanEdit` or editor ID on the Api.
- [x] T061 [A4] GREEN: `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` (`EditLock`, `CanEdit`, `<exception>` tags for `EditLockedException` on every write), `ISystemSessions.Open(folderPath, editorId)`, `EditLockDto.cs`, `EditLockHolder.cs`; `OpenSystemApi`, `SystemSessionsApi`, `SystemMapper`; `AddVizArchitectCore` registers `JsonEditLockStore` and a system clock; `FakeOpenSystem` / `FakeSystemSessions` gain `EditLock`, `CanEdit` and `LockBy(holder, since)` (writes then throw `EditLockedException`).
  - *Changed while building:* `ISystemSessions.Open` takes the editor ID as a required second parameter (callers pass null). `EditLockedException` also carries the machine, for the CLI's `lock` output. `FakeOpenSystem` and `FakeSystemSessions` record closing as `IsClosed` and sessions as `SessionsByFolder` / `EndedSessions`.
- [x] T062 [A4] REFACTOR: the Api adapters and the fakes.
- [x] T063 [A4] RED (Unit): `SystemFolderRunnerTests.Change_AppliesSavesAndPrintsTheResult` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs`. Fails today: no `Change`.
- [x] T064 [A4] RED (Unit): `SystemFolderRunnerTests.Change_WhenLocked_FailsAtOnceWithKindLockedAndTheHolder`. Fails today: no `Change`.
- [x] T065 [A4] RED (Unit): `SystemFolderRunnerTests.Change_WhenARuleIsBroken_FailsWithKindRuleAndSavesNothing`. Fails today: no `Change`.
- [x] T066 [A4] GREEN: `SystemFolderRunner.Change` (open as a one-off command, run the change, `Save`; `EditLockedException` → `locked` with `lock`, caught before `DomainRuleException` → `rule`).
- [x] T067 [A4] REFACTOR: `SystemFolderRunner`.
- [x] T068 [P] [A4] RED (Unit): `SystemCommandsTests.Edit_ChangesTheDetailsAndSaves`. Fails today: no `system edit`.
- [x] T069 [P] [A4] RED (Unit): `ComponentCommandsTests.Add_Edit_Remove_EachAppliesAndSaves` (one test per verb). Fail today: no change verbs.
- [x] T070 [P] [A4] RED (Unit): `BuildUnitCommandsTests.Add_Edit_Remove_EachAppliesAndSaves` (one test per verb, `--code-path` through `CodePathFor`). Fail today: no change verbs.
- [x] T071 [P] [A4] RED (Unit): `ExternalSystemCommandsTests.Add_Edit_Remove_EachAppliesAndSaves`. Fail today: no change verbs.
- [x] T072 [P] [A4] RED (Unit): `LinkCommandsTests.Add_Remove_EachAppliesAndSaves`. Fail today: no change verbs.
- [x] T073 [P] [A4] RED (Unit): `CodeCommandsTests.Generate_RefreshAll_Grouping_EachRunsAndSaves` in `.../Commands/CodeCommandsTests.cs`. Fail today: no `code` commands.
- [x] T074 [P] [A4] RED (Unit): `CodeLocationCommandsTests.Set_Machine_WritesRightAway_Shared_Saves_AndPick_PicksTheSource`. Fail today: no `set` / `pick`.
- [x] T075 [A4] GREEN: the change verbs in each `Commands/` class, through `SystemFolderRunner.Change` (machine code location and pick through `Read`'s open system, as they take no lock); `CodeCommands.cs` new; registered in `CommandTree`.
- [x] T076 [A4] REFACTOR: the change commands (shared ID / name / description options).

## Phase 7: A5 An agent's edit session

**Goal:** `lock` starts a session and prints its token; commands with the token edit; `unlock` ends it.
**Test on its own:** Core's `SystemSessions` with `FakeEditLockStore` and `FakeClock`; `CliRun` with `--session` and the environment variable.

- [x] T077 [A5] RED (Unit): `SystemSessionsTests.StartEditSession_TakesASessionLockAndGivesItsToken` and `EndEditSession_LetsGoOnlyWithThatToken`. Fail today: no sessions.
- [x] T078 [A5] RED (Unit): `OpenSystemTests.Save_InASession_KeepsTheLockAndRefreshesItsLastActivity`. Fails today: no sessions.
  - *Changed while building:* passed as soon as it compiled, so it's a guard test: T058 already made `Save` keep a session's lock (and `Take` refreshes it).
- [x] T079 [A5] GREEN: `SystemSessions.StartEditSession` / `EndEditSession`; `ISystemSessions` members; `SystemSessionsApi`; `FakeSystemSessions` records sessions (D8).
- [x] T080 [A5] REFACTOR: `SystemSessions`, `EditLock`.
- [x] T081 [P] [A5] RED (Unit): `LockCommandsTests.Lock_PrintsTheSessionToken` and `Unlock_EndsTheSession` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/LockCommandsTests.cs`. Fail today: no `lock` / `unlock`.
- [x] T082 [P] [A5] RED (Unit): `SessionTokenTests.From_PrefersTheOptionThenTheEnvironmentVariable` and `SystemFolderRunnerTests.Change_WithASession_OpensAsThatSession`. Fail today: no `SessionToken`.
- [x] T083 [A5] GREEN: `src/Apps/VizArchitect.App.Cli/Commands/LockCommands.cs`, `Running/SessionToken.cs` (`--session`, then `VIZARCHITECT_SESSION`, the name a constant), `SystemFolderRunner.Change` passes the token; `--session` on change commands.
  - *Changed while building:* Core needs to know which app it runs in to name a one-off command's lock `cli-command` rather than `desktop`, so `VizArchitectCoreOptions.FrontEnd` was added (default: the desktop) and the CLI's `Startup` sets it to `CommandLine` (done during A8).
- [x] T084 [A5] REFACTOR: `LockCommands`, `SessionToken`, `SystemFolderRunner`.

## Phase 8: A6 The desktop goes read-only, and takes over a session

**Goal:** while another app holds the edit lock, the desktop can't change anything and shows a banner naming the holder, with Take Over for a session; the desktop holds the lock while it has unsaved work, refreshing it every 30 seconds.
**Test on its own:** desktop view models over `FakeOpenSystem.LockBy`; headless UI over the same; Core's take-over, heartbeat and watcher with fakes; the real watcher against a temp folder.

- [x] T085 [A6] RED (Unit): `OpenSystemTests.TakeOverEditLock_BreaksASessionsLock_AndRefusesADesktopsOrCommands`. Fails today: no take-over.
- [x] T086 [A6] RED (Unit): `OpenSystemTests.WhileTheDesktopHoldsTheLock_EachHeartbeatRefreshesItsLastActivity` (a `FakeHeartbeat` ticks). Fails today: no heartbeat.
- [x] T087 [A6] RED (Unit): `OpenSystemTests.WhenTheFolderIsTouched_ReReadsTheLock_AndRaisesChangedIfTheHolderChanged` (with `FakeFolderWatcher`). Fails today: no watcher.
- [x] T088 [A6] RED (Unit): `OpenSystemTests.Close_LetsGoOfTheLockAndStopsWatching`. Fails today: no `Close`.
- [x] T089 [A6] GREEN: `OpenSystem.TakeOverEditLock`, `Close`, the 30-second heartbeat (an `IHeartbeat` port, a `PeriodicTimer` in production), `src/Core/VizArchitect.Core/Storage/IFolderWatcher.cs` hooked up on open; `IOpenSystem.TakeOverEditLock` / `Close`; `OpenSystemApi`; `FakeOpenSystem` records them; `AddVizArchitectCore` registers the watcher and heartbeat (D2, D7).
  - *Changed while building:* `IFolderWatcher.Watch(path, touched)` returns a disposable watch rather than raising a `Touched` event, so one watcher serves the system folder and the settings folder; `IHeartbeat.Start(interval, beat)` the same (`PeriodicHeartbeat` in production). The heartbeat refreshes the lock only while it protects unsaved work or a generation run. `TakeOverEditLock` breaks the session's lock and takes it for the desktop, so the agent's next command is told the desktop took over. The CLI's runner closes every system it opens.
- [x] T090 [A6] REFACTOR: `OpenSystem`, `EditLock`.
- [x] T091 [A6] RED (Integration): `FileSystemFolderWatcherTests.Watch_RaisesTouchedOnceAfterFilesInTheFolderAreWritten` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/FileSystemFolderWatcherTests.cs`. Fails today: no watcher.
- [x] T092 [A6] GREEN: `src/Core/VizArchitect.Core/Storage/FileSystemFolderWatcher.cs` (subfolders included; one `Touched` after writes settle).
- [x] T093 [A6] REFACTOR: `FileSystemFolderWatcher`.
- [x] T094 [A6] RED (Unit): `MainWindowViewModelTests.WhenAnotherAppHoldsTheLock_IsReadOnlyAndTheBannerNamesItAndSince` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs`. Fails today: no `IsReadOnly` / `LockBannerText`.
- [x] T095 [A6] RED (Unit): `MainWindowViewModelTests.WhileReadOnly_EditingCommandsAreDisabled_ReadingCommandsAreNot` (Edit System Code Location, Refresh All Code, Find and View items). Fails today: commands ignore the lock.
- [x] T096 [A6] RED (Unit): `ComponentLevelViewModelTests.WhileReadOnly_AddEditRemoveAndLinkingAreOff_OpenExpandAndHideStayOn` (and the same for the World, System and code levels' own edit items, one test each). Fail today: levels ignore the lock.
- [x] T097 [A6] RED (Unit): `MainWindowViewModelTests.TakeOver_AsksFirst_ThenTakesOverTheSession` and `TakeOver_Cancelled_DoesNothing`. Fail today: no Take Over.
- [x] T098 [A6] RED (Unit): `MainWindowViewModelTests.OpeningAnotherSystem_ClosesTheOldOne`. Fails today: the old system is dropped without `Close`.
- [x] T099 [A6] GREEN: `MainWindowViewModel` (`IsReadOnly` from `CanEdit`, `LockBannerText`, `TakeOverCommand`, `CanEditOpenSystem` also needs `!IsReadOnly`, `Close` on replace and window close), `SystemMapViewModel.IsReadOnly`, `MapLevelViewModel.IsReadOnly` (editing menu items, linking, Delete off) and each level's edit commands; banner text in `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`; confirmation text in `DialogText`.
  - *Changed while building:* the read-only check is one `IsReadOnly` (from `CanEdit`) on `MapLevelViewModel`, with a protected `CanEdit()` each level's edit commands check; `SourcePointsOf` is empty while read only, with levels overriding `ItemSourcePointsOf`. `SystemMapViewModel`'s Edit system, Refresh all code and set code location commands are off too. `MainWindowViewModel.CloseOpenSystem()` closes the system when the window closes.
- [x] T100 [A6] REFACTOR: the view models (one `IsReadOnly` check, not one per command).
- [x] T101 [A6] RED (Headless UI): `ReadOnlyTests.WhenAnotherAppHoldsTheLock_TheBannerShowsWithTakeOver_AndEditMenuItemsAreDisabled` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ReadOnlyTests.cs`. Fails today: no banner.
- [x] T102 [A6] RED (Headless UI): `ReadOnlyTests.TakeOver_ConfirmedHidesTheBannerAndEnablesEditing`. Fails today: no Take Over button.
- [x] T103 [A6] GREEN: the banner in `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml` (above the map; text and Take Over button bound to the view model; named controls exposed as constants); the map's hover icons and right-click edit items respect `IsReadOnly` in `Map/MapCanvas*.cs`.
  - *Changed while building:* `MapCanvas` needed no change: its hover icons come from `MapLevelViewModel.SourcePointsOf`, which is empty while read only, and its right-click items are bound to commands that are off while read only.
- [x] T104 [A6] REFACTOR: `MainWindow.axaml`, the canvas checks.

## Phase 9: A7 The desktop reloads outside changes

**Goal:** with nothing unsaved, the desktop shows what another app saves, keeping the user's place.
**Test on its own:** Core with `FakeFolderWatcher` and `FakeSystemFolderStore`; desktop view models and headless UI with `FakeOpenSystem` raising `FolderChanged`.

- [x] T105 [A7] RED (Unit): `OpenSystemTests.WhenTheFolderChanges_WithNoUnsavedWork_ReloadsAndRaisesFolderChanged` and `WithUnsavedWork_KeepsIt`. Fail today: no reload.
- [x] T106 [A7] GREEN: `OpenSystem` reloads on a new stamp with no pending changes and raises `FolderChanged`; `IOpenSystem.FolderChanged`; `OpenSystemApi` (marshals nothing; the app moves to the UI thread); `FakeOpenSystem.RaiseFolderChanged(newSystem)`.
  - *Changed while building:* the reload raises `Changed` first (so every screen reloads, as for any change), then `FolderChanged`. Watcher and heartbeat callbacks run on the thread that opened the system (`OpenSystem` posts them to its `SynchronizationContext`), so both events reach the desktop on its UI thread and no app code marshals anything.
- [x] T107 [A7] REFACTOR: `OpenSystem`.
- [x] T108 [A7] RED (Unit): `SystemMapViewModelTests.OnFolderChanged_ReloadsEveryLevel_AndGoesUpWhenTheShownLevelsItemIsGone` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`. Fails today: `FolderChanged` isn't handled.
  - *Changed while building:* passed as soon as written, so it's a guard test: since T106 raises `Changed` on a reload, the map's existing `Changed` handling already reloads every level and steps up from a level whose item is gone.
- [x] T109 [A7] GREEN: `SystemMapViewModel` handles `FolderChanged` on the UI thread: reloads levels (positions stay, keyed by box), and goes up to the nearest level that exists.
  - *Changed while building:* no code needed (see T108): levels reload on `Changed`, keeping positions and selection by box key, and the map already steps up. `FolderChanged` stays on the Api as designed; the desktop doesn't need to handle it.
- [x] T110 [A7] REFACTOR: `SystemMapViewModel`.
- [x] T111 [A7] RED (Headless UI): `ReloadTests.WhenAnotherAppAddsAComponent_TheMapShowsIt_AndTheOtherBoxesStayPut` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ReloadTests.cs`. Fails today: the map doesn't reload.
  - *Changed while building:* passed as soon as written, so it's a guard test (see T108).
- [x] T112 [A7] GREEN: any canvas wiring T111 still needs (the level reload already redraws).
  - *Changed while building:* none needed; the canvas keeps each box's position by key across a reload.
- [x] T113 [A7] REFACTOR: as needed.

## Phase 10: A8 Both apps share one machine code location

**Goal:** a code location set in one app is used by the other.
**Test on its own:** Core with a `FakeFolderWatcher` on the settings folder and `FakeCodeLocationSettings`.

- [x] T114 [A8] RED (Unit): `OpenSystemTests.WhenTheSettingsFileChanges_ReReadsThisMachinesCodeLocationAndRaisesChanged`. Fails today: the machine code location is read once at open.
- [x] T115 [A8] GREEN: `OpenSystem` watches the settings file's folder (path from options) and re-reads its machine code location on `Touched`.
  - *Changed while building:* the settings folder comes to `OpenSystem` as `OpenSystemPorts.SettingsFolderPath`, set by `AddVizArchitectCore` from the settings file path.
- [x] T116 [A8] REFACTOR: `OpenSystem`.
- [x] T117 [A8] RED (Unit, guard test): `SystemMapViewModelTests.StatusBar_ReReadsTheCodeLocationOnChanged`. Passes as soon as written: the status bar already re-reads on `Changed`.

## Final phase: Polish

- [x] T118 Add `.vizarchitect.lock` to the repo's `.gitignore` (D3).
- [x] T119 Run `/mich-docs-init-component-architecture "VizArchitect.App.Cli" src/Apps/VizArchitect.App.Cli`.
- [x] T120 Apply `architecture/doc-changes.md` to `docs/architecture/` (`services.md`, `service-level-diagram.md`, `external-dependencies.md`, `modules/VizArchitect.Core.md`, `modules/VizArchitect.Core.Api.md`, `modules/VizArchitect.Domain.Common.md`, `components/vizarchitect-app-desktop/conventions.md` and `components.md`).
  - *Changed while building:* also updated the headless UI suite's doc (`test-suites/headless-ui-tests/architecture.md`), which named the fakes' old project.
- [x] T121 Run `/mich-docs-init-domain-concept "Edit Lock" Storage`, and apply the request's other **Domain changes** (System Folder, Code Location, System, Component, Build Unit, External System, Integration, Actual State, External Package; `README.md`) and the product note (discovery Q44).
- [x] T122 Run the full suite: `dotnet test VizArchitect.sln`.
- [x] T123 Check by hand on `sample_systems/MiRead`: `describe`, `component list`, `map show --scope component:core`, `lock`, a `component add` with the token while the desktop is open (it goes read-only, shows the change), `unlock`, then delete the added component.
  - *Changed while building:* run on a scratch copy of `sample_systems/MiRead`, so the real folder isn't touched. Every command-line step worked: `describe` (31 commands), `component list --text`, `map show --scope component:core` (12 boxes, 64 lines with breakdowns), `lock` (lock file written as `cli-session`), a `component add` outside the session refused as `locked` naming the session, the same add with `VIZARCHITECT_SESSION` saved, `unlock` removed the lock file, `component remove` left no lock behind, and bad command lines answered `usage` with exit 2. The desktop half (open at the same time: read-only banner, then showing the change) couldn't be driven from the terminal; it's covered by `ReadOnlyTests` and `ReloadTests` (headless UI) and is left for a person to try. It surfaced T124–T126.
- [x] T124 RED (Unit): `AnswerWriterTests.Fail_WritesQuotesApostrophesAndAngleBracketsAsTheyAre` in `tests/Apps/VizArchitect.App.Cli.Tests/Output/AnswerWriterTests.cs`. Fails today: messages are written with `\u0022`, `\u0027` and `\u003C` escapes (found during T123).
- [x] T125 GREEN: `AnswerWriter` writes JSON with `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`: the answer goes to a terminal or an agent, never into HTML.
- [x] T126 REFACTOR: `AnswerWriter`.
- [x] T127 RED (Unit): `OpenSystemTests.Close_InASession_KeepsTheLockUntilTheSessionEnds` in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs`. Failed: `Close` let go of any editor's lock, so the CLI, which closes the system after every command, ended the session after each one (reported after the run).
- [x] T128 GREEN: `OpenSystem.Close` lets go only when the editor isn't a session; a session keeps the lock until `unlock` (or it lapses). Doc comments on `OpenSystem.Close`, `IOpenSystem.Close` and the runner, and the Core module doc, updated.
- [x] T129 REFACTOR: none needed (one condition). Checked by hand on a copy of `sample_systems/MiRead`: the lock file stays through every session command and goes only on `unlock`.

## Dependencies

```mermaid
flowchart LR
  S[Setup T001–T005] --> F[Foundational T006–T018]
  F --> A1
  F --> A2
  F --> A3
  A3 --> A4
  A2 --> A4
  A4 --> A5
  A4 --> A6
  A6 --> A7
  A6 --> A8
  A1 & A5 & A7 & A8 --> P[Polish]
```

- A3 brings the folder stamp that A4's `Apply` uses; A4 brings the edit lock that A5 and A6 build on;
  A6 brings the folder watcher that A7 and A8 use.

## Parallel examples

- **A3:** the CLI read-command REDs T033–T040 touch different test files and can be written together; T027/T028 (Core) alongside T031 (`ScopeText`).
- **A4:** T068–T074 (one test file per command group) together after T066.
- **A5:** T081 and T082 together.
- **A6:** Core (T085–T093) alongside the desktop view model REDs (T094–T098) once T061's fakes exist.
- **A1, A2, A3** can run side by side after Foundational.

## Implementation strategy

1. **First increment: Setup, Foundational, A1, A2, A3.** A read-only command-line app: an agent can
   learn the commands and read everything the map shows. Safe to use next to the desktop at once.
2. **A4 + A5:** agents can change systems, under the edit lock, in sessions.
3. **A6 + A7:** the desktop respects the lock (read-only, banner, Take Over) and shows the agent's
   changes live.
4. **A8, then Polish.**

Commit after each increment; run the full suite at each.

## Report

- **Total tasks:** 129 (T124–T126 added from the hand check in T123; T127–T129 from a bug reported after the run).
- **Per action:** Setup 5, Foundational 13, A1 3, A2 5, A3 16, A4 34, A5 8, A6 20, A7 9, A8 4, Polish 12.
- **Test suites:** every suite's **When to use** is filled in; none is missing or `TBD`.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking (planning):**
- C2: `ScopeText`, `SessionToken`, `IClock` and the settings-folder watcher had no tasks; T031–T032,
  T082–T083, T043/T047 and T114–T115 added. `EditLockHolder` added to T061.
- C5: the edit lock file and `FolderCheck` change are Storage code, so they got Integration REDs
  (T049, T050); the read-only menus and the reload change what the map shows, so they got Headless
  UI REDs (T101, T102, T111).
- C4: T117 is a guard test (the status bar already re-reads on `Changed`); it's marked so.
- C3: the heartbeat port (`IHeartbeat`, T089) isn't drawn in the class diagram; it traces to D7's
  30-second refresh, as the way to test it.

**Checked again after building:**
- C2: the classes added while building (`CommandCall`, `OptionalText`, `LinkText`, `CliCommand`,
  `ItemOptions`, `OpenSystemPorts`, `Editor`, `FrontEnd`, `StampedSystem`, `PeriodicHeartbeat`, the
  extra output records) are each recorded under the task that needed them.
- C3: T124–T126 trace to the request's "Readable by an agent" requirement, found during T123.
- C4: T078, T108 and T111 passed as soon as written, because earlier GREEN tasks (T058, T106)
  already built what they check; each is now marked a guard test. T124 is a RED before T125, with
  T126 after it.
- C5: T124 names its suite (Unit), the suite whose When to use covers the CLI's output mapping.
