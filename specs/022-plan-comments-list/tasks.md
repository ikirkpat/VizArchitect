# Tasks: A comments list in the Plan changes panel

**Design:** [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1 New list read, D2 Own view model, D3 Open thread set).

**Test commands**

| What | Command |
|---|---|
| Focused (one test) | `dotnet test <project> --filter "FullyQualifiedName~<Class>.<Test>"` |
| Unit projects | `dotnet test tests/Core/VizArchitect.Core.Tests`, `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Headless UI | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Performance | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter "FullyQualifiedName~<Test>" -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used: **unit** (Core classes, desktop view models), **headless UI** (what the panel and map
show), **performance** (`ThreadList` on a large system, within 3 seconds). Not used: **integration** (no file reads or
writes change), **release** (no dependency change).

Test names follow `Method_Condition_Outcome`.

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` and note that it's green before any change.

## Phase 2: Foundational

No behavior. Declares the Core.Api shapes every later phase compiles against (D1).

- [x] T002 [P] Add `NamedTargetDto(NoteTargetRef Target, string Name, string? ToName)` with doc comments (`ToName` set only for a line) in `src/Core/VizArchitect.Core.Api/NamedTargetDto.cs`.
- [x] T003 [P] Add `ListedThreadDto(ThreadDto Thread, IReadOnlyList<NamedTargetDto> Targets, string? InsideName, ThreadViewRef ShowsIn)` with doc comments and a sequence-aware `Equals`/`GetHashCode` (like `ThreadDto`'s) in `src/Core/VizArchitect.Core.Api/ListedThreadDto.cs`.
- [x] T004 Add `IReadOnlyList<ListedThreadDto> ThreadList()` to `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` (doc: the open plan's shown threads, oldest first, named, with where each shows; empty with no plan open; safe from any thread), and a placeholder in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs` that returns an empty list.
- [x] T005 Add `ThreadList()` to the test fake in `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.Comments.cs`: returns a settable `ListedThreads` list (empty by default), and counts its calls (`ThreadListReads`).
- [x] T006 Re-run `dotnet test VizArchitect.sln`; it must stay green.

## Phase 3: A1 — A thread gets into a plan (unchanged)

**Goal:** adding comments and replies works as before. **Tested alone:** the existing comment tests.
The new effect (the list reloading on `NotesChanged`) is built and tested in A2.

- [x] T007 [A1] Re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~Comment"` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~Comment"`; both stay green.

## Phase 4: A2 — The architect views the comments list

**Goal:** while a plan is open, the panel lists its shown threads oldest first: up to three names
then "+N more" (or "Inside X" / "World view"), author, reply count, last replier; "No comments
yet" with none; collapses with the change list; stays current on notes and changes.
**Tested alone:** open a plan with threads in the UI suite and see the rows. Clicking does nothing
yet.

### Core: where a thread shows (`ThreadShownPlace`)

All in **unit** suite, `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/ThreadShownPlaceTests.cs` (new). Each fails today because `ThreadShownPlace` doesn't exist.

- [x] T008 [P] [A2] RED: unit `For_ATypeTarget_IsItsParentScope`: a comment on a type in a namespace shows in that namespace's scope.
- [x] T009 [A2] RED: unit `For_AComponentTarget_IsTheSystem`: shows in the system's scope.
- [x] T010 [A2] RED: unit `For_ABuildUnitTarget_IsItsComponent`.
- [x] T011 [A2] RED: unit `For_AnExternalSystemTarget_IsTheWorldView`: null (world).
- [x] T012 [A2] RED: unit `For_ALineTarget_IsItsEndsNearestSharedParent`: a line between types in two namespaces of one build unit shows in the build unit's scope; between siblings, in their parent.
  - *Changed:* split into `For_ALineTarget_IsItsEndsNearestSharedParent` (types in two namespaces → their shared namespace) and `For_ALineBetweenSiblings_IsTheirParent`.
- [x] T013 [A2] RED: unit `For_AFlowStepTarget_IsItsMember`.
- [x] T014 [A2] RED: unit `For_SeveralTargets_UsesTheFirst`: targets in two components → the first target's parent.
- [x] T015 [A2] RED: unit `For_AnInsideComment_IsItsScope`.
- [x] T016 [A2] RED: unit `For_AWorldViewComment_IsTheWorldView`.
- [x] T017 [A2] GREEN: add `ThreadShownPlace.For(ThreadPlace place, SoftwareSystem system) → PlanItemRef?` in `src/Core/VizArchitect.Core/Planning/Feedback/ThreadShownPlace.cs`, using `PlanItemRef.ParentOf` (system and external systems → null; flow step → its member; line → walk both ends' parents to the first shared one).
- [x] T018 [A2] REFACTOR: tidy `ThreadShownPlace.cs` (shared-parent walk in one private method, doc comments); re-run `ThreadShownPlaceTests` and `ThreadsOnViewTests`.

### Core: naming (`ThreadMapper.ListedOf`)

**Unit** suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/ThreadMapperTests.cs`. Each fails today because `ListedOf` doesn't exist.

- [x] T019 [A2] RED: unit `ListedOf_ANodeTarget_NamesItAsThePlanShowsIt`: a type the plan renamed is named by its new name.
  - *Changed:* named `ListedOf_ANodeTarget_NamesItAsTheShownSystemDoesAndShowsInItsParent`. `ListedOf` takes the system as the plan shows it, so naming by that system is what covers a rename; the test also checks `ShowsIn`.
- [x] T020 [A2] RED: unit `ListedOf_ALineTarget_NamesBothEnds`: `Name` is the from end, `ToName` the to end.
- [x] T021 [A2] RED: unit `ListedOf_AnInsideComment_NamesItsScope`.
- [x] T022 [A2] RED: unit `ListedOf_AWorldViewComment_HasNoInsideNameAndShowsInTheWorld`.
- [x] T023 [A2] GREEN: add `ThreadMapper.ListedOf(NoteThread, NoteAuthor, SoftwareSystem)` in `src/Core/VizArchitect.Core/ApiAdapters/ThreadMapper.cs`: `ThreadOf` + names from `PlanItemNames` + `ShowsIn` from `ThreadShownPlace` (as a `ThreadViewRef`).
- [x] T024 [A2] REFACTOR: tidy `ThreadMapper.cs` (one private `NamedTargetOf`); re-run `ThreadMapperTests`.

### Core: the read (`OpenSystemApi.ThreadList`)

**Unit** suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiNotesTests.cs`.

- [x] T025 [A2] RED (**guard test**): unit `ThreadList_WithNoPlanOpen_IsEmpty`. Passes against the T004 placeholder; guards the no-plan case through the real read.
- [x] T026 [A2] RED: unit `ThreadList_LeavesOutOutOfDateThreadsAndKeepsOldestFirst`. Fails: the placeholder returns nothing.
- [x] T027 [A2] RED: unit `ThreadList_GivesEachThreadItsNamesAndWhereItShows`. Fails: the placeholder returns nothing.
- [x] T028 [A2] GREEN: implement `ThreadList()` in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs` over the snapshot's `ResolvedThreads` and `Planned` system with `ThreadMapper.ListedOf`; empty with no plan open.
- [x] T029 [A2] REFACTOR: tidy `OpenSystemApi.cs` (share the plan check with `ThreadsOn`); re-run `OpenSystemApiNotesTests`.
- [x] T030 [A2] RED (**guard test**): performance `ThreadList_OnALargeSystemWithManyThreads_TakesThreeSecondsAtMost` in `tests/Core/VizArchitect.Core.PerformanceTests/ThreadListTimingTests.cs` (new), following `MapActionTimingTests`: open the MiRead copy with a plan of ~200 threads on types, lines and flow steps, then time the **first** `ThreadList()` call (cold, as after opening a plan) against a `ThreadListTarget` of 3 seconds (request NFR). It runs after T028, so it passes if the read is fast enough; if it fails, make `ThreadList` faster before going on.
  - *Changed:* the threads are on types and members found with View → Find (200 threads, every tenth on five nodes), not lines or flow steps: those need exact line refs and flow steps the sample doesn't carry. Measured: about 20 ms in Release.

### Desktop: one row (`PlanCommentRowViewModel`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanCommentRowViewModelTests.cs` (new). Each fails today because the row view model doesn't exist.

- [x] T031 [P] [A2] RED: unit `Where_ThreeOrFewerTargets_ListsEveryName`: "Invoice, Orders".
- [x] T032 [A2] RED: unit `Where_MoreThanThreeTargets_ListsThreeAndCountsTheRest`: five targets → "A, B, C +2 more".
- [x] T033 [A2] RED: unit `Where_ALine_NamesBothEnds`: "Orders → Billing".
- [x] T034 [A2] RED: unit `Where_AnInsideComment_SaysInsideItsScope`: "Inside Billing".
- [x] T035 [A2] RED: unit `Where_AWorldViewComment_SaysWorldView`.
- [x] T036 [A2] RED: unit `Author_IsTheCommentsAuthorAndWhetherAnAgentWroteIt`.
  - *Changed:* named `AuthorText_IsTheCommentsAuthorAndWhetherAnAgentWroteIt`: the row reuses the notes' "agent (name)" label (`MapText.AgentAuthorFormat`, now shared through `NoteAuthorText`) instead of a separate agent flag.
- [x] T037 [A2] RED: unit `ReplyCountText_CountsRepliesOnly` (theory: 0 → "0 replies", 1 → "1 reply", 2 → "2 replies").
- [x] T038 [A2] RED: unit `LastReplier_NoReplies_IsNone` and `LastReplier_WithReplies_IsTheLastRepliesAuthorAndKind`.
- [x] T039 [A2] RED: unit `ShowCommand_CallsShowWithItsThread`.
- [x] T040 [A2] GREEN: add `PlanCommentRowViewModel(ListedThreadDto, Action<ListedThreadDto> show)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanCommentRowViewModel.cs`, and its text in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs` (`CommentsHeadingFormat`, `CommentsEmpty` "No comments yet", `CommentTargetsMoreFormat` "+{0} more", `CommentLineFormat` "{0} → {1}", `CommentInsideFormat` "Inside {0}", `CommentInsideWorld` "World view", `CommentReplyOne`, `CommentRepliesFormat`, `CommentLastReplierFormat` "last: {0}").
- [x] T041 [A2] REFACTOR: tidy the row view model (names joined in one private method); re-run `PlanCommentRowViewModelTests`.

### Desktop: the list (`PlanCommentsViewModel`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanCommentsViewModelTests.cs` (new). Each fails today because the list view model doesn't exist.

- [x] T042 [A2] RED: unit `Reload_WithAPlanOpen_ListsARowPerThreadOldestFirst`.
- [x] T043 [A2] RED: unit `Reload_WithNoPlanOpen_IsEmptyAndDoesNotRead` (no `ThreadList` call).
- [x] T044 [A2] RED: unit `Reload_NoThreads_IsEmptyAndCountIsZero`.
- [x] T045 [A2] RED: unit `NotesChanged_ReloadsTheRows`.
  - *Changed:* moved to `SystemMapViewModelTests.NotesChanged_ReloadsTheCommentsList`. `SystemMapViewModel.OnNotesChanged` already sends `NotesChanged` to every level, so it reloads the comments list too, instead of the list listening on its own (no `Close()` needed).
- [x] T046 [A2] RED: unit `Reload_ANewerReadStartedMeanwhile_DropsTheOlderRead`.
- [x] T047 [A2] GREEN: add `PlanCommentsViewModel(IOpenSystem, MapActivity, Action<ListedThreadDto> show)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanCommentsViewModel.cs`: `Rows`, `Count`, `IsEmpty`, `Reload()` through `MapActivity.RunAside`, read number to drop stale reads, subscribes to `NotesChanged`, `Close()` to stop listening.
- [x] T048 [A2] REFACTOR: tidy `PlanCommentsViewModel.cs`; re-run `PlanCommentsViewModelTests`.

### Desktop: held by the panel (`PlanChangesViewModel`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanChangesViewModelTests.cs`.

- [x] T049 [A2] RED: unit `Reload_ReloadsTheCommentsList`: after `Reload()` with a plan open, `Comments.Rows` holds the fake's listed threads. Fails: there's no `Comments`.
  - *Changed:* written right after the GREEN wiring, not before: the new `PlanChangesViewModel` constructor argument had to land with T047 for the tests to compile, so this test passed when written. It still guards the reload.
- [x] T050 [A2] GREEN: give `PlanChangesViewModel` a `Comments` (`PlanCommentsViewModel`), created with the `MapActivity` and a show callback passed in from `SystemMapViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:90`, a no-op until A3), and reloaded from `Reload()`, in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`.
  - *Changed:* `SystemMapViewModel` builds the `PlanCommentsViewModel` (with its `Activity` and the show callback) and passes it to `PlanChangesViewModel`'s constructor, so the panel doesn't need the map's `MapActivity`.
- [x] T051 [A2] REFACTOR: tidy both files; re-run `PlanChangesViewModelTests` and `SystemMapViewModelTests`.

### Desktop: the view

**Headless UI** suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanCommentsListTests.cs` (new). Each fails today because the panel has no comments list.

- [x] T052 [A2] RED: headless UI `OpeningAPlanWithThreads_ShowsTheCommentsHeadingAndARowPerThread` (main path: names, author, reply count, last replier on the rows).
- [x] T053 [A2] RED: headless UI `CollapsingThePlanChangesPanel_HidesTheCommentsListToo`.
  - *Changed after implementation:* the user asked for the two lists to collapse separately. Replaced by `CollapsingTheChangeList_LeavesTheCommentsListShown` (which also checks the list moves up under the title) and `CollapsingTheCommentsList_HidesItsRowsAndLeavesTheChangeTreeShown`, plus the unit test `PlanCommentsViewModelTests.Collapse_HidesTheRowsAndKeepsTheHeading`; the list got its own `IsCollapsed` and toggle.
- [x] T054 [A2] GREEN: add `PlanCommentsList` user control (`src/Apps/VizArchitect.App.Desktop/Views/PlanCommentsList.axaml` and `.axaml.cs`, named controls as `public const string` names, text from `MapText`), and host it in `src/Apps/VizArchitect.App.Desktop/Views/PlanChangesPanel.axaml` below the tree, visible with `IsTreeShown`, scrolling on its own.
- [x] T055 [A2] REFACTOR: tidy the XAML (shared row styles); re-run `PlanCommentsListTests` and `PlanChangesTests`.

## Phase 5: A3 — The architect clicks a row

**Goal:** a click goes to the level the thread shows on, brings back hidden target boxes, selects
the drawn targets and centers on them, and opens that thread alone at its marker.
**Tested alone:** in the UI suite, click a row and see the level, selection and one open thread.

### Box keys (`PlanItemRefs.BoxKeyOf`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanItemRefsTests.cs`. Fails today because `BoxKeyOf` doesn't exist.

- [x] T056 [P] [A3] RED: unit `BoxKeyOf_ReturnsTheBoxKeyForEachKindOfNode` (theory: component → its ID, build unit → its ID, code node → `MapBoxViewModel.KeyOf(box)`, external system → its ID) and `BoxKeyOf_ALine_IsNull`.
- [x] T057 [A3] GREEN: add `PlanItemRefs.BoxKeyOf(NoteTargetRef)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanItemRefs.cs`.
- [x] T058 [A3] REFACTOR: tidy; re-run `PlanItemRefsTests`.

### Open a thread alone (D3, `CommentThreadsViewModel`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CommentThreadsViewModelTests.cs`.

- [x] T059 [P] [A3] RED: unit `OpenAlone_AddsTheThreadToOpenThreadIds`. Fails: no `OpenAlone`.
- [x] T060 [A3] RED: unit `Toggle_AMarkerWithAThreadOpenAlone_ClosesIt`: clears the anchor and its open-alone threads. Fails: `Toggle` doesn't take thread IDs.
- [x] T061 [A3] RED: unit `Toggle_AClosedMarker_OpensAllItsThreads`. Fails to compile against the new `Toggle(anchor, threadIds)` signature until GREEN.
- [x] T062 [A3] RED: unit `Rematch_DropsOpenAloneThreadsNoLongerShown`.
- [x] T063 [A3] RED: unit `Reveal_BeforeTheThreadIsMatched_OpensItAloneAndRaisesThreadRevealedAfterTheNextRematch`.
- [x] T064 [A3] RED: unit `Reveal_AnAlreadyMatchedThread_OpensItAloneAndRaisesThreadRevealedAtOnce`.
- [x] T065 [A3] RED: unit `Reveal_ThenAReadThatIsDropped_StillRevealsOnTheNewerRead` (the reveal survives a replaced reload).
  - *Changed:* also added `Reveal_AnInsideThread_RaisesThreadRevealedWithNoMatch`, so the level knows to leave the selection alone.
- [x] T066 [A3] GREEN: in `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentThreadsViewModel.cs` add `OpenThreadIds`, `OpenAlone`, `Reveal(threadId)` (kept pending until matched), `ThreadRevealed` (with the `ThreadMatch`, or null for an inside thread), change `Toggle(anchor, threadIds)`, and drop unshown IDs in `Rematch`.
  - *Changed:* the map canvas's marker click now passes the marker's thread IDs (`Toggle(pressed.AnchorKey, pressed.ThreadIds)`, part of T083) here, since the new `Toggle` signature had to compile; existing `Toggle` tests pass `Array.Empty<string>()`.
- [x] T067 [A3] REFACTOR: tidy; re-run `CommentThreadsViewModelTests` and `CommentMarkerLayoutTests`.

### Select and center on the level (`MapLevelViewModel.Reveal`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs`. Each fails today because `Reveal` doesn't exist.

- [x] T068 [A3] RED: unit `Reveal_AHiddenTargetBox_ShowsItAgain`.
- [x] T069 [A3] RED: unit `Reveal_SelectsTheDrawnTargetBoxesAndLinesAndAsksToCenter` (`Selection` holds them; `ViewRequested` raised with the center request).
- [x] T070 [A3] RED: unit `Reveal_AnInsideThread_LeavesTheSelectionAlone`.
- [x] T071 [A3] GREEN: add `MapLevelViewModel.Reveal(ListedThreadDto)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`: show hidden boxes by `PlanItemRefs.BoxKeyOf` (as `SelectAndCenter` does), call `Comments.Reveal`, and on `ThreadRevealed` call `Selection.Replace(boxKeys, lines)` and raise the center request.
- [x] T072 [A3] REFACTOR: share the "show if hidden" step with `SelectAndCenter`; re-run `MapLevelViewModelTests`.

### Go to the level (`SystemMapViewModel.ShowThread`)

**Unit** suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`. Each fails today because `ShowThread` doesn't exist.

- [x] T073 [A3] RED: unit `ShowThread_ShowsInTheWorld_GoesToTheWorldLevel`.
- [x] T074 [A3] RED: unit `ShowThread_ShowsInTheSystem_GoesToTheSystemLevel`.
- [x] T075 [A3] RED: unit `ShowThread_ShowsInAComponent_GoesToItsLevel`.
- [x] T076 [A3] RED: unit `ShowThread_ShowsInABox_GoesToItsCodeLevel`.
- [x] T077 [A3] RED: unit `ShowThread_ShowsInAMember_GoesToItsFlowLevel`.
- [x] T078 [A3] RED: unit `ShowThread_OpensTheThreadAloneOnThatLevel`.
- [x] T079 [A3] GREEN: add `ShowThread(ListedThreadDto)` and private `OpenView(ThreadViewRef)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs` (null → `GoToWorld`, system → `GoToSystemLevel`, component → `OpenComponent`, member → `OpenFlowLevel`, other box → `OpenCode(CodeScopeRef.ForBox)`), then `Level.Reveal(thread)`; pass `ShowThread` as the comments list's show callback in place of the A2 no-op.
- [x] T080 [A3] REFACTOR: tidy; re-run `SystemMapViewModelTests` and `PlanCommentsViewModelTests`.

### The map (views)

**Headless UI** suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanCommentsListTests.cs`. Each fails today because the map doesn't show a thread alone or center on lines.

- [x] T081 [A3] RED: headless UI `ClickingARow_GoesToTheCommentSelectsItsBoxesAndOpensOnlyThatThread` (main path: two threads share a marker; only the clicked one's panel shows; the marker draws open).
- [x] T082 [A3] RED: headless UI `ClickingALineCommentRow_CentersOnTheLine`.
- [x] T083 [A3] GREEN: in `src/Apps/VizArchitect.App.Desktop/Map/CommentLayer.cs` show a marker's open-alone threads when its anchor isn't open; in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Comments.cs` draw a marker open when its anchor or any of its threads is open, pass the marker's thread IDs to `Toggle`, and highlight with both; in the map canvas, center on selected lines as well as boxes.
  - *Changed:* added `CommentThreadsViewModel.ShownThreadIdsOf(anchor, threadIds)` (with 3 unit tests in `CommentThreadsViewModelTests`) so the layer, the marker fill and the highlight share one rule; a map `CommentMarker` isn't passed in, since view models don't know map types. The `Toggle` call change itself landed with T066.
- [x] T084 [A3] REFACTOR: tidy the map files; re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~Comment"`.

## Phase 6: Polish

- [x] T085 [P] Update `docs/domain/planning/feedback/thread.md` as the request's **Domain changes** say (new list and click rules, reworded "isn't listed among the changes in the change list", out-of-date rule covers the list).
- [x] T086 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, `components.md`, `component-diagram.md`, `docs/architecture/modules/VizArchitect.Core.Api.md` and `VizArchitect.Core.md`.
- [x] T087 Run `dotnet test VizArchitect.sln` and the T030 performance test; all green.

## Dependencies

```text
Setup (T001) → Foundational (T002–T006) → A1 (T007)
                                        → A2 (T008–T055) → A3 (T056–T084) → Polish (T085–T087)
```

- A1 has no new code and can run any time after Foundational.
- A3 needs A2's list (rows and the show callback) and `ListedThreadDto.ShowsIn` from Core.
- Inside A2: Core (T008–T030) and the row view model (T031–T041) are independent; the list view
  model (T042) needs the row; the panel (T049) needs the list; the view (T052) needs the panel and,
  for real data in the UI suite, Core's `ThreadList`.
- Inside A3: `BoxKeyOf` (T056) and `CommentThreadsViewModel` (T059) are independent; the level's
  `Reveal` (T068) needs both; `ShowThread` (T073) needs `Reveal`; the views (T081) need all of it.

## Parallel examples

- **A2:** T008 (Core `ThreadShownPlaceTests`) alongside T031 (desktop `PlanCommentRowViewModelTests`): different projects, both against the Foundational DTOs.
- **A3:** T056 (`PlanItemRefsTests`) alongside T059 (`CommentThreadsViewModelTests`).
- **Polish:** T085 alongside T086.

## Implementation strategy

1. **First increment: A2's Core and row view model** (T008–T041). `ThreadList` returns named,
   placed threads, and a row formats them, all proven by unit tests. It's the riskiest part (the
   "where it shows" rule) and useful on its own to check against real plans.
2. **Then the visible list** (T042–T055): the panel shows the comments, read-only. That's shippable
   alone: reviewers can see every thread at a glance.
3. **Then navigation** (A3, T056–T084): clicking goes to and opens the thread.
4. **Then Polish**: docs and a full run.

## Summary

| | Tasks |
|---|---|
| Setup | 1 |
| Foundational | 5 |
| A1 — a thread gets into a plan | 1 |
| A2 — view the comments list | 48 |
| A3 — click a row | 29 |
| Polish | 3 |
| **Total** | **87** |

Test suites with a missing or `TBD` **When to use**: none.

## Completion checks

Re-run by `/mich-implement` after the last task, against the task list as it now stands.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking (planning):**
- `ThreadList` could be slow on large systems: added the T030 performance guard test, held to the
  request's 3-second limit.
- Collapsing the panel (Q3) had no test: added T053.
- Centering on a line-only thread had no test: added T082.
- The reveal could be lost when a newer level reload replaces the read: added T065.
- The marker's new open look and click were covered only by view model tests: T081 now checks the
  marker draws open and shows only the clicked thread.

**Fixed while checking (implementation):**
- `ShownThreadIdsOf` (added under T083) is new behavior: it has its own unit tests, written failing
  first, in `CommentThreadsViewModelTests` (C4, C5).
- Revealing an inside thread (no boxes to select) had no test: added under T065 (C4).
