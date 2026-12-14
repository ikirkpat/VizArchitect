# Tasks: Comments on a plan

**Spec:** [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: notes have their own write path; D2: check and retry; D3: one read per view; D4: each app
finds its author; D5: a ready-made Avalonia Markdown control).

**Test commands**

| What | Command |
|---|---|
| Focused, Core unit suite | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Focused, Core integration suite | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Focused, CLI unit suite | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Focused, desktop unit suite | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Focused, headless UI suite | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class or Class.Test>"` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Shared test setup.**
- Core unit tests build threads in memory with `PlanThreads.Empty` and the Feedback records, and
  use the new `FakePlanNoteStore` and `FakeNoteAuthorFinder` (T012, T013) next to the existing
  `FakeSystemFolderStore` and `FakeClock` in `tests/Core/VizArchitect.Core.Tests/Fakes/`.
- Core integration tests write real plan files in a `TempFolder`, like
  `JsonSystemFolderStorePlanTests`.
- CLI and desktop tests use `FakeOpenSystem` (`tests/Apps/VizArchitect.App.Fakes/`), which gains
  in-memory threads in `FakeOpenSystem.Comments.cs` (T014).
- "The sample plan" means the plan `FakePlans` already opens, with component Orders (changed) and
  component Billing (unchanged) on the System level and a line from Orders to Billing with a
  pattern.

**Suites used** (from each suite's **When to use**).
- **Unit**: `Planning/Feedback/`, `PlanNotes`, `OpenSystem`, `OpenSystemApi`, `ThreadMapper`;
  the CLI's commands, `ScopeText`, `OutputMapper` and `GitNoteAuthorFinder`; the desktop's view
  models, `PlanItemRefs`, `GitNoteAuthorFinder` and `CommentMarkerLayout`.
- **Integration**: `JsonPlanNoteStore`, `PlanFileRetry`, `JsonSystemFolderStore.WritePlan` (all in
  Core's `Storage/`).
- **Headless UI**: one test per desktop action that adds a menu item or dialog, or changes what
  the map shows (A3, A6, A7, A8, A9, A10).
- **Not used:** release (the Markdown control is a NuGet package that `dotnet build` packages
  normally; git isn't shipped). Performance: a thread read resolves each thread's few targets by
  ID or `CodeIndex` lookup, and a plan save rereads one small file; neither grows with the size of
  the system. `ProcessGitConfig` (starts a real `git`) fits no suite's When to use; it's checked by
  hand in T143.

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` on branch `020-plan-comments` and note any test already failing, so later failures can be told apart from it.
- [x] T002 (D5) Pick a Markdown control package that supports Avalonia 12.2 and add it. Chosen: **Markdown.Avalonia.Tight 12.0.2** (MIT; needs Avalonia ≥ 12.0.0; brings ColorDocument.Avalonia and ColorTextBlock.Avalonia 12.0.2; keeps Avalonia at 12.2.0). Added to `Directory.Packages.props` and `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj`; `dotnet build VizArchitect.sln` passes with no new warnings. A headless trial drew a heading, bold, italic, inline code, a list, a link, a code block and a quote with the Fluent theme and no extra style include. The control is `Markdown.Avalonia.MarkdownScrollViewer` (`Markdown` property); it has its own scroll viewer, and its heading and code block sizes will need styling to fit the thread panel (T095).

## Phase 2: Foundational

Shapes every action uses. They hold data only, so they need no RED task; the phase ends with a
suite run.

- [x] T003 [P] Add the Feedback records in `src/Core/VizArchitect.Core/Planning/Feedback/`: `NoteAuthor.cs` (`Name`, `IsAgent`), `Note.cs` (`Id`, `Text`, `Author`, `WrittenAt`, `EditedAt?`), `NoteLine.cs` (`From`, `To` as `PlanItemRef`, `PatternId?`), `NoteTarget.cs` (`Item` or `Line`, with `ForItem`/`ForLine`), `ThreadPlace.cs` (`Targets`, `Inside?`, `IsInsideWorld`, with `OnItems`/`InsideOf`/`InsideWorld`), `NoteThread.cs` (`Id`, `Place`, `Comment`, `Replies`). Doc comments in domain words (thread, comment, reply, note).
- [x] T004 [P] Add the Core.Api shapes in `src/Core/VizArchitect.Core.Api/`, exactly as `architecture/core/api-contract.md` "Shapes": `NoteAuthorDto.cs`, `NoteLineRef.cs`, `NoteTargetRef.cs` (`ForItem`, `ForLine`), `ThreadPlaceDto.cs` (`OnItems`, `InsideOf`, `InsideWorld`), `ThreadViewRef.cs`, `ThreadFilter.cs`, `NoteDto.cs`, `ThreadDto.cs`.
- [x] T005 [P] Add `src/Core/VizArchitect.Core.Api/INoteAuthorFinder.cs`: `NoteAuthorDto AuthorFor(string? codeLocationPath)`, documented as implemented by each app, never throwing, falling back to the login name.
- [x] T006 [P] Add the thread file shapes in `src/Core/VizArchitect.Core/Storage/`: `ThreadFileDocument.cs` (id, place: targets, inside, insideWorld, notes), `NoteFileDocument.cs` (id, text, authorName, authorIsAgent, writtenAt, editedAt), `NoteTargetFileDocument.cs` (an item as `PlanItemFileDocument`-style ref, or a line: from, to, patternId). Add `Threads` (`List<ThreadFileDocument>?`, omitted when null) to `PlanFileDocument.cs`.
- [x] T007 Run `dotnet test VizArchitect.sln`; only the T001 failures may fail.

## Phase 3: A1. Find the author (request 1)

**Goal:** every note an app writes is stamped with the app's author (git email of the code
location, then global git email, then login name; agent from the CLI, person from the desktop)
and the time. **Test on its own:** each app's `GitNoteAuthorFinder` with a fake `IGitConfig`
returns the right author; Core refuses to start without a finder.

### Core: the port is required (D4)

- [x] T008 [A1] RED: Unit, `VizArchitectCoreOptionsTests.NoteAuthorFinder_IsNullByDefault` and `ServiceCollectionExtensionsTests.AddVizArchitectCore_WithoutNoteAuthorFinder_ThrowsArgumentException` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/`. Fails today: the option doesn't exist.
- [x] T009 [A1] RED: Integration, `AddVizArchitectCoreTests.AddVizArchitectCore_RegistersTheAppsNoteAuthorFinder` in `tests/Core/VizArchitect.Core.IntegrationTests/ApiAdapters/AddVizArchitectCoreTests.cs`: the resolved `INoteAuthorFinder` is the instance set on the options. Fails today: nothing registers it.
- [x] T010 [A1] GREEN: Add `INoteAuthorFinder? NoteAuthorFinder` to `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs`; in `ServiceCollectionExtensions.cs` throw `ArgumentException` when it's null and register it as a singleton. Update every existing test or startup that calls `AddVizArchitectCore` to set a finder (Core integration tests: a fixed `NoteAuthorDto`).
- [x] T011 [A1] REFACTOR: Tidy the options' doc comments (say it's the one port the app supplies); re-run the Core unit and integration suites.

### Core: test fakes

- [x] T012 [P] [A1] Add `tests/Core/VizArchitect.Core.Tests/Fakes/FakeNoteAuthorFinder.cs`: returns a set `NoteAuthorDto`, records the code location paths it was asked for.
- [x] T013 [P] [A1] Add `tests/Core/VizArchitect.Core.Tests/Fakes/FakePlanNoteStore.cs`: implements `IPlanNoteStore` (added in T034) over a dictionary of plan file path → `PlanThreads`, records each `Update` call's file. (Write it together with T034 if the interface isn't there yet.)
- [x] T014 [P] [A1] Add `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.Comments.cs`: an in-memory thread list; `Threads`, `Thread`, `ThreadsOn` return from it; `StartThread`, `Reply`, `EditNote`, `RemoveNote` record into `NoteWrites` and change the list; `RaiseNotesChanged(threads)` replaces the list and raises `NotesChanged`. Members are added as each action adds them to `IOpenSystem` (A3–A9).

### Command-line app finder

- [x] T015 [P] [A1] RED: Unit, `GitNoteAuthorFinderTests` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/GitNoteAuthorFinderTests.cs`, with a scripted `IGitConfig`: `AuthorFor_RepoHasEmail_UsesItAsAgent`, `AuthorFor_NoRepoEmail_UsesGlobalEmail`, `AuthorFor_NoCodeLocation_AsksGlobalOnly`, `AuthorFor_NoEmailAnywhere_UsesLoginName`, `AuthorFor_GitThrows_UsesLoginName`. Every result has `IsAgent: true`. Fails today: the classes don't exist.
- [x] T016 [A1] GREEN: Add `src/Apps/VizArchitect.App.Cli/Running/IGitConfig.cs` (`string? UserEmail(string? folder)`), `ProcessGitConfig.cs` (runs `git -C <folder> config user.email`, or `git config --global user.email` when folder is null; 2 s timeout; returns null on a missing git, non-zero exit, timeout or blank output) and `GitNoteAuthorFinder.cs` (repo, then global, then `Environment.UserName`; `IsAgent: true`).
- [x] T017 [A1] GREEN: In `src/Apps/VizArchitect.App.Cli/Startup.cs` set `options.NoteAuthorFinder = new GitNoteAuthorFinder(new ProcessGitConfig())`.
- [x] T018 [A1] REFACTOR: Tidy the CLI finder (one private method for "first email found"); re-run the CLI unit suite.

### Desktop finder

- [x] T019 [P] [A1] RED: Unit, `GitNoteAuthorFinderTests` in `tests/Apps/VizArchitect.App.Desktop.Tests/Launching/GitNoteAuthorFinderTests.cs`: the same five cases as T015, each with `IsAgent: false`. Fails today: the classes don't exist.
- [x] T020 [A1] GREEN: Add `src/Apps/VizArchitect.App.Desktop/Launching/IGitConfig.cs`, `ProcessGitConfig.cs` and `GitNoteAuthorFinder.cs` (a second copy of the CLI's, per D4, with `IsAgent: false`).
- [x] T021 [A1] GREEN: In `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` set `options.NoteAuthorFinder = new GitNoteAuthorFinder(new ProcessGitConfig())`; set a fixed finder in `tests/Apps/VizArchitect.App.Desktop.UiTests/TestAppBuilder.cs` if it calls `AddVizArchitectCore`.
- [x] T022 [A1] REFACTOR: Tidy the desktop finder the same way as T018; re-run the desktop unit suite.

The Core side of the flow (author found once per open system, note stamped with `IClock.Now`) is
tested with the first note write in A3 (T041, T042).

## Phase 4: A2. Look up a comment's nodes (request 3, 4)

**Goal:** each thread's targets are looked up in the planned view as it stands now; a thread with
none found is left out but kept. **Test on its own:** `ThreadResolverTests` over a planned system
and code index built in memory.

- [x] T023 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_SystemLevelItems_FoundById` in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/ThreadResolverTests.cs`: a thread on a component, a build unit, an external system and a package group of a planned system; all four are found. Fails today: `ThreadResolver` doesn't exist.
- [x] T024 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_CodeBoxAndPackage_FoundByOwnerAndKey`: a thread on a type (`ForBox`) and an external package, both in the `CodeIndex`; both found. Fails today: no resolver.
- [x] T025 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_FlowStep_FoundInItsMembersPlannedFlow`: a thread on a decision step (`ForFlowStep(member, key)`); found. Fails today: no resolver.
- [x] T026 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_Line_FoundWhenBothEndsAndALinkRollUpToThePattern`, `…_Line_NotFoundWhenNothingLeftBetweenTheEnds`, `…_Line_NotFoundForAnotherPattern` (Q8: a rolled-up line by its two boxes and pattern, through `IntegrationCatalog.RollUpFor`). Fails today: no resolver.
- [x] T027 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_MovedItem_NotFoundUnderItsOldName` and `…_MovedBack_FoundAgain` (request 4.3, Q9). Fails today: no resolver.
- [x] T028 [P] [A2] RED: Unit, `ThreadResolverTests.FoundTargets_RemovedItemStillDrawn_IsFound` (a plan-removed component the planned view still shows in red). Fails today: no resolver.
- [x] T029 [P] [A2] RED: Unit, `ThreadResolverTests.Resolve_SomeTargetsFound_KeepsOnlyThose`, `…_NoneFound_LeavesThreadOut`, `…_InsideThread_FoundWhenItsScopeIs`, `…_InsideWorld_AlwaysFound`. Fails today: no resolver.
- [x] T030 [A2] GREEN: Add `src/Core/VizArchitect.Core/Planning/Feedback/ThreadResolver.cs` over a `PlannedSystem` (shown) and `CodeIndex`: `FoundTargets(thread)` and `Resolve(threads)` returning each thread with only its found targets, leaving out threads with none (inside: scope found; world: always). Normalize a build unit named as a code box to `ForBuildUnit` before looking up.
  - *Changed:* Core's `PlanItemRef` can't name a build unit as a code box, so the normalizing happens where the Api ref is mapped (`PlanMapper.ToDomain`, used by `ThreadMapper`). The resolver also exposes `Finds(target)` and `FindsItem(item)` for `StartThread`'s check.
- [x] T031 [A2] REFACTOR: Split the per-kind lookups into small private methods matching the `look-up-targets` flow's branches; re-run the Core unit suite.

## Phase 5: A3. Start a thread (request 5–8, 17)

**Goal:** an architect (any node, line, selection or empty space) or an agent (`comment add`)
starts a thread, saved straight away without the edit lock. **Test on its own:** in the CLI,
`comment add component:orders --message "Why?"` then read the plan file's `threads`; in the
desktop, right-click Orders → Comment → type → OK, and a marker appears (needs A6 for the marker;
until then check `FakeOpenSystem.NoteWrites`).

### Domain rule

- [x] T032 [P] [A3] RED: Unit, `PlanThreadsTests` in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/PlanThreadsTests.cs`: `Start_AddsThreadWithTheCommentAndNoReplies`, `Start_GivesThreadAndNoteNewIdsUniqueInThePlan` (`t-` / `n-` + 8 hex, valid `ItemId`s), `Start_BlankText_ThrowsBlankNoteReason`, `Start_ReturnsANewInstanceAndLeavesTheOldOneAlone`. Fails today: `PlanThreads` doesn't exist.
- [x] T033 [A3] GREEN: Add `src/Core/VizArchitect.Core/Planning/Feedback/PlanThreads.cs`: immutable, `Empty`, `All`, `Start(place, note)`; reason constants `BlankNoteReason`, `NoSuchThreadReasonFormat`, `NoSuchNoteReasonFormat`, `NotYourNoteReason`; ID making from an injectable random source so tests can pin IDs.
  - *Changed:* `PlanThreads.Start` takes the text, author and time rather than a ready note, because it makes the thread and note IDs (from an injectable `Random`, through `UsingIds`).

### Storage (D2)

- [x] T034 [A3] Add `src/Core/VizArchitect.Core/Storage/IPlanNoteStore.cs` (`Task<PlanThreads> ThreadsIn(string planFile)`, `Task Update(string planFile, Func<PlanThreads, PlanThreads> change)`).
- [x] T035 [P] [A3] RED: Integration, `JsonPlanNoteStoreTests` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonPlanNoteStoreTests.cs`: `ThreadsIn_FileWithoutThreads_IsEmpty`, `Update_StartsAThread_ThreadsInReadsItBack` (every field round-trips, line targets and inside places included), `Update_LeavesThePlanPartOfTheFileAlone`. Fails today: no store.
- [x] T036 [P] [A3] RED: Integration, `PlanFileRetryTests` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/PlanFileRetryTests.cs`: `Update_FileChangedBetweenReadAndWrite_RetriesOnTheNewContent` (a hook writes another thread mid-update; both threads end up in the file), `Update_FileKeepsChanging_FailsAfterFiveTriesWithIOException` (message "… is being written by another app; try again."), `Update_WritesThroughSafeFileWriter` (no temp file left). Fails today: no retry class.
- [x] T037 [A3] GREEN: Add `src/Core/VizArchitect.Core/Storage/ThreadFiles.cs` (`ToDocument`, `FromDocument` between `PlanThreads` and `ThreadFileDocument`s).
- [x] T038 [A3] GREEN: Add `src/Core/VizArchitect.Core/Storage/PlanFileRetry.cs`: read the file and its stamp, apply the change to the document, check the stamp again, write with `SafeFileWriter`, start over if it moved, up to 5 tries, then `IOException`. Expose a test seam for "between read and write".
- [x] T039 [A3] GREEN: Add `src/Core/VizArchitect.Core/Storage/JsonPlanNoteStore.cs` (`ThreadsIn` reads `PlanFileDocument.Threads`; `Update` goes through `PlanFileRetry`, changing only `Threads`). Register it as `IPlanNoteStore` in `ServiceCollectionExtensions.cs`.
- [x] T040 [A3] REFACTOR: Tidy `ThreadFiles` and `PlanFileRetry` (names in domain words, no duplicated JSON options with `JsonSystemFolderStore`); re-run the Core integration suite.

### Editing: `PlanNotes` (D1)

- [x] T041 [P] [A3] RED: Unit, `PlanNotesTests` in `tests/Core/VizArchitect.Core.Tests/Editing/PlanNotesTests.cs` with `FakePlanNoteStore`, `FakeNoteAuthorFinder`, `FakeClock`: `Start_SavedPlan_UpdatesTheStoreWithTheNewThread` (assert the store's `Update` was for the plan file and the resulting `PlanThreads` holds the comment), `Start_StampsAuthorAndNow`, `Start_RaisesNotesChanged`, `Start_FindsTheAuthorOnceForTheOpenSystem` (two starts, finder asked once, with the code location in use). Fails today: `PlanNotes` doesn't exist.
- [x] T042 [P] [A3] RED: Unit, `OpenSystemTests.StartThread_DoesNotRaiseChangedOrAddUnsavedWork` and `OpenSystemTests.StartThread_WhileAnotherAppHoldsTheEditLock_Works` in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemNotesTests.cs`. Fails today: `OpenSystem` has no `Notes`.
- [x] T043 [A3] GREEN: Add `src/Core/VizArchitect.Core/Editing/PlanNotes.cs` (`Threads`, `Start`, `UsePlanFile(planFile, isSaved)`, `NotesChanged`; author kept after the first lookup). Give `OpenSystem.cs` a `Notes` property built with `IPlanNoteStore`, `INoteAuthorFinder` and `IClock` (add the two ports to `OpenSystemPorts.cs`), and call `UsePlanFile` on `OpenPlan`, `OpenPlanFile`, `ClosePlan` and plan start/attach. On a plan's open, read its threads from the store.
- [x] T044 [A3] REFACTOR: Tidy `PlanNotes` (one private "write" helper that every later write reuses); re-run the Core unit suite.

### Api: `StartThread` and the snapshot

- [x] T045 [P] [A3] RED: Unit, `OpenSystemApiNotesTests` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiNotesTests.cs`: `StartThread_NoPlanOpen_ThrowsDomainRuleException`, `StartThread_ATargetNotInThePlan_ThrowsNamingIt_AndWritesNothing`, `StartThread_BuildUnitNamedAsCodeBox_IsSavedAsForBuildUnit`, `StartThread_RaisesNotesChangedNotChanged`, `StartThread_InsideWorld_IsSaved`. Fails today: no `StartThread`.
- [x] T046 [A3] GREEN: Add `StartThread` and `NotesChanged` to `src/Core/VizArchitect.Core.Api/IOpenSystem.cs`; implement in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs` (plan check, normalize, resolve every target on the snapshot with `ThreadResolver`, then `PlanNotes.Start`; pass `NotesChanged` on). Give `ReadSnapshot.cs` the threads `PlanNotes` held, retaken on every `Changed` and `NotesChanged`. Add `StartThread` and `NotesChanged` to `FakeOpenSystem.Comments.cs` and to any other `IOpenSystem` implementation.
- [x] T047 [A3] REFACTOR: Move DTO ↔ domain conversion for places and targets into `src/Core/VizArchitect.Core/ApiAdapters/ThreadMapper.cs` (`PlaceOf(ThreadPlaceDto)`), keeping `OpenSystemApi` thin; re-run the Core unit suite.
  - *Changed:* `ThreadResolver.Normalized(place)` names each code node by its kind in the code, and `StartThread` stores the normalized place. A front end (the desktop on a code level, the CLI) may not know a node's exact kind, and Core's refs compare kinds, so this keeps every app's refs the same.

### Command-line app: `comment add`

- [x] T048 [P] [A3] RED: Unit, `ScopeTextTests.NoteTarget_LineText_ReadsPatternAndEnds` (`line:rest-api:component:orders->component:billing`), `ScopeTextTests.NoteTarget_BoxText_ReadsAPlanItemRef`, `ScopeTextTests.NoteTarget_BadLine_IsAUsageError` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/ScopeTextTests.cs`. Fails today: `ScopeText` has no line targets.
- [x] T049 [P] [A3] RED: Unit, `CommentCommandsTests` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/CommentCommandsTests.cs`: `Add_OneTarget_StartsAThreadOnIt` (assert `FakeOpenSystem.NoteWrites` holds `StartThread(OnItems([orders]), "Why?")` and the answer is `{}`), `Add_SeveralTargets_StartsOneThreadOnAll`, `Add_Inside_OnTheOneBox`, `Add_InsideWithNoTarget_IsOnTheWorldView`, `Add_NoTargetWithoutInside_IsAUsageFailure`, `Add_InsideWithTwoTargets_IsAUsageFailure`, `Add_NoPlan_IsARuleFailure`, `Add_BlankMessage_IsARuleFailure`, `Add_WhileTheEditLockIsHeldByAnother_IsNotLocked`, `Add_TakesNoSession`. Fails today: no `comment` group.
- [x] T050 [P] [A3] RED: Unit, `SystemFolderRunnerTests.ChangeNotes_OpensTheNamedPlan_RunsTheWrite_DoesNotSaveOrTakeTheLock` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs`. Fails today: no `ChangeNotes`.
- [x] T051 [P] [A3] RED: Unit, `CommandTreeTests.Tree_HasCommentGroupWithItsSixVerbs` in `tests/Apps/VizArchitect.App.Cli.Tests/CommandTreeTests.cs`. Fails today: no group.
  - *Changed:* the test lists the verbs built so far (`add` now); each later verb task adds its name until all six are there.
- [x] T052 [A3] GREEN: Add line and note-target parsing to `src/Apps/VizArchitect.App.Cli/Running/ScopeText.cs` (`NoteTargetOf(text)`, `PlaceOf(targets, inside)`).
  - *Changed:* `NoteTargetOf` also takes the system ID (for `system`) and a code-kind lookup (as `ParseLinkEnd` does), and `Format(NoteTargetRef)` writes a target back.
- [x] T053 [A3] GREEN: Add `ChangeNotes(call, write, answer)` to `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs`, shaped like `ChangeThisMachine`: open system and named plan, run the write, print, close; no `Save`, no lock, no `--session`.
- [x] T054 [A3] GREEN: Add `src/Apps/VizArchitect.App.Cli/Commands/CommentCommands.cs` with `Build()` and `BuildAdd()`; add it to `CommandTree.cs`; add `Message`, `Inside` to `OptionNames.cs`; add `CommandFailures.Notes` (usage, rule, folder, disk; never locked) to `CommandFailures.cs`; add the group, verb, options and result texts to `src/Apps/VizArchitect.App.Cli/Text/CliText.cs`.
- [x] T055 [A3] REFACTOR: Tidy `CommentCommands` (shared `--message` option builder for later verbs); re-run the CLI unit suite.

### Desktop: Comment in every menu

- [x] T056 [P] [A3] RED: Unit, `PlanItemRefsTests.NoteTargetOf_Box_*` (component, build unit, code box, package, flow decision step gives `ForFlowStep`, member-use step gives its used member) and `PlanItemRefsTests.NoteLineOf_Line_GivesBothBoxesAndThePatternId` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanItemRefsTests.cs`. Fails today: no such methods.
- [x] T057 [P] [A3] RED: Unit, `CommentMenuTests` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CommentMenuTests.cs`: `BoxItems_PlanOpen_HasComment`, `BoxItems_NoPlan_HasNoComment`, `LineItems_PlanOpen_HasComment`, `SelectionItems_PlanOpen_HasComment`, `MapItems_PlanOpen_HasComment`, `BoxItems_ReadOnly_StillHasComment` (no `CanEdit()` check). Fails today: no `CommentMenu`.
- [x] T058 [P] [A3] RED: Unit, `MapLevelViewModelTests.CommentOnSelection_StartsOneThreadOnEverySelectedBoxAndLine`, `…_CommentOnEmptySpace_StartsAnInsideThreadOnTheScope`, `WorldLevelViewModelTests.CommentOnEmptySpace_StartsAThreadInsideTheWorld`, `MethodFlowLevelViewModelTests.CommentOnEmptySpace_IsInsideTheMember`, `MapLevelViewModelTests.Comment_DialogCancelled_WritesNothing`, `MapLevelViewModelTests.Comment_StartFails_ShowsTheError` (with `ScriptedDialogService` and `FakeOpenSystem`). Fails today: no comment command.
- [x] T059 [P] [A3] RED: Unit, `CommentDialogViewModelTests.Ok_BlankText_IsDisabled` and `…_Ok_KeepsTheText` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CommentDialogViewModelTests.cs`. Fails today: no view model.
- [x] T060 [P] [A3] RED: Headless UI, `CommentTests.CommentOnABox_SavesAThreadOnIt` in `tests/Apps/VizArchitect.App.Desktop.UiTests/CommentTests.cs`: open the sample plan, right-click Orders, choose Comment, type "Why?", OK; `FakeOpenSystem.NoteWrites` holds the start on Orders, and the window title has no `*`. Fails today: no Comment menu item.
- [x] T061 [P] [A3] RED: Headless UI, `CommentTests.CommentOnEmptySpace_SavesAnInsideThread` and `CommentTests.CommentOnASelection_SavesOneThreadOnAll` (box + line selected with CTRL+click). Fails today: no Comment item.
- [x] T062 [A3] GREEN: Add `NoteTargetOf(box)` and `NoteLineOf(line)` to `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanItemRefs.cs` (pattern ID from `IOpenSystem.IntegrationPatterns`).
  - *Changed:* `NoteTargetOf(box, itemOnLevel)` takes the item the level names the box by (from `PlanItemOf`), since a box alone doesn't know its component; `NoteLineOf(line, from, to, patterns)` takes both ends' items.
- [x] T063 [A3] GREEN: Add `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentDialogViewModel.cs`, `src/Apps/VizArchitect.App.Desktop/Views/CommentDialog.axaml(.cs)` (multi-line text box, OK disabled while blank), `AskComment(vm)` on `Dialogs/IDialogService.cs` and `AvaloniaDialogService.cs`, and the scripted answer on `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs`. Add `Comment` and the dialog title to `Text/MapText.cs` / `Text/DialogText.cs`.
  - *Changed:* `IDialogService.AskComment()` returns the text, or null when backed out, instead of taking a view model: the desktop conventions say the dialog interface depends on nothing. `AvaloniaDialogService` makes the `CommentDialogViewModel`.
- [x] T064 [A3] GREEN: Add `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentMenu.cs` (`BoxItems`, `LineItems`, `SelectionItems`, `MapItems`; only while a plan is open). In `MapLevelViewModel.cs` add `ThreadView` and `TargetOf(box)` / `TargetOf(line)`, override `ThreadView` in `WorldLevelViewModel`, `SystemLevelViewModel`, `ComponentLevelViewModel`, `CodeLevelViewModel`, `MethodFlowLevelViewModel`, and append the comment items to `BoxMenuItems`, `LineMenuItems`, `SelectionMenuItems` and `MapMenuItems`. The command asks with `AskComment`, then calls `IOpenSystem.StartThread` (A6 moves this into `CommentThreadsViewModel.Start`); errors go to `ShowError`.
  - *Changed:* `CommentMenu` gives `WithSelectionItem(items)` / `WithInsideItem(items)` and owns the two commands. `MapMenuItems` is now built by `MapLevelViewModel` from each level's `LevelMapMenuItems`. A method flow's lines take no comments (they join steps, not links).
- [x] T065 [A3] REFACTOR: Tidy `CommentMenu` (one place that builds the place from the selection); re-run the desktop unit and headless UI suites.

## Phase 6: A4. Read a thread (request 16)

**Goal:** the agent reads one thread, comment first, every note with ID, author, time, edited
time and text. **Test on its own:** `comment show t-…` after a `comment add`.

- [x] T066 [P] [A4] RED: Unit, `OpenSystemApiNotesTests.Thread_ReturnsCommentAndRepliesInOrder`, `…_Thread_OnlyFoundTargetsInPlace`, `…_Thread_OutOfDate_ThrowsNoSuchThread`, `…_Thread_Unknown_ThrowsNoSuchThread`, `…_Thread_NoPlanOpen_Throws`. Fails today: no `Thread` read.
- [x] T067 [P] [A4] RED: Unit, `ThreadMapperTests.ThreadOf_SetsIsMineWhenNameAndAgentFlagMatchTheAppsAuthor`, `…_IsMineFalseForSameEmailOtherKind` (Q24) in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/ThreadMapperTests.cs`. Fails today: no `ThreadOf`.
- [x] T068 [P] [A4] RED: Unit, `OutputMapperThreadTests.ThreadOf_PrintsTargetsAsTextAndNotesInOrder` (line target as `line:<pattern>:<from>-><to>`, `insideWorld`, `editedAt` omitted when null) in `tests/Apps/VizArchitect.App.Cli.Tests/Output/OutputMapperThreadTests.cs`. Fails today: no thread output.
- [x] T069 [P] [A4] RED: Unit, `CommentCommandsTests.Show_PrintsTheThread` and `CommentCommandsTests.Show_UnknownThread_IsARuleFailure`. Fails today: no `show` verb.
- [x] T070 [A4] GREEN: Add `ThreadOf(thread, appAuthor)` to `ThreadMapper.cs`; add `Thread(threadId)` to `IOpenSystem.cs`, `OpenSystemApi.cs` (from the snapshot, resolved) and `FakeOpenSystem.Comments.cs`.
- [x] T071 [A4] GREEN: Add `SingleThreadOutput.cs`, `ThreadOutput.cs`, `NoteOutput.cs`, `AuthorOutput.cs` in `src/Apps/VizArchitect.App.Cli/Output/`, `OutputMapper.ThreadOf`, the target-to-text writer in `ScopeText`, the thread fields in `Commands/ResultFields.cs`, and `BuildShow()` in `CommentCommands.cs` (through `SystemFolderRunner.Read`).
- [x] T072 [A4] REFACTOR: Tidy the output records and mapper; re-run the Core and CLI unit suites.

## Phase 7: A5. List threads (request 15)

**Goal:** the agent lists the plan's threads: ID, targets found, inside or world, comment author,
reply count, last reply's author; filtered by `--on` or `--waiting`; out-of-date ones left out.
**Test on its own:** `comment list`, `comment list --on component:orders`, `comment list --waiting`.

- [x] T073 [P] [A5] RED: Unit, `ThreadFiltersTests` in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/ThreadFiltersTests.cs`: `Match_NoFilter_AllOldestFirst`, `Match_On_OnlyThreadsWithThatTargetFound`, `Match_OnBuildUnitNamedAsCodeBox_MatchesForBuildUnit`, `Match_Waiting_OnlyThreadsWhoseLastNoteIsNotAnAgents`, `Match_OnAndWaiting_Both`. Fails today: no `ThreadFilters`.
  - *Changed:* `Match_OnBuildUnitNamedAsCodeBox_MatchesForBuildUnit` became `OpenSystemApiNotesTests.Threads_OnBuildUnitNamedAsCodeBox_MatchesForBuildUnit`: Core's own refs can't name a build unit as a code box, so the normalizing is tested where the Api ref is mapped.
- [x] T074 [P] [A5] RED: Unit, `OpenSystemApiNotesTests.Threads_LeavesOutOutOfDateThreads`, `…_Threads_OnNamesNothingInThePlan_Throws`, `…_Threads_NoPlanOpen_Throws`. Fails today: no `Threads` read.
- [x] T075 [P] [A5] RED: Unit, `OutputMapperThreadTests.ThreadListOf_PrintsReplyCountAndLastReplyBy_NoText` (no `lastReplyBy` with no replies; no comment text, Q18). Fails today: no list output.
- [x] T076 [P] [A5] RED: Unit, `CommentCommandsTests.List_PrintsEveryThread`, `…_List_On_PassesTheTarget`, `…_List_Waiting_PassesTheFilter`, `…_List_BadOnTarget_IsAUsageFailure`. Fails today: no `list` verb.
- [x] T077 [A5] GREEN: Add `src/Core/VizArchitect.Core/Planning/Feedback/ThreadFilters.cs`; add `Threads(filter)` to `IOpenSystem.cs`, `OpenSystemApi.cs` and `FakeOpenSystem.Comments.cs`.
- [x] T078 [A5] GREEN: Add `ThreadListOutput.cs`, `ThreadSummaryOutput.cs`, `OutputMapper.ThreadListOf`, the list fields in `ResultFields.cs`, `On` and `Waiting` in `OptionNames.cs`, and `BuildList()` in `CommentCommands.cs`.
- [x] T079 [A5] REFACTOR: Tidy `ThreadFilters` and the list verb; re-run the Core and CLI unit suites.

## Phase 8: A6. Show comments on the map (request 9, 10)

**Goal:** a marker per thread group next to its top-left drawn item, with a count; inside threads
in a corner; clicking opens the threads beside the marker (notes as Markdown), clicking again
closes; markers only while a plan is open and the item is drawn. **Test on its own:** with
`FakeOpenSystem` threads on Orders and on the Orders→Billing line, open the plan and see two
markers; click one and see the thread.

### Core: `ThreadsOn` (D3)

- [x] T080 [P] [A6] RED: Unit, `ThreadsOnViewTests` in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/ThreadsOnViewTests.cs`: `For_OnNodeThreadWithATargetOnTheView_IsIncluded`, `For_OnNodeThreadOnlyOnTheScopeItself_IsLeftOut`, `For_InsideThreadOfTheScope_IsIncluded`, `For_InsideThreadOfAnotherScope_IsLeftOut`, `For_WorldView_IncludesInsideWorldThreads`. Fails today: no `ThreadsOnView`.
- [x] T081 [P] [A6] RED: Unit, `OpenSystemApiNotesTests.ThreadsOn_NoPlanOpen_IsEmpty` and `…_ThreadsOn_SafeFromAnotherThread` (reads the snapshot). Fails today: no `ThreadsOn`.
- [x] T082 [A6] GREEN: Add `src/Core/VizArchitect.Core/Planning/Feedback/ThreadsOnView.cs`; add `ThreadsOn(view)` to `IOpenSystem.cs`, `OpenSystemApi.cs` and `FakeOpenSystem.Comments.cs`.
- [x] T083 [A6] REFACTOR: Tidy; re-run the Core unit suite.

### Desktop view models

- [x] T084 [P] [A6] RED: Unit, `CommentThreadsViewModelTests` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CommentThreadsViewModelTests.cs`: `Reload_MatchesTargetsToDrawnBoxAndLineKeys`, `Reload_DropsTargetsNotDrawn` (hidden, inside a closed box, left out by Diffs Only; Q16), `Reload_MemberUsedTwice_MatchesTheFirstCopyOnly` (Q1), `Reload_ALinksThreadDoesNotShowOnTheRolledUpLine` (Q8), `Reload_InsideThreads_GoToInside`, `Toggle_OpensThenCloses`, `Toggle_SeveralCanBeOpen` (Q17), `Reload_KeepsOpenThreadsOpen`, `PlanClosed_ClearsEverything`. Fails today: no view model.
- [x] T085 [P] [A6] RED: Unit, `NoteViewModelTests.AuthorText_Agent_ShowsAgentAndEmail` ("agent (ian@…)"), `…_Person_ShowsEmail`, `…_WrittenText_ShowsDateAndTime`, `…_EditedText_ShowsEditedAndWhen` (Q25), `…_EditedText_EmptyWhenNeverEdited` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/NoteViewModelTests.cs`. Fails today: no view model.
- [x] T086 [P] [A6] RED: Unit, `MapLevelViewModelTests.Reload_ReadsThreadsOnInTheBackground` (with `HeldBackgroundRunner`) and `SystemMapViewModelTests.NotesChanged_ReloadsTheShownLevelsComments` and `…_PlanOpened_ReloadsComments`. Fails today: levels have no `Comments`.
- [x] T087 [A6] GREEN: Add `ThreadMatch.cs`, `CommentThreadsViewModel.cs` (`Threads`, `Inside`, `OpenAnchors`, `Toggle`, `Start` (move T064's start into it), `Reload` through `MapActivity.RunInBackground`), `CommentThreadViewModel.cs` (`Notes`) and `NoteViewModel.cs` (`AuthorText`, `WrittenText`, `EditedText`, `Text`, `IsMine`) in `src/Apps/VizArchitect.App.Desktop/ViewModels/`. Give `MapLevelViewModel` a `Comments` property reloaded after each level reload; have `SystemMapViewModel.cs` subscribe to `NotesChanged` and reload the shown level's comments, and clear them when the plan closes. Add the agent label and "edited {0}" to `MapText.cs`.
  - *Changed:* threads are read through a new `MapActivity.RunAside` (off the UI thread, but without making the map busy), so a comment read never holds up map commands; with no plan open nothing is read. Start stays in `CommentMenu` (ask, then write), since `CommentThreadsViewModel` only reads. `SystemMapViewModel` passes `NotesChanged` to every kept level through `MapLevelViewModel.ReloadComments()` (the shown one reads now, the others when next shown). Drawn boxes and lines changing (`ReplaceBoxes` / `ReplaceLines`) match the last read threads again without a new read.
- [x] T088 [A6] REFACTOR: Tidy the matching (one helper per target kind); re-run the desktop unit suite.

### Map drawing

- [x] T089 [P] [A6] RED: Unit, `CommentMarkerLayoutTests` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/CommentMarkerLayoutTests.cs`: `Place_OneThreadOnABox_MarkerAtTheBoxsTopRight`, `Place_ThreadOnSeveralItems_OneMarkerOnTheTopLeftDrawnItem` (Q13), `Place_TwoThreadsOnOneItem_OneMarkerCountTwo` (Q14), `Place_ThreadOnALine_MarkerAtTheLinesMiddle`, `Place_InsideThreads_OneMarkerInTheTopRightCornerOfTheViewport` (Q15). Fails today: no layout class.
- [x] T090 [A6] GREEN: Add `src/Apps/VizArchitect.App.Desktop/Map/CommentMarker.cs` (anchor key, spot, count, thread IDs) and `CommentMarkerLayout.cs` (`Place(matches, placements, viewport)`).
  - *Changed:* `Place(matches, insideThreadIds, boxSpots, drawnLines, shownArea)` takes the drawn box spots, drawn lines and the map area shown rather than the placements and viewport objects, so it stays a plain class with no screen state. A line's marker sits on its label spot; `AnchorKeyOf(line)` names a line's marker.
- [x] T091 [P] [A6] RED: Headless UI, `CommentTests.PlanWithThreads_ShowsAMarkerWithACountNextToTheBox` in `tests/Apps/VizArchitect.App.Desktop.UiTests/CommentTests.cs`: two threads on Orders; one marker near Orders reading "2". Fails today: no markers.
- [x] T092 [P] [A6] RED: Headless UI, `CommentTests.ClickMarker_OpensItsThreadsBesideIt_ClickAgainCloses`: the panel shows the comment's text (drawn by the Markdown control), author and time; a group thread highlights its other drawn items. Fails today: no markers.
- [x] T093 [P] [A6] RED: Headless UI, `CommentTests.InsideThread_ShowsInTheCornerOnlyInsideItsScope` and `CommentTests.ScopedIntoACommentedBox_NoMarkerForItsOwnThread`. Fails today: no markers.
- [x] T094 [P] [A6] RED: Headless UI, `CommentTests.ClosePlan_RemovesTheMarkers` and `CommentTests.CollapsedBox_HidesMarkersOfWhatsInside`. Fails today: no markers.
- [x] T095 [A6] GREEN: Add `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Comments.cs` (draws circles with a comment icon and count from `CommentMarkerLayout`, hit-tests clicks to `Comments.Toggle`, highlights other drawn items of an open group with `BoxLook.Highlighted`), `Map/CommentLayer.cs` (overlay `Canvas` holding open thread views beside their markers) and `Views/CommentThreadView.axaml(.cs)` (notes, each through the D5 Markdown control, with author, time and edited text). Wire them into `SystemMapView.axaml`.
  - *Changed:* `MapCanvas` raises `CommentsMoved` (posted after drawing) so `CommentLayer` follows pans, zooms and opened markers; markers draw in screen units at a fixed size. `CommentThreadsViewModel.ThreadViewsOf(ids)` gives the layer each marker's thread views, kept across matches while a thread is unchanged. `FakeOpenSystem.ThreadsOn` now gives inside threads only for their own scope, like Core.
- [x] T096 [A6] REFACTOR: Tidy `MapCanvas.Comments.cs` (marker size and colors as named constants beside the other map looks); re-run the desktop unit and headless UI suites.

## Phase 9: A7. Reply (request 11, 12)

**Goal:** the architect (reply box at the bottom of an open thread) or the agent (`comment reply`)
adds a note at the end of a thread. **Test on its own:** `comment reply t-… --message "Done"` then
`comment show t-…`; in the desktop, type in a thread's reply box and press Reply.

- [x] T097 [P] [A7] RED: Unit, `PlanThreadsTests.Reply_AppendsAfterTheLastNote`, `…_Reply_BlankText_Throws`, `…_Reply_NoSuchThread_ThrowsNoSuchThread`. Fails today: no `Reply`.
- [x] T098 [P] [A7] RED: Unit, `PlanNotesTests.Reply_UpdatesTheStoreAndRaisesNotesChanged`, `OpenSystemApiNotesTests.Reply_OutOfDateThread_ThrowsNoSuchThread`, `…_Reply_NoPlanOpen_Throws`. Fails today: no `Reply`.
- [x] T099 [A7] GREEN: Add `Reply` to `PlanThreads.cs`, `PlanNotes.cs`, `IOpenSystem.cs`, `OpenSystemApi.cs` and `FakeOpenSystem.Comments.cs`.
- [x] T100 [A7] REFACTOR: Tidy; re-run the Core unit suite.
- [x] T101 [P] [A7] RED: Unit, `CommentCommandsTests.Reply_AddsTheReply`, `…_Reply_BlankMessage_IsARuleFailure`, `…_Reply_UnknownThread_IsARuleFailure`. Fails today: no `reply` verb.
- [x] T102 [A7] GREEN: Add `BuildReply()` to `CommentCommands.cs` through `ChangeNotes`; texts in `CliText.cs`.
- [x] T103 [A7] REFACTOR: Tidy; re-run the CLI unit suite.
- [x] T104 [P] [A7] RED: Unit, `CommentThreadViewModelTests.Reply_BlankText_IsDisabled`, `…_Reply_CallsReplyAndClearsTheBox`, `…_Reply_Fails_ShowsTheErrorAndKeepsTheText` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CommentThreadViewModelTests.cs`. Fails today: no reply command.
- [x] T105 [P] [A7] RED: Headless UI, `CommentThreadTests.Reply_ShowsAtTheEndOfTheOpenThread` in `tests/Apps/VizArchitect.App.Desktop.UiTests/CommentThreadTests.cs`: open a thread, type "Agreed", press Reply; the reply is the last note and the thread stays open. Fails today: no reply box.
- [x] T106 [A7] GREEN: Add `ReplyText` and `ReplyCommand` to `CommentThreadViewModel.cs` and the reply box and button to `CommentThreadView.axaml`; add `Reply` to `MapText.cs`.
- [x] T107 [A7] REFACTOR: Tidy; re-run the desktop unit and headless UI suites.

## Phase 10: A8. Edit a note (request 13)

**Goal:** an author edits their own note (same name and same kind of app); it shows "edited" and
when. **Test on its own:** `comment edit t-… n-… --message "New"`; in the desktop, Edit on an own
note, change, Save.

- [x] T108 [P] [A8] RED: Unit, `PlanThreadsTests.Edit_ReplacesTextAndSetsEditedAt`, `…_Edit_BlankText_Throws`, `…_Edit_NoSuchNote_ThrowsNoSuchNote`, `…_Edit_OtherAuthor_ThrowsNotYourNote`, `…_Edit_SameEmailOtherKind_ThrowsNotYourNote` (Q24). Fails today: no `Edit`.
- [x] T109 [P] [A8] RED: Unit, `PlanNotesTests.Edit_UsesTheAppsAuthorAndNow_AndRaisesNotesChanged`. Fails today: no `Edit`.
- [x] T110 [A8] GREEN: Add `Edit` to `PlanThreads.cs` and `PlanNotes.cs`, `EditNote` to `IOpenSystem.cs`, `OpenSystemApi.cs` and `FakeOpenSystem.Comments.cs`.
- [x] T111 [A8] REFACTOR: Tidy (one "own note" check reused by `Remove` next); re-run the Core unit suite.
- [x] T112 [P] [A8] RED: Unit, `CommentCommandsTests.Edit_ChangesTheNote`, `…_Edit_NotYourNote_IsARuleFailure`, `…_Edit_BlankMessage_IsARuleFailure`. Fails today: no `edit` verb.
- [x] T113 [A8] GREEN: Add `BuildEdit()` to `CommentCommands.cs`; texts in `CliText.cs`.
- [x] T114 [A8] REFACTOR: Tidy; re-run the CLI unit suite.
- [x] T115 [P] [A8] RED: Unit, `NoteViewModelTests.Edit_OnlyWhenMine`, `…_Edit_StartsWithTheRawMarkdown`, `…_SaveEdit_CallsEditNote`, `…_SaveEdit_Fails_ShowsErrorAndStaysInEditMode`. Fails today: no edit commands.
- [x] T116 [P] [A8] RED: Headless UI, `CommentThreadTests.EditOwnNote_ShowsTheNewTextAndEdited` and `CommentThreadTests.OthersNote_HasNoEditOrDelete`. Fails today: no Edit button.
- [x] T117 [A8] GREEN: Add edit mode, `EditCommand` and `SaveEditCommand` to `NoteViewModel.cs`, and the Edit / Save buttons and the edit text box to `CommentThreadView.axaml`; add `Edit` and `Save` to `MapText.cs`.
  - *Changed:* also added `CancelEditCommand` (and `MapText.CancelEditNote`), so edit mode can be left without saving. `NoteViewModel` now takes its thread ID, `IOpenSystem` and `IDialogService` (passed down from `CommentThreadsViewModel`, which now takes `IDialogService` too).
- [x] T118 [A8] REFACTOR: Tidy; re-run the desktop unit and headless UI suites.

## Phase 11: A9. Delete a note (request 14)

**Goal:** an author deletes their own note; a reply goes alone, the comment takes the whole
thread (the desktop asks first). **Test on its own:** `comment remove t-… n-…`; in the desktop,
Delete on an own reply, then on an own comment.

- [x] T119 [P] [A9] RED: Unit, `PlanThreadsTests.Remove_Reply_RemovesOnlyItAndKeepsOrder`, `…_Remove_Comment_RemovesTheWholeThread` (Q23), `…_Remove_OtherAuthor_ThrowsNotYourNote`, `…_Remove_NoSuchNote_ThrowsNoSuchNote`. Fails today: no `Remove`.
- [x] T120 [P] [A9] RED: Unit, `PlanNotesTests.Remove_UpdatesTheStoreAndRaisesNotesChanged`. Fails today: no `Remove`.
- [x] T121 [A9] GREEN: Add `Remove` to `PlanThreads.cs` and `PlanNotes.cs`, `RemoveNote` to `IOpenSystem.cs`, `OpenSystemApi.cs` and `FakeOpenSystem.Comments.cs`.
- [x] T122 [A9] REFACTOR: Tidy; re-run the Core unit suite.
- [x] T123 [P] [A9] RED: Unit, `CommentCommandsTests.Remove_RemovesTheNote`, `…_Remove_NotYourNote_IsARuleFailure`. Fails today: no `remove` verb.
- [x] T124 [A9] GREEN: Add `BuildRemove()` to `CommentCommands.cs`; texts in `CliText.cs`.
- [x] T125 [A9] REFACTOR: Tidy `CommentCommands` as a whole now that all six verbs are in; re-run the CLI unit suite.
- [x] T126 [P] [A9] RED: Unit, `NoteViewModelTests.Delete_Reply_RemovesWithoutAsking`, `…_Delete_Comment_AsksFirst_NoKeepsIt`, `…_Delete_Comment_AsksFirst_YesRemoves`, `…_Delete_Fails_ShowsTheError`. Fails today: no delete command.
- [x] T127 [P] [A9] RED: Headless UI, `CommentThreadTests.DeleteOwnComment_AsksThenRemovesTheThreadAndItsMarker` and `CommentThreadTests.DeleteOwnReply_RemovesOnlyIt`. Fails today: no Delete button.
- [x] T128 [A9] GREEN: Add `DeleteCommand` to `NoteViewModel.cs`, `ConfirmDeleteThread()` to `IDialogService.cs`, `AvaloniaDialogService.cs` and `ScriptedDialogService.cs`, the Delete button to `CommentThreadView.axaml`, and `Delete` and the delete-thread question to `MapText.cs` / `DialogText.cs`.
  - *Changed:* no new `ConfirmDeleteThread()`: the existing `IDialogService.Confirm(title, question, confirmText)` asks it, with `DialogText.DeleteThreadTitle` / `DeleteThreadQuestion` / `DeleteThreadConfirm`. `NoteViewModel` takes `isComment` to know when to ask.
- [x] T129 [A9] REFACTOR: Tidy; re-run the desktop unit and headless UI suites.

## Phase 12: A10. Save and share notes (request 2)

**Goal:** a plan save never drops notes on disk; a never-saved plan's notes wait for its first
save; Save As and an ID rename carry threads; the other app's notes reach the desktop without a
reload, even with unsaved work. **Test on its own:** with unsaved plan work in the desktop, run
`comment reply` in the CLI; the reply appears, the map isn't reloaded, the `*` stays; then
File → Save and the reply is still in the file.

### Storage: a plan save keeps threads (D2)

- [x] T130 [P] [A10] RED: Integration, `JsonSystemFolderStorePlanTests.WritePlan_KeepsTheThreadsOnDisk` (threads written to the file after the plan was loaded survive a plan save) and `…_WritePlan_FileChangedMeanwhile_RetriesAndKeepsTheNewThreads` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStorePlanTests.cs`. Fails today: `WritePlan` writes a document with no threads.
- [x] T131 [A10] GREEN: Make `JsonSystemFolderStore.WritePlan` write through `PlanFileRetry`, keeping the `Threads` it reads from disk.
- [x] T132 [A10] REFACTOR: Tidy; re-run the Core integration suite.

### Editing: hold, flush, carry over, reread

- [x] T133 [P] [A10] RED: Unit, `PlanNotesTests.Start_UnsavedPlan_HoldsInMemoryAndWritesNothing`, `…_Flush_WritesHeldThreads`, `…_CarryOver_MovesThreadsToTheNewFile`, `…_Reread_ThreadsDiffer_RaisesNotesChanged`, `…_Reread_Same_RaisesNothing`. Fails today: none of these exist.
- [x] T134 [P] [A10] RED: Unit, `OpenSystemNotesTests.Save_FirstSave_FlushesHeldNotes`, `…_SavePlanAs_CarriesThreadsOver`, `…_IdRenameMovesTheFile_CarriesThreadsOver`, `…_FolderTouched_OnlyThreadsChanged_TakesTheStampAndDoesNotReload` (with unsaved work and without), `…_FolderTouched_PlanPartChanged_UsesTheExistingPath`, `…_OwnNoteWrite_KeepsACurrentStampCurrent`, `…_DiscardOrClose_DropsHeldNotes`, `…_RevertAll_LeavesThreadsAlone`. Fails today: `OpenSystem` doesn't do these.
- [x] T135 [A10] GREEN: Add `Flush`, `CarryOver` and `Reread` to `PlanNotes.cs` (held threads for an unsaved plan file). In `OpenSystem.cs`: call `Flush` after a plan's first save, `CarryOver(old, new)` after `SavePlanAs` and an ID rename that moves the file, and in `OnFolderTouched` call `Reread` first, then take the new `LoadedStamp` and skip the reload when only the open plan file's threads changed; after an own note write take the new stamp if `LoadedStamp` was current.
  - *Changed:* to tell "only threads changed" apart, `IPlanNoteStore` got `PlanPartOf(planFile)` (the file without its threads, as text) and `OpenSystem` remembers the open plan file's plan part each time it reads, reloads or saves it; `FolderStamp` got `PathOf` / `FullPathOf` (now shared with the store) and `DiffersOnlyIn`. `PlanNotes` exposes `PlanFile` and `PlanPartOfOpenFile()`. `CarryOver(newFile)` takes only the new file: it keeps the threads held in memory, and `Flush` writes them after the save. A save that finds the open plan file unreadable now fails instead of overwriting it, because `WritePlan` reads the file to keep its threads.
- [x] T136 [A10] REFACTOR: Tidy `OnFolderTouched` (a named "only threads changed" check); re-run the Core unit suite.

### Desktop

- [x] T137 [P] [A10] RED: Headless UI, `CommentThreadTests.OtherAppsReply_AppearsWithoutReloadAndKeepsUnsavedWork` in `tests/Apps/VizArchitect.App.Desktop.UiTests/CommentThreadTests.cs`: make an unsaved change, `FakeOpenSystem.RaiseNotesChanged` with a new reply; the reply shows in the open thread, the title keeps `*`, no "reloaded" toast. Fails today until A6's `NotesChanged` wiring is in; if A6 is done it is a **guard test** for this action's promise.
- [x] T138 [P] [A10] RED: Headless UI, `ReadOnlyTests.ReadOnly_CommentStillWorks`: another app holds the lock; Comment is in the box menu and saves. **Guard test** (A3 already skips `CanEdit()`); it guards request 2.4 and D1.
- [x] T144 [P] [A10] Guard: Integration, `JsonPlanNoteStoreTests.PlanPartOf_IsTheSameBeforeAndAfterANoteWrite` and `…_PlanPartOf_NoFile_IsNull`. Added at completion check C5: T135 added `IPlanNoteStore.PlanPartOf`, which the integration suite covers (Core `Storage`). Guard test: the code came with T135.
- [x] T145 [P] [A10] Guard: Unit, `FolderStampTests.PathOf_FileInsideTheFolder_IsItsPathFromTheFolderWithSlashes`, `…_PathOf_FileElsewhere_IsItsFullPath`, `…_DiffersOnlyIn_OnlyThatFileChanged_IsTrue`, `…_DiffersOnlyIn_AnotherFileChangedToo_IsFalse`, `…_DiffersOnlyIn_NothingChanged_IsFalse` in `tests/Core/VizArchitect.Core.Tests/Storage/FolderStampTests.cs`. Added at completion check C5 for T135's `FolderStamp` helpers. Guard test.
- [x] T146 [P] [A8] Guard: Unit, `NoteViewModelTests.CancelEdit_LeavesEditModeWithoutSaving`. Added at completion check C5 for T117's `CancelEditCommand`. Guard test.

## Phase 13: Polish

- [x] T139 Apply `architecture/doc-changes.md` in full: `docs/architecture/services.md`, `service-level-diagram.md`, `external-dependencies.md`, `modules/VizArchitect.Core.md`, `modules/VizArchitect.Core.Api.md`, `components/vizarchitect-app-desktop/{conventions,components,component-diagram}.md` (External packages: Markdown.Avalonia.Tight 12.0.2, version in `Directory.Packages.props`), `components/vizarchitect-app-cli/{conventions,components,component-diagram}.md`.
- [x] T140 Domain docs from request.md "Domain changes": run `/mich-docs-init-domain-concept` for Note, Comment, Reply and Thread (`Planning/Feedback`); apply the Plan, Plan File and Edit Lock redefinitions to `docs/domain/planning/plan.md`, `docs/domain/storage/plan-file.md`, `docs/domain/storage/edit-lock.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl`.
- [x] T141 CLI docs: the `comment` group in `docs/cli/commands.md`, `docs/cli/answers-and-failures.md`, `docs/cli/vizarchitect.1`, a new `docs/cli/guides/comments.md` (listing, reading, starting incl. `--inside` and line targets, replying, editing, removing, no lock), and the `describe` text. Run the CLI unit suite (`ShippedDocsTests`, `DescribeCommandTests`) and fix what it flags.
- [x] T142 Run `dotnet test VizArchitect.sln`; only the T001 failures may fail.
- [x] T143 By hand, in the real apps (`/run`): with git set and unset, add a comment in the desktop and from the CLI and check the authors ("agent (…)" from the CLI); with the desktop holding unsaved work, reply from the CLI and see it appear; check a note's Markdown (heading, list, code) draws in the thread panel.
  - *Changed:* done by hand for the CLI only (built CLI on a new system folder with git set): `comment add`, `list`, `show`, `reply`, `edit`, `remove` all worked; the author showed as an agent with the git email; a `plan edit` save kept the threads; removing the comment removed its thread; an unknown thread was a rule failure. **Not done:** the desktop checks (git unset, a CLI reply appearing in the desktop while it has unsaved work, Markdown heading/list/code drawn in the thread panel). The agent can't drive the desktop GUI; the headless UI tests cover these paths, but they still need a person to look.
  - *Done (2026-12-14):* the developer checked the desktop side by hand, and the comments work.

## Dependencies

Action completion order:

```text
Setup → Foundational → A1 Find author ─┐
                       A2 Look up ─────┼→ A3 Start ─┬→ A4 Read ──┐
                                       │            ├→ A5 List   │
                                       │            ├→ A6 Show ──┼→ A7 Reply (desktop part) → A8 Edit → A9 Delete
                                       │            │            └→ A10 Save and share (desktop part)
                                       │            └→ A7/A8/A9/A10 Core and CLI parts
                                                                                    → Polish
```

- A1 and A2 don't depend on each other; both come before A3 (a write needs an author; a start
  checks its targets).
- A4 and A5 need A3 (threads to read) and share `ThreadMapper` (A4 first, since A5 reuses
  `ThreadOf` for its summaries).
- A6 needs A3; its thread panel is where the desktop parts of A7, A8 and A9 live.
- A8's own-note check is reused by A9, so A8 comes first.
- A10's storage and editing parts need only A3; its UI tests need A6.

## Parallel examples

- **A1:** T015 (CLI finder test) and T019 (desktop finder test) together; T012, T013, T014
  (fakes) together.
- **A2:** T023–T029 are one test class, but each test is independent; write them in one go.
- **A3:** T032 (domain), T035–T036 (storage) and T048–T051 (CLI) together; the desktop's
  T056–T061 together once T046 is in.
- **A4:** T066/T067 (Core) beside T068/T069 (CLI).
- **A5:** T073/T074 (Core) beside T075/T076 (CLI).
- **A6:** T080/T081 (Core) beside T084–T086 (view models) beside T089 (marker layout); T091–T094
  together.
- **A7–A9:** in each, the Core tests and the CLI tests together; the desktop tests after A6.
- **A10:** T130 (integration) beside T133/T134 (unit); T137/T138 together.

## Implementation strategy

1. **Smallest useful increment: the agent's loop on the command line.** Setup, Foundational, A1,
   A2, A3 (Core and CLI parts: T032–T055), A4, A5, then A7's Core and CLI parts. An agent can then
   start, list, read and reply to threads, saved in the plan file. That already proves storage, the
   retry (D2), the own write path (D1), the author (D4) and target lookup.
2. **The architect's side:** A3's desktop part, then A6 (markers and thread panel, D3, D5), then
   A7's desktop part.
3. **Ownership:** A8, then A9, both apps.
4. **Two apps at once:** A10.
5. **Polish:** docs, domain docs, full suite, a look in the real apps.

## Summary

| Action | Tasks |
|---|---|
| Setup | 2 |
| Foundational | 5 |
| A1 Find the author | 15 |
| A2 Look up a comment's nodes | 9 |
| A3 Start a thread | 34 |
| A4 Read a thread | 7 |
| A5 List threads | 7 |
| A6 Show comments on the map | 17 |
| A7 Reply | 11 |
| A8 Edit a note | 11 |
| A9 Delete a note | 11 |
| A10 Save and share notes | 9 |
| Polish | 5 |
| **Total** | **143** |

Every test suite has a **When to use** section; none is missing or `TBD`.

## Completion checks

Checked again by `/mich-implement` against the task list as built (2026-12-10).

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking (this run):

- Added T144 (integration guard tests for `JsonPlanNoteStore.PlanPartOf`, added by T135; the
  integration suite covers Core `Storage`) (C5).
- Added T145 (unit guard tests for `FolderStamp.PathOf` / `FullPathOf` / `DiffersOnlyIn`, added by
  T135) (C2, C5).
- Added T146 (unit guard test for `NoteViewModel.CancelEditCommand`, added by T117) (C4, C5).
- The other changes made while building (`MapActivity.RunAside`, `CommentThreadsViewModel.ThreadViewsOf`,
  `MapCanvas.CommentsMoved`, the CLI `reply`/`edit`/`remove` verbs, Delete through the existing
  `Confirm`) are covered by the tests of the tasks they were added under; see each task's
  `*Changed:*` note.

Earlier fixes (from `/mich-tasks`):

- Added T009, T089–T090, T042 and T134's revert case, T138 as a guard test, and marked T137 as a
  guard test; `ProcessGitConfig` is covered by hand in T143.
