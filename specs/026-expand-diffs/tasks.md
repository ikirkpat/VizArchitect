# Tasks 026: Expand Diffs, Expand Diffs From Here, Hide Everything Else

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (D1: A. Core
opens, desktop drops).

## Test commands

| What | Command |
|---|---|
| Focused unit test | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` or `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "..."` |
| Focused headless UI test | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Focused performance test | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter "FullyQualifiedName~<Test>" -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` (unit, integration, headless UI) |
| Performance suite | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Paths: `Api/` = `src/Core/VizArchitect.Core.Api/`, `Core/` = `src/Core/VizArchitect.Core/`,
`Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `CoreTests/` =
`tests/Core/VizArchitect.Core.Tests/`, `DesktopTests/` =
`tests/Apps/VizArchitect.App.Desktop.Tests/`, `UiTests/` =
`tests/Apps/VizArchitect.App.Desktop.UiTests/`, `PerfTests/` =
`tests/Core/VizArchitect.Core.PerformanceTests/`.

Suites used (from their When to use): **unit** (logic in a Core class or a desktop view model),
**headless UI** (new menu items; what the map shows), **performance** (the open-diffs read builds
the map several times and traces links across the system, so it could be slow on large systems).
Integration and release tests aren't called for: no file reading or writing, no new dependencies.

## Phase 1: Setup

None. No new projects, packages or settings.

## Phase 2: Foundational

Changes no behavior; every later phase needs it.

- [x] T001 [P] Add `Api/DiffOpeningRequest.cs` (`sealed record DiffOpeningRequest(IReadOnlyList<CodeBoxRef> StartingBoxes)`, documented: empty means every diff box), `OpenDiffs DiffOpeningRequest? = null` as the last parameter of `Api/CodeMapRequest.cs`, and `OpenedDiffs IReadOnlyList<CodeBoxRef>? = null` as the last parameter of `Api/CodeMapDto.cs`, each with its `<param>` doc (api-contract.md). Core ignores them for now.
- [x] T002 [P] Make `IsDiff(PlanStatusSet?)` in `Core/Planning/DiffFocus.cs` `internal static`, so `DiffOpening` shares the one diff rule.
- [x] T003 Split the reload of `Desktop/ViewModels/CodeLevelViewModel.cs` and `Desktop/ViewModels/ComponentLevelViewModel.cs` into three `protected virtual` steps declared in `Desktop/ViewModels/MapLevelViewModel.cs`: `MapRequest()` (the level's `CodeMapRequest`; the component level's request moves out of `ComponentCodeMap`), `BoxesOf(CodeMapDto map, IReadOnlyList<ItemIdChange> idChanges)` (the boxes before hiding, as `ReloadAsync` builds them today) and `ApplyMap(CodeMapDto map, IReadOnlyList<MapBoxViewModel> boxes)` (`ReplaceBoxes`, `ReplaceLines`, and on the code level `Path`, `IsScopeGone` and `EmptyHint`). `ReloadAsync` calls the three; the base versions do nothing (other levels don't use them).
  - *Changed while building:* the base `MapRequest()` throws `NotSupportedException` (it has no
    request to give), as `LinkEndOf` does; only levels with `OpensDiffs` call it.
- [x] T004 In `Desktop/ViewModels/MapLevelViewModel.cs`, extract the per-box hiding rule `ReplaceBoxes` applies into `IsHiddenNow(MapBoxViewModel box)` (in Hide's list; or `IsDiffsOnly` and `DiffMarks.IsOutside(IsPrimarilyNodes, IsShowingRemoved)` and not in `shownByHand`; or `!IsShowingRemoved`, `IsRemoved` and not in `shownRemovedByHand`), and `HidingNow()`, a private immutable copy of Hide's keys, the three settings and both brought-back sets with the same `IsHidden(MapBoxViewModel)` rule, safe to use off the UI thread. `DiffsOnlyHiddenKeysOf` and `RemovedHiddenKeysOf` use the rule's two parts, so it's written once.
- [x] T005 Run `dotnet test VizArchitect.sln`; every existing test still passes.
  - *Note:* `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly` fails on
    this machine with or without this change (checked on the untouched code); it isn't part of
    this request.

## Phase 3: A1 Expand Diffs (request 1, 2, 3)

**Goal:** View → Diffs → Expand Diffs opens every shown diff box with a shown box inside, at every
depth down to members, never closing anything, then fits the level.
**Tested on its own:** `DiffOpeningTests`, `OpenSystemApiPlanTests`, `DiffOpeningsTests`, the
level tests and `ExpandDiffsTests` with no starting boxes. Doesn't need A2 or A3.

### Core: the open-diffs read

- [x] T006 [A1] RED (unit): `CoreTests/Planning/DiffOpeningTests.cs` `Open_AClosedModifiedTypeOnTheLevel_OpensItAndNamesItInOpened`: a code level under a plan whose type has a changed member; `DiffOpening.Open(shown, index, query, planned, starting: [])` returns a map with the type expanded and the type in `Opened`. Fails today: `DiffOpening` doesn't exist.
- [x] T007 [A1] RED (unit): `DiffOpeningTests.Open_NestedDiffs_OpensEveryLayerDownToTheMembers`: namespace → type → changed member; the namespace and type open, the member (can't expand) doesn't. Fails today: `DiffOpening` doesn't exist.
- [x] T008 [A1] RED (unit): `DiffOpeningTests.Open_AnUnchangedBoxBesideAChangedOne_StaysClosed`. Fails today: `DiffOpening` doesn't exist.
- [x] T009 [A1] RED (unit): `DiffOpeningTests.Open_ACollapsedContextBoxThatIsADiff_OpensIt_AndTakesItOutOfCollapsed`: the query's `Expanded` gains it and `Collapsed` loses it. Fails today: `DiffOpening` doesn't exist.
- [x] T010 [A1] RED (unit): `DiffOpeningTests.Open_AChangedPackageWithExternalPackagesOff_IsNotOpened`: the View toggles in the query decide what's seen. Fails today: `DiffOpening` doesn't exist.
- [x] T011 [A1] GREEN: Add `Core/Planning/DiffOpening.cs` (`public static DiffOpeningResult Open(SoftwareSystem shown, CodeIndex index, CodeMapQuery query, PlannedSystem planned, IReadOnlyCollection<CodeBoxKey> starting)`: build with `CodeMapBuilder.Build`; collect every box at any depth that isn't expanded, `CanExpand` and `DiffFocus.IsDiff(box.PlanStatus)`; if none, stop; else add them to `Expanded`, take them out of `Collapsed`, build again; `starting` ignored for now) and `Core/Planning/DiffOpeningResult.cs` (`sealed record(CodeMap Map, IReadOnlyList<CodeBoxKey> Opened)`, outermost first).
  - *Changed while building:* `Open` also takes the build units marked new
    (`IReadOnlyCollection<BuildUnitKey> markedNew`, after `query`), since `CodeMapBuilder.Build`
    needs them to give the same map a plain read gives.
- [x] T012 [A1] REFACTOR: `DiffOpening`: keep each method short (a `ClosedDiffBoxes(map)` walk, the round loop), document the public members, then re-run `DiffOpeningTests` and `DiffFocusTests`.
- [x] T013 [A1] RED (unit): `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs` `CodeMapFor_WithOpenDiffs_OpensTheDiffBoxes_AndNamesThemInOpenedDiffs`. Fails today: `OpenDiffs` is ignored and `OpenedDiffs` is null.
- [x] T014 [A1] RED (unit): `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `CodeMapFor_WithOpenDiffsAndNoPlanOpen_ThrowsDomainRuleException`. Fails today: no check, so it returns a map.
- [x] T015 [A1] RED (unit, **guard test**): `OpenSystemApiPlanTests.CodeMapFor_WithoutOpenDiffs_GivesNoOpenedDiffs`. Passes today; guards that a plain read is unchanged.
- [x] T016 [A1] RED (performance): `PerfTests/MapActionTimingTests.cs` `CodeMapFor_OpeningEveryDiffOnTheCoreComponent_TakesASecondAtMost`: MiRead copy, plan changes in several Core build units (Given, untimed), one untimed warm-up read, then a timed `CodeMapFor` with `OpenDiffs` (no starting boxes) on the Core component's level against `MapActionTarget`; assert `OpenedDiffs` isn't empty. Fails today: `OpenedDiffs` is null.
- [x] T017 [A1] GREEN: In `Core/ApiAdapters/OpenSystemApi.cs` `CodeMapFor`: refuse `OpenDiffs` with no plan open (`DomainRuleException`, as `RequirePlanForDiffsOnly` does); with `OpenDiffs`, run `DiffOpening.Open` (with no starting boxes yet; A2 passes them) instead of `CodeMapBuilder.Build`, then `DiffFocus` and the mapper on its map as today. In `Core/ApiAdapters/CodeMapMapper.cs` map the request's `OpenDiffs` and give `ToDto` the opened keys for `CodeMapDto.OpenedDiffs` (null when not asked).
- [x] T018 [A1] REFACTOR: `OpenSystemApi.CodeMapFor`: keep it short (a private `BuildMap(read, request)`), arguments in locals; re-run `OpenSystemApiTests`, `OpenSystemApiPlanTests`, and T016 in Release. If T016 is over target, make the rounds cheaper here (for example, build only once more per round and stop as soon as a round finds nothing) and run it again.

### Desktop: which opened boxes to keep

- [x] T019 [P] [A1] RED (unit): `DesktopTests/ViewModels/DiffOpeningsTests.cs` `KeptOf_AnOpenedBoxWithAShownChild_IsKept`. Fails today: `DiffOpenings` doesn't exist.
- [x] T020 [P] [A1] RED (unit): `DiffOpeningsTests.KeptOf_AnOpenedBoxWhoseChildrenAreAllHidden_IsDropped` (request 2.1.3, Q2). Fails today: `DiffOpenings` doesn't exist.
- [x] T021 [P] [A1] RED (unit): `DiffOpeningsTests.KeptOf_AnOpenedBoxThatIsHidden_IsDropped_WithEverythingInsideIt`. Fails today: `DiffOpenings` doesn't exist.
- [x] T022 [P] [A1] RED (unit): `DiffOpeningsTests.KeptOf_AnOpenedBoxInsideADroppedBox_IsDropped`. Fails today: `DiffOpenings` doesn't exist.
- [x] T023 [P] [A1] RED (unit): `DiffOpeningsTests.KeptOf_AnOpenedBoxInsideABoxThatWasAlreadyOpen_IsKept`. Fails today: `DiffOpenings` doesn't exist.
- [x] T024 [A1] GREEN: Add `Desktop/ViewModels/DiffOpenings.cs` (`public static IReadOnlyList<CodeBoxRef> KeptOf(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyCollection<CodeBoxRef> opened, Func<MapBoxViewModel, bool> isHidden)`: walk from the top; skip a hidden box and its insides; keep an opened box when a box directly inside it isn't hidden, and don't walk into a dropped one; walk into boxes already open).
- [x] T025 [A1] REFACTOR: `DiffOpenings`: guard clauses, doc comments; re-run `DiffOpeningsTests`.

### Desktop: the command

- [x] T026 [A1] RED (unit): `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `ExpandDiffs_UnderAPlan_AddsTheKeptBoxesToTheOpenBoxes`: `FakeOpenSystem.AnswerCodeMap` answers the `OpenDiffs` read with an opened type; after the command, the next request's `Expanded` holds the type. Fails today: `ExpandDiffsCommand` doesn't exist.
- [x] T027 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_WhenAnOpenedBoxIsDropped_ReadsTheMapAgain_WithoutIt`: one opened box's only child is hidden with Hide; the level reads again and that box isn't in `Expanded`. Fails today: no command.
- [x] T028 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_WhenEveryOpenedBoxIsKept_ShowsTheMapItRead_WithoutReadingAgain`: `FakeOpenSystem.CodeMapRequests` holds one `OpenDiffs` request and no later one. Fails today: no command.
- [x] T029 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_AfterOpening_AsksTheMapToFitToView` (`ViewRequested` with `FitToView`). Fails today: no command.
- [x] T030 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_LeavesBoxesThatWereAlreadyOpenOpen` (request 2.3). Fails today: no command.
- [x] T031 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_SendsNoStartingBoxes` (`OpenDiffs.StartingBoxes` is empty). Fails today: no command.
- [x] T032 [A1] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_WithNoPlanOpen_CannotRun`. Fails today: no command.
- [x] T033 [A1] RED (unit): `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `ExpandDiffs_OnAComponentLevel_OpensTheBuildUnitsDiffs`. Fails today: no command.
- [x] T034 [P] [A1] RED (unit): `DesktopTests/ViewModels/SystemLevelViewModelTests.cs` `ExpandDiffs_OnTheSystemLevel_CannotRun`, `WorldLevelViewModelTests.cs` `ExpandDiffs_OnTheWorldView_CannotRun`, `MethodFlowLevelViewModelTests.cs` `ExpandDiffs_OnAMethodFlow_CannotRun` (each under a plan). Fail today: no command.
- [x] T035 [A1] RED (headless UI): `UiTests/ExpandDiffsTests.cs` `ViewDiffsExpandDiffs_OnACodeLevelUnderAPlan_OpensTheChangedBoxes`: open a plan that changes a member, go to its build unit's code level, click View → Diffs → Expand Diffs; the namespace and type show their contents. Fails today: there's no Expand Diffs menu item.
- [x] T036 [A1] RED (headless UI): `ExpandDiffsTests.ExpandDiffsMenuItem_OnTheSystemLevel_IsGreyedOut`. Fails today: no menu item.
- [x] T037 [A1] GREEN: In `Desktop/ViewModels/MapLevelViewModel.cs` add `protected virtual bool OpensDiffs => false`, `[RelayCommand(CanExecute = nameof(CanExpandDiffs))] ExpandDiffs()` (`OpensDiffs && IsPlanOpen && !IsBusy`) and `private async Task OpenDiffs(IReadOnlyList<CodeBoxRef> starting)`: in one `Activity.Run`, take `HidingNow()` and `MapRequest() with { OpenDiffs = new DiffOpeningRequest(starting) }`; in one `Activity.RunInBackground` read `CodeMapFor`, `BoxesOf` it and `DiffOpenings.KeptOf(boxes, map.OpenedDiffs, hiding.IsHidden)`; back on the UI thread add the kept boxes to `expanded` and remove them from `collapsed`; `ApplyMap` when none was dropped, else `ReloadAsync`; drop the result if a newer reload started (`IsLatestReload`); then raise `ViewRequested` with `FitToView`. Notify `ExpandDiffsCommand` when busy, plan or selection changes. Override `OpensDiffs => true` in `CodeLevelViewModel.cs` and `ComponentLevelViewModel.cs`. Add `WindowText.ExpandDiffs` ("_Expand Diffs") to `Desktop/Text/WindowText.cs`; add `ExpandDiffsMenuItem` (plain item, `Command="{Binding Map.Level.ExpandDiffsCommand}"`) after `ShowRemovedMenuItem` in `DiffsMenuItem` in `Desktop/Views/MainWindow.axaml`, with `public const string ExpandDiffsMenuItemName` in `MainWindow.axaml.cs`.
  - *Changed while building:* `IsPlanOpen` moved from `CodeLevelViewModel` to a `protected`
    property of `MapLevelViewModel`, which the command needs. The existing headless UI test
    `ViewMenuTests.DiffsSubmenu_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsShowOnlyDiffsOff` pins
    the Diffs submenu's items, so it now lists Expand Diffs too. T036 checks the bound command's
    `CanExecute`, as the other UI tests do for items in a closed submenu.
- [x] T038 [A1] REFACTOR: `MapLevelViewModel.OpenDiffs`: split into short steps (read and keep, apply, fit), arguments in locals, doc comments; re-run the A1 unit and headless UI tests.

## Phase 4: A2 Expand Diffs From Here, one box or several (request 4, 5, 6)

**Goal:** the box menu of build units and the system's own code boxes, for one box or several,
has Expand Diffs From Here while a plan is open. It opens only the diff boxes Expand Diffs would
open that are, are inside, or hold something reached from the starting boxes, then fits.
**Tested on its own:** `CodeIndexTests`, `ConnectionTraceTests`, `ReachedItemsTests`,
`DiffOpeningTests` with starting boxes, the level menu and command tests, and
`ExpandDiffsTests.ExpandDiffsFromHere_*`. Needs A1.

### Core: tracing

- [x] T039 [A2] RED (unit): `CoreTests/CodeMaps/CodeIndexTests.cs` `LinksAt_AMember_GivesTheCodeLinksAtEitherEnd`. Fails today: `LinksAt` doesn't exist.
- [x] T040 [A2] GREEN: Add `public IEnumerable<Integration> LinksAt(CodeBoxKey node)` to `Core/CodeMaps/CodeIndex.cs`, from a lookup of the code links by each end's node, built in the constructor beside `baseTypeLinks`.
- [x] T041 [A2] REFACTOR: `CodeIndex`: share the lookup building with `baseTypeLinks` / `derivedTypeLinks` if it reads clearer; re-run `CodeIndexTests`.
- [x] T042 [P] [A2] RED (unit): `CoreTests/CodeMaps/ConnectionTraceTests.cs` `From_AMember_ReachesWhatItCalls_AndWhatCallsIt`. Fails today: `ConnectionTrace` doesn't exist.
- [x] T043 [P] [A2] RED (unit): `ConnectionTraceTests.From_AMember_FollowsTheWholeChain` (A calls B, B calls C: C is reached; Q5). Fails today: no class.
- [x] T044 [P] [A2] RED (unit): `ConnectionTraceTests.From_AType_StartsFromItsMembersToo` (Q6). Fails today: no class.
- [x] T045 [P] [A2] RED (unit): `ConnectionTraceTests.From_ABuildUnit_StartsFromItAndAllItsCode`. Fails today: no class.
- [x] T046 [P] [A2] RED (unit): `ConnectionTraceTests.From_ABuildUnit_ReachesTheBuildUnitsItsSavedLinksAndSourceReferencesJoin`. Fails today: no class.
- [x] T047 [P] [A2] RED (unit): `ConnectionTraceTests.ReachingABuildUnitThroughABuildUnitLink_DoesNotReachItsCode` (Q16). Fails today: no class.
- [x] T048 [P] [A2] RED (unit): `ConnectionTraceTests.ReachingAMember_DoesNotReachTheTypeAroundIt_OrGoOnFromIt`. Fails today: no class.
- [x] T049 [A2] GREEN: Add `Core/CodeMaps/ConnectionTrace.cs` (`public static ReachedItems From(SoftwareSystem shown, CodeIndex index, IReadOnlyCollection<CodeBoxKey> starting, CodeGrouping grouping)`: start items are each starting box's item and the nodes inside it in the grouping (a build unit's box: the build unit and all its nodes); breadth first, a node reaches the far node of each `index.LinksAt` link, a build unit the far build unit of each link between build units in `shown.AllLinks()`) and `Core/CodeMaps/ReachedItems.cs` (the reached nodes and build units, with `Contains`).
- [x] T050 [A2] REFACTOR: `ConnectionTrace`: one short method per step (start items, next items of a node, next items of a build unit); doc comments; re-run `ConnectionTraceTests`.
- [x] T051 [P] [A2] RED (unit): `CoreTests/CodeMaps/ReachedItemsTests.cs` `Holds_ANamespaceBoxHoldingAReachedMember_IsTrue`. Fails today: `Holds` doesn't exist.
- [x] T052 [P] [A2] RED (unit): `ReachedItemsTests.Holds_ABuildUnitBoxOwningAReachedNode_IsTrue`. Fails today: no `Holds`.
- [x] T053 [P] [A2] RED (unit): `ReachedItemsTests.Holds_AComponentContextBoxHoldingAReachedBuildUnit_IsTrue`. Fails today: no `Holds`.
- [x] T054 [P] [A2] RED (unit): `ReachedItemsTests.Holds_APackageGroupBoxHoldingAPackageWithAReachedNode_IsTrue`. Fails today: no `Holds`.
- [x] T055 [P] [A2] RED (unit): `ReachedItemsTests.Holds_ATypeWithNothingReachedInIt_IsFalse`. Fails today: no `Holds`.
- [x] T056 [A2] GREEN: Add `public bool Holds(CodeMapBox box)` to `Core/CodeMaps/ReachedItems.cs` (a node box: its node is reached or is an ancestor of a reached node, through `CodeIndex.AncestorsOf` in the grouping; a build unit's or package's box: reached or owns a reached node; a component's or package group's box: holds a reached build unit or package, or one owning a reached node). It takes the `CodeIndex` and grouping it needs from `ConnectionTrace.From`.
- [x] T057 [A2] REFACTOR: `ReachedItems`: one private method per box kind; re-run `ReachedItemsTests`.
  - *Changed while building:* `ReachedItems` takes the shown system too (a package group's box
    holds a package by name, through `SoftwareSystem.GroupOfPackage`). Rather than one method per
    box kind at check time, its constructor works out every node key and owner that holds a
    reached item (`AddNodeHolders`, `AddOwnerHolders`), so `Holds` is two set lookups.

### Core: opening from starting boxes

- [x] T058 [A2] RED (unit): `DiffOpeningTests.Open_WithAStartingMember_OpensOnlyTheDiffBoxesHoldingSomethingItReaches`: two changed types; only the one holding a member the starting member calls opens. Fails today: `starting` is ignored, so both open.
- [x] T059 [A2] RED (unit): `DiffOpeningTests.Open_WithAStartingNamespace_OpensItsOwnChangedContents` (Q6). Fails today: `starting` ignored; passes only by chance if nothing else changed, so the test puts an unreached changed type beside it.
- [x] T060 [A2] RED (unit): `DiffOpeningTests.Open_WithAStartingMember_TracesThroughABoxThatStaysClosed` (A calls B in a closed unchanged type, B calls C in a changed type: C's type opens; Q11). Fails today: `starting` ignored, so an unrelated changed type beside it opens too.
- [x] T061 [A2] RED (performance): `PerfTests/MapActionTimingTests.cs` `CodeMapFor_OpeningDiffsFromABuildUnitOfTheCoreComponent_TakesASecondAtMost`: as T016, with one Core build unit as the starting box; assert `OpenedDiffs` isn't empty and the time is within `MapActionTarget`. Fails today: `starting` is ignored, so it opens what T016 opens; the assertion checks `OpenedDiffs` holds no box from an unrelated changed build unit set up in Given.
  - *Changed while building:* the test no longer checks that an "unrelated" build unit stays
    closed. In the real MiRead code, starting from the SIS adapters build unit reaches the business
    build unit (`SeasonalReadingPlan`) through code links, and any build-unit start lands in one
    big linked cluster covering most of the code, so no build unit is unrelated. It keeps the
    build-unit start (the heavy trace) and checks `OpenedDiffs` isn't empty and the time; which
    boxes open is proven by `DiffOpeningTests` and T064.
- [x] T062 [A2] GREEN: In `Core/Planning/DiffOpening.cs`, when `starting` isn't empty, run `ConnectionTrace.From(shown, index, starting, query.Grouping)` once and only collect boxes `ReachedItems.Holds`.
- [x] T063 [A2] REFACTOR: `DiffOpening`: the "holds something reached" filter as its own predicate; re-run `DiffOpeningTests` and T061 in Release (if over target, keep the trace from re-walking items it has seen and cache `Holds` per box key, then run it again).
- [x] T064 [A2] RED (unit): `OpenSystemApiPlanTests.CodeMapFor_WithOpenDiffsFromAStartingBox_OpensOnlyTheReachedDiffs`. Fails today: `OpenSystemApi` doesn't pass `OpenDiffs.StartingBoxes` on (T017), so every diff box opens.
  - *Changed while building:* built on `CodeMapBuilderTests.SystemWithApiCode` (two types), since
    `FlowPlans` has only one type: plans changes to `Save` and `Run`, starts from `Line.Total`, and
    checks `Order` opens and `Root` doesn't.
- [x] T065 [A2] GREEN: In `Core/ApiAdapters/OpenSystemApi.cs` / `CodeMapMapper.cs`, map `OpenDiffs.StartingBoxes` to `CodeBoxKey`s (through the same mapping `Expanded` uses) and pass them to `DiffOpening.Open`.
- [x] T066 [A2] REFACTOR: re-run `OpenSystemApiTests`, `OpenSystemApiPlanTests`; tidy the mapping helper.

### Desktop: which boxes take it

- [x] T067 [P] [A2] RED (unit): `DesktopTests/ViewModels/MapBoxViewModelTests.cs` `IsSystemCode_ForABuildUnitBox_IsTrue`, `IsSystemCode_ForANodeInABuildUnit_IsTrue`, `IsSystemCode_ForAPackage_IsFalse`, `IsSystemCode_ForANodeInAPackage_IsFalse`, `IsSystemCode_ForAPackageGroup_IsFalse`, `IsSystemCode_ForAComponentContextBox_IsFalse`, `IsSystemCode_ForAFlowNode_IsFalse` (Q9, Q15). Fail today: `IsSystemCode` doesn't exist.
- [x] T068 [A2] GREEN: Add `public bool IsSystemCode` to `Desktop/ViewModels/MapBoxViewModel.cs`: an own build unit's box (component level, by its ID), or a box whose `Node.Owner.BuildUnit` isn't null.
- [x] T069 [A2] REFACTOR: doc comment; re-run `MapBoxViewModelTests`.

### Desktop: menu and command

- [x] T070 [A2] RED (unit): `CodeLevelViewModelTests.BoxMenu_OnATypeUnderAPlan_HasExpandDiffsFromHere_RightAfterExpand`. Fails today: no such item.
- [x] T071 [A2] RED (unit): `CodeLevelViewModelTests.BoxMenu_OnATypeWithNoPlanOpen_HasNoExpandDiffsFromHere` (Q10). **Guard test**: passes today; guards that the item stays plan-only once it exists.
- [x] T072 [A2] RED (unit): `CodeLevelViewModelTests.BoxMenu_OnAPackage_HasNoExpandDiffsFromHere` (Q9). **Guard test**: passes today; guards the box kinds once the item exists.
- [x] T073 [A2] RED (unit): `CodeLevelViewModelTests.SelectionMenu_WithATypeAndAPackageSelected_HasExpandDiffsFromHere` (Q13). Fails today: no such item.
- [x] T074 [A2] RED (unit): `CodeLevelViewModelTests.SelectionMenu_WithOnlyPackagesSelected_HasNoExpandDiffsFromHere`. **Guard test**: passes today.
- [x] T075 [A2] RED (unit): `CodeLevelViewModelTests.ExpandDiffsFromHere_SendsTheShownSelectedSystemCodeBoxesAsStartingBoxes`: a type, a member, a package and a hidden type selected; `OpenDiffs.StartingBoxes` holds the type and the member only. Fails today: no command.
- [x] T076 [A2] RED (unit): `CodeLevelViewModelTests.ExpandDiffsFromHere_AfterOpening_AsksTheMapToFitToView`. Fails today: no command.
- [x] T077 [A2] RED (unit): `ComponentLevelViewModelTests.ExpandDiffsFromHere_OnABuildUnitWithNoCodeYet_StartsFromTheBuildUnit` (`CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(...))`). Fails today: no command.
- [x] T078 [A2] RED (unit): `ComponentLevelViewModelTests.BoxMenu_OnABuildUnitUnderAPlan_HasExpandDiffsFromHere` and `SelectionMenu_WithTwoBuildUnits_HasExpandDiffsFromHere`. Fail today: no such item.
- [x] T079 [A2] RED (headless UI): `UiTests/ExpandDiffsTests.cs` `ExpandDiffsFromHere_OnAMember_OpensOnlyTheChangedBoxesLinkedToIt`: two changed types on a code level, the right-clicked member calls into one; after Expand Diffs From Here only that type shows its contents. Fails today: no such menu item.
- [x] T080 [A2] GREEN: Add `MapText.ExpandDiffsFromHere` ("Expand Diffs From Here") to `Desktop/Text/MapText.cs`. In `Desktop/ViewModels/MapLevelViewModel.cs` add `[RelayCommand(CanExecute = nameof(CanExpandDiffsFromHere))] ExpandDiffsFromHere()` (`OpensDiffs`, `IsPlanOpen`, `!IsBusy`, at least one shown selected box `IsSystemCode`) running `OpenDiffs` with `StartingRefOf` of each such box, `protected virtual CodeBoxRef StartingRefOf(MapBoxViewModel box)` (the box's `Node`), and `protected IEnumerable<MapMenuItemViewModel> DiffMenuItems()` (the item while a plan is open and a qualifying box is selected). Override `StartingRefOf` in `ComponentLevelViewModel.cs` for an own build unit (from its ID). In both levels' `LevelBoxMenuItems` add `DiffMenuItems()` right after `ExpandOrCollapseMenuItem()`, and in both `SelectionMenuItems` add them before Remove Selected. Notify the command on selection change.
- [x] T081 [A2] REFACTOR: the two levels' menu building: no repeated qualifying check (one `HasSystemCodeSelected()` in the base); re-run the A2 unit and headless UI tests.
  - *Changed while building:* the guard tests T071, T072 and T074 name `MapText.ExpandDiffsFromHere`,
    so they couldn't compile before T080; they first ran (and passed) right after it. The own build
    unit's box qualifies through `MapBoxViewModel.IsSystemCode` itself (its `Status`), so the
    component level only overrides `StartingRefOf`.

## Phase 5: A3 Hide Everything Else, one box or several (request 7, 8, 9)

**Goal:** the box menu of build units and the system's own code boxes, for one box or several,
with or without a plan, has Hide Everything Else. It hides every shown box but the qualifying
selected ones, their holders and their contents, into Hide's list, from which the existing Show
Hidden…, Show All Hidden and Show Connected Nodes bring them back.
**Tested on its own:** `EverythingElseTests`, the level tests and `HideTests.HideEverythingElse_*`.
Needs only `IsSystemCode` (T068) from A2.

- [x] T082 [P] [A3] RED (unit): `DesktopTests/ViewModels/EverythingElseTests.cs` `BoxesToHide_KeepsTheSelectedBox_ItsHolders_AndItsContents`. Fails today: `EverythingElse` doesn't exist.
- [x] T083 [P] [A3] RED (unit): `EverythingElseTests.BoxesToHide_HidesTheSiblingsInsideAHolder` (Q12). Fails today: no class.
- [x] T084 [P] [A3] RED (unit): `EverythingElseTests.BoxesToHide_GivesOnlyTheTopMostBoxOfAHiddenBranch`. Fails today: no class.
- [x] T085 [P] [A3] RED (unit): `EverythingElseTests.BoxesToHide_WithTwoSelectedBoxesInDifferentBranches_KeepsBoth`. Fails today: no class.
- [x] T086 [A3] GREEN: Add `Desktop/ViewModels/EverythingElse.cs` (`public static IReadOnlyList<MapBoxViewModel> BoxesToHide(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlySet<string> selectedKeys)`: a box is kept when it's selected, holds a selected box, or is inside one; walk from the top, return each box that isn't kept without walking into it).
- [x] T087 [A3] REFACTOR: `EverythingElse`: guard clauses, doc comments; re-run `EverythingElseTests`.
- [x] T088 [A3] RED (unit): `CodeLevelViewModelTests.HideEverythingElse_HidesEveryOtherBox_AndListsThemInHiddenBoxes`. Fails today: `HideEverythingElseCommand` doesn't exist.
- [x] T089 [A3] RED (unit): `CodeLevelViewModelTests.HideEverythingElse_WithATypeAndAPackageSelected_HidesThePackageToo` (Q13). Fails today: no command.
- [x] T090 [A3] RED (unit): `CodeLevelViewModelTests.HideEverythingElse_ABoxBroughtBackFromShowOnlyDiffs_IsHiddenAgain`: a box in `shownByHand` that isn't kept ends up hidden. Fails today: no command.
- [x] T091 [A3] RED (unit): `CodeLevelViewModelTests.HideEverythingElse_WithNoPlanOpen_CanRun` (Q14). Fails today: no command.
- [x] T092 [A3] RED (unit): `CodeLevelViewModelTests.ShowAllHidden_AfterHideEverythingElse_BringsEveryBoxBack` (request 9). Fails today: no command.
- [x] T093 [A3] RED (unit): `CodeLevelViewModelTests.BoxMenu_OnAType_HasHideEverythingElse_AfterHide` and `SelectionMenu_WithSeveralSelected_HasHideEverythingElse`. Fail today: no such item.
- [x] T094 [A3] RED (unit): `CodeLevelViewModelTests.BoxMenu_OnAPackage_HasNoHideEverythingElse`. **Guard test**: passes today.
- [x] T095 [A3] RED (unit): `ComponentLevelViewModelTests.HideEverythingElse_OnABuildUnit_HidesTheOtherBuildUnitsAndPackages`. Fails today: no command.
- [x] T096 [A3] RED (headless UI): `UiTests/HideTests.cs` `HideEverythingElse_FromATypesMenu_LeavesOnlyTheTypeAndTheBoxesHoldingIt`. Fails today: no such menu item.
- [x] T097 [A3] GREEN: Add `MapText.HideEverythingElse` ("Hide Everything Else") to `Desktop/Text/MapText.cs`. In `Desktop/ViewModels/MapLevelViewModel.cs` add `[RelayCommand(CanExecute = nameof(CanHideEverythingElse))] HideEverythingElse()` (at least one shown selected box `IsSystemCode`, `!IsBusy`): take those boxes' keys, `EverythingElse.BoxesToHide(Boxes, keys)`, add each to `hidden` (`HiddenBoxViewModel.Of`) and remove it from `shownByHand` and `shownRemovedByHand`, then `OnHiddenChanged()`; and `protected IEnumerable<MapMenuItemViewModel> HideEverythingElseMenuItems()` (the item when a qualifying box is selected). In both levels add it right after `HideMenuItem()` in `LevelBoxMenuItems`, and to `SelectionMenuItems` before Remove Selected. Notify the command on selection change.
- [x] T098 [A3] REFACTOR: share the "add to Hide's list" step between `Hide` and `HideEverythingElse`; re-run the A3 unit and headless UI tests and `HideTests`.
  - *Changed while building:* four older tests pin a box menu's exact items, and a type's or a
    build unit's menu now has Hide Everything Else after Hide, so their lists gained it:
    `CodeLevelViewModelTests.MapMenu_IsEmpty_NoAddRenameRemove` and
    `BoxMenuItems_TypeWithASpot_IncludeOpenInEditorBeforeHideWithShortcutG`,
    `ComponentLevelViewModelTests.BoxMenu_OnABuildUnitOfAnotherComponent_CanOpenAndExpandButNotEditOrRemove`
    and the headless `BuildUnitMenuTests.RightClickABuildUnit_ShowsOpenEditRenameEditCodeGenerateExpandHideRemove`.
    The guard test T094 names `MapText.HideEverythingElse`, so it first ran (and passed) after T097.
    The shared step is `AddToHidden`, done with T097.

## Phase 6: A4 Focus on a call stack (request 10)

**Goal:** Hide Everything Else, then Expand Diffs From Here on the same boxes, opens only the
changed boxes among them. No new code.
**Tested on its own:** one headless UI test. Needs A2 and A3.

- [x] T099 [A4] RED (headless UI, **guard test**): `UiTests/ExpandDiffsTests.cs` `HideEverythingElse_ThenExpandDiffsFromHere_OpensOnlyTheChangedBoxesInTheSelection`: select a member and the type it calls into, Hide Everything Else, then Expand Diffs From Here; the selected changed type opens, and a changed type it reaches that was hidden stays hidden. Passes once A2 and A3 are done; guards that they work together.
- [x] T100 [A4] REFACTOR: none expected; re-run `ExpandDiffsTests`.

## Phase 7: A5 Command-line app (request 11)

No change. Covered by the full-suite run in Polish (`OpenDiffs` defaults to null, so its reads are
unchanged).

## Phase 8: Polish

- [x] T101 [P] Apply the `components/vizarchitect-app-desktop/conventions.md` changes in [doc-changes.md](architecture/doc-changes.md) to `docs/architecture/components/vizarchitect-app-desktop/conventions.md`.
- [x] T102 [P] Apply the `components.md` changes in doc-changes.md to `docs/architecture/components/vizarchitect-app-desktop/components.md`.
- [x] T103 [P] Apply the Core.Api changes in doc-changes.md to `docs/architecture/modules/VizArchitect.Core.Api.md`.
- [x] T104 [P] Apply the Core changes in doc-changes.md to `docs/architecture/modules/VizArchitect.Core.md`.
  - *Changed while building (T101–T104):* the docs name what was built: `LevelHiding.IsHidden`
    (not `IsHiddenNow`), `HideEverythingElseMenuItems()` (not `HideEverythingElseMenuItem()`),
    `StartingRefOf` on the base level, `ReachedItemsTests` beside `ConnectionTraceTests`, and new
    helper rows for `LevelHiding`, `DiffOpenings` and `EverythingElse`. `IsSystemCode` also covers
    an own build unit's box with no code (by its `Status`) and never a method flow's boxes.
- [x] T105 Run `dotnet test VizArchitect.sln` (unit, integration, headless UI, the command-line app's tests) and the performance suite in Release; all pass.
  - *Result:* the solution's suites pass (CLI 242, Core 1090, Core integration 135, Desktop 991,
    Desktop integration 2, headless UI 324) except
    `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly`, which also fails
    on the clean tree (see T005). The performance suite: 14 pass, including both Expand Diffs
    timings; 5 stop at setup because `MIREAD_SOURCE` (MiRead's source folder) isn't set here,
    before any timing, and don't touch this work.

## Phase 9: A2 revised: Expand Diffs From Here follows branches (request 5.1.1, 5.1.4, Q17–Q20)

Added after Phases 1–8 were built, when the request changed (commit `4e31e62`). See the
"Revised after the request's non-diff tweak" note in
[system-architecture.md](architecture/system-architecture.md).

**Goal:** the trace follows branches, one way each (down: a link's source to its target; up:
target to source), through any number of items, changed or not, and keeps a branch only up to its
last diff item. The starting box and everything inside it still count. A starting box that isn't a
diff finds the diffs connected to it the same way. Only Core changes: no endpoint, DTO or desktop
change.
**Tested on its own:** `ConnectionTraceTests`, `DiffOpeningTests` (the new and the existing
starting-box cases), `OpenSystemApiPlanTests.CodeMapFor_WithOpenDiffsFromAStartingBox_*` and T061
in Release. Needs Phase 4.

Suites (from their When to use): **unit** (logic in `ConnectionTrace` and `DiffOpening`),
**performance** (the trace now walks twice per direction; T061 already times this exact read, so
it's re-run as a guard rather than a new test). No **headless UI** test: the UI tests answer
`CodeMapFor` from `FakeOpenSystem`, so they can't see the trace, and no menu or what the desktop
draws changes. No integration or release test: nothing reads the disk or adds a dependency.

Paths as in the header. Diff items in `ConnectionTraceTests` are given as a set; in
`DiffOpeningTests` and `OpenSystemApiPlanTests` they come from the plan (`Describes(...)`).

### Core: the trace follows branches

- [x] T106 [A2] RED (unit): In `CoreTests/CodeMaps/ConnectionTraceTests.cs`, change the `Trace` helper to `Trace(SoftwareSystem system, IReadOnlyCollection<CodeBoxKey> diffs, params CodeBoxKey[] starting)`, calling `ConnectionTrace.From(system, index, starting, CodeGrouping.Namespace, diffs.Contains)`. Update the seven existing tests so each still describes something true under Q17–Q20 by naming the diffs its branches end at: rename `From_AMember_ReachesWhatItCalls_AndWhatCallsIt` to `From_AMember_ReachesTheDiffsItCalls_AndTheDiffsThatCallIt` (diffs: `Core.Store.Write`, `Shop.Root.Run`); rename `From_AMember_FollowsTheWholeChain` to `From_AMember_FollowsABranchThroughUnchangedItemsToADiff` (Run calls Save calls Write; diff: Write only; assert Save and Write are reached); `From_AType_StartsFromItsMembersToo` and `From_ABuildUnit_StartsFromItAndAllItsCode` (diff: Write); `From_ABuildUnit_ReachesTheBuildUnitsItsSavedLinksAndSourceReferencesJoin` (diffs: the Core and Web build units' boxes); `ReachingABuildUnitThroughABuildUnitLink_DoesNotReachItsCode` (diffs: the Core box, Write, `Json.Convert.Write`, so the "not reached" asserts aren't explained by the cut); `ReachingAMember_DoesNotReachTheTypeAroundIt_OrGoOnFromIt` (diffs: Write, `T:Core.Store`, Read, Save). Fails today: `From` has no `isDiff` parameter, so the tests don't compile.
- [x] T107 [P] [A2] RED (unit): `ConnectionTraceTests.From_AMember_StopsABranchAtItsLastDiff`: Run calls Save, Save calls Write; diff: Save. Assert Save is reached and Write isn't (Q17). Fails today: the whole chain is reached, Write included.
- [x] T108 [P] [A2] RED (unit): `ConnectionTraceTests.From_AMember_DropsABranchWithNoDiff`: Run calls Save, Save calls Write; no diffs. Assert Run is reached (the starting item always counts) and Save and Write aren't (Q17). Fails today: Save and Write are reached.
- [x] T109 [P] [A2] RED (unit): `ConnectionTraceTests.From_AMember_NeverTurnsAround`: Run calls Save, and `Core.Store.Write` calls Save; diffs: Save, Write. From Run, assert Save is reached and Write isn't (Q20). Fails today: the trace goes both ways from Save and reaches Write.
- [x] T110 [P] [A2] RED (unit): `ConnectionTraceTests.From_AnUnchangedMember_GoesUpThroughItsCallersToTheLastDiff`: Run calls Save, Save calls Write, and `Core.Store.Read` calls Run; diff: Run. From Write (unchanged), assert Save and Run are reached and Read isn't (5.1.4, Q18). Fails today: Read is reached.
- [x] T111 [P] [A2] RED (unit): `ConnectionTraceTests.From_ABuildUnit_FollowsBuildUnitLinksOneWay_ToTheLastDiff`: a saved link Web → Api and a source reference Api → Core; diff: the Web build unit's box. From the Api box, assert Web is reached and Core isn't (Q17, Q19). Fails today: Core is reached.
- [x] T112 [P] [A2] RED (unit), guard test: `ConnectionTraceTests.From_AType_FollowsInheritsDown_AndImplementsUp`: `Inherits(Api, "T:Shop.Orders.Order", Api, "T:Shop.Root")`, and Core code with `Implements(Core, "T:Core.Store", Api, "T:Shop.Orders.Order")`; diffs: `T:Shop.Root`, `T:Core.Store`. From Order, assert both are reached (Q19). Passes under today's rules; it fails now only because `From` has no `isDiff` parameter.
- [x] T113 [P] [A2] RED (unit), guard test: `ConnectionTraceTests.From_AMember_InALoop_Ends`: Run calls Save, Save calls Run; diff: Save. Assert the call returns and Save is reached. Passes under today's rules; fails now only because `From` has no `isDiff` parameter.

### Core: opening from starting boxes, along branches

- [x] T114 [A2] RED (unit): `CoreTests/Planning/DiffOpeningTests.cs` `Open_WithAStartingMember_DoesNotOpenAChangedBoxPastTheLastDiff`: `SystemWithApiCode` with Run calls Save and Save calls Total; plan `Describes(SaveMember)` and `Describes(LineType)`; query on `ShopNamespace`; start from `RunMember`. Assert `Opened` contains `OrderType` and not `LineType` (Total is past the last diff, Save). Fails today: Total is reached, so Line, a closed diff box holding it, opens.
  - *Changed while building (T114, T116):* the file's `Describes` plans only members, so a type's
    change uses a new `DescribesType` helper beside it.
- [x] T115 [A2] RED (unit): `DiffOpeningTests.Open_WithAStartingMember_DoesNotOpenAChangedBoxReachedOnlyByTurningAround`: Run calls Save and Total calls Save; plan `Describes(SaveMember)` and `Describes(TotalMember)`; start from `RunMember`. Assert `Opened` contains `OrderType` and not `LineType` (Q20). Fails today: the trace turns at Save and reaches Total.
- [x] T116 [A2] RED (unit): `DiffOpeningTests.Open_WithAnUnchangedStartingMember_OpensTheDiffsOnItsBranchesOnly`: Run calls Save and Save calls Total; plan `Describes(RunMember)` and `Describes(LineType)`; start from `SaveMember` (unchanged). Assert `Opened` contains `RootType` (up to Run) and not `LineType` (the down branch, Save to Total, has no diff item) (5.1.4). Fails today: Total is reached, so Line opens.
- [x] T117 [A2] GREEN: In `Core/CodeMaps/ConnectionTrace.cs`, give `From` a last parameter `Func<CodeBoxKey, bool> isDiff`. Keep the start items (each starting box's item and the nodes inside it) always reached. Then, for down and for up: (1) **walk** breadth first from the start items one way only: a node's next items are the far nodes of `index.LinksAt(item)` links where the item is the link's source node (down) or its target node (up); a build unit's are the build units its links between build units reach from source to target (down) or target to source (up), from two lookups built from `shown.AllLinks()`; (2) **cut**: from the walked items that `isDiff`, walk back the other way through walked items only; every item met is kept. Reached = start items, plus what each direction kept. Doc comments say "branch" and cite the cut.
- [x] T118 [A2] GREEN: In `Core/Planning/DiffOpening.cs`, add `private static bool IsDiffItem(CodeIndex index, PlannedSystem planned, CodeBoxKey item)`: for a node, `PlanItemRef.ForCode(SoftwareSystem.ItemKindOf(node.Kind), item.Owner, item.Key)` with the node from `index.NodeOf` (not a diff when not found); for a build unit, `PlanItemRef.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!)`; then `DiffFocus.IsDiff(planned.StatusOf(ref))`. Pass `item => IsDiffItem(index, planned, item)` to `ConnectionTrace.From` in `ToOpen` (which then takes `planned`). Lands with T117: `From`'s new parameter breaks the build until this is in.
- [x] T119 [A2] REFACTOR: `ConnectionTrace`: one short method per step (start items, walk, cut, next items down / up for a node and for a build unit); `ConnectionTrace` and `ReachedItems` doc comments match the new rules; no leftover "both ways" wording. Re-run `ConnectionTraceTests`, `ReachedItemsTests`, `DiffOpeningTests`.
- [x] T120 [A2] RED (unit), guard test: re-run `OpenSystemApiPlanTests.CodeMapFor_WithOpenDiffsFromAStartingBox_OpensOnlyTheReachedDiffs` and the other `OpenSystemApi*Tests`. They should pass unchanged (starting from `Line.Total`, Order still opens because it holds the starting box). If one fails, fix the test's setup only when it relied on the old whole-chain rule, and say so under this task.
- [x] T121 [A2] Performance guard: re-run T061 (`MapActionTimingTests.CodeMapFor_OpeningDiffsFromABuildUnitOfTheCoreComponent_TakesASecondAtMost`) and T016 in Release. If over `MapActionTarget`, keep each walk to one visit per item and remember `isDiff` per item in `DiffOpening`, then run it again.

### Polish for the revision

- [x] T122 [P] Apply the `modules/VizArchitect.Core.md` replacements under "After the non-diff tweak" in [doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md`.
- [x] T123 [P] Apply the `components/vizarchitect-app-desktop/conventions.md` replacement under "After the non-diff tweak" in doc-changes.md to `docs/architecture/components/vizarchitect-app-desktop/conventions.md`.
- [x] T124 Run `dotnet test VizArchitect.sln` and the performance suite in Release; all pass (apart from the known failures recorded under T105, if they still fail on a clean tree).
  - *Result:* CLI 242, Core 1100, Core integration 135, Desktop 991, Desktop integration 2,
    headless UI 324 pass. The only failure is the known
    `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly` (T005, T105).
    Performance: 14 pass, including both Expand Diffs timings (T016, T061); the same 5 as T105
    stop at setup because `MIREAD_SOURCE` isn't set.

## Phase 10: A2 revised: Expand Diffs From Here brings back the hidden call stack (request 5.1.5, 5.2, 9, 10, Q21–Q23)

Added after Phase 9 was built, when the request changed (feedback on the first build: with a test
method selected, Hide Everything Else, then Expand Diffs From Here showed nothing). See the
"Revised after the request's feedback that From Here brings back hidden boxes" note in
[system-architecture.md](architecture/system-architecture.md).

**Goal:** Core answers `CodeMapDto.CallStack` (the boxes on the opened map that are or hold a
reached item). Before keeping the opened boxes, the level brings back the hidden ones among them:
out of Hide's list (their children off the call stack go into Hide's list in their place), out of
Show Only Diffs (unless only Primarily Nodes hides them) and out of Show Removed. Then `KeptOf` runs
over the hiding as it will be. View → Expand Diffs still brings nothing back.
**Tested on its own:** `DiffOpeningTests` and `OpenSystemApiPlanTests` (`CallStack`),
`LevelHidingTests`, `HiddenCallStackTests`, the From Here cases in `CodeLevelViewModelTests` and
`ComponentLevelViewModelTests`, and `ExpandDiffsTests` (headless UI). Needs Phase 9.

Suites (from their When to use): **unit** (logic in `DiffOpening`, the mapper, `LevelHiding`,
`HiddenCallStack` and the level view models), **headless UI** (what the map shows changes: hidden
boxes come back; the UI tests' fake answers `CallStack`, so they see the desktop's part),
**performance** (one more pass over the opened map; T061 already times this read, re-run as a
guard). No integration or release test: nothing reads the disk or adds a dependency.

Paths as in the header.

### Core: naming the call stack

- [x] T125 [A2] RED (unit): `CoreTests/Planning/DiffOpeningTests.cs` `Open_WithAStartingMember_NamesTheBoxesHoldingAReachedItem_AsTheCallStack`: `SystemWithApiCode` with Run calls Save; plan `Describes(SaveMember)`; query on `ShopNamespace`; start from `RunMember`. Assert `CallStack` contains `RunMember`, `RootType`, `SaveMember` and `OrderType`, and not `LineType`. Fails today: `DiffOpeningResult` has no `CallStack`, so the test doesn't compile.
  - *Changed while building:* `RunMember` isn't asserted: Root isn't a diff, so it stays closed
    and Run isn't on the map. `RootType` is asserted in its place.
- [x] T126 [P] [A2] RED (unit): `DiffOpeningTests.Open_WithNoStartingBoxes_HasAnEmptyCallStack`: plan `Describes(SaveMember)`, no starting boxes. Assert `CallStack` is empty (View → Expand Diffs brings nothing back). Fails today: no `CallStack`.
- [x] T127 [P] [A2] RED (unit): `DiffOpeningTests.Open_WithAStartingMember_PutsTheClosedHolderOfAnUnchangedMiddleStepOnTheCallStack`: Run calls Save, Save calls Total; plan `Describes(TotalMember)` only; start from `RunMember`. Assert `CallStack` contains `OrderType` (closed, holding the unchanged Save) and `LineType`, and not `SaveMember` (not on the map, since Order isn't a diff and stays closed) (Q22). Fails today: no `CallStack`.
  - *Changed while building:* Order holds the nested Line type, so a change under Total makes
    Order a diff and it opens. The test instead starts from Total, which calls the unchanged Run,
    which calls the changed Save; it asserts the closed, unchanged Root is on the call stack and
    Run isn't.
- [x] T128 [A2] GREEN: In `Core/Planning/DiffOpeningResult.cs` add `IReadOnlyList<CodeBoxKey> CallStack`. In `Core/Planning/DiffOpening.cs`, keep the `ReachedItems` the trace gives (none with no starting boxes) and add `private static List<CodeBoxKey> CallStackOf(CodeMap map, ReachedItems? reached)`: every box of the last map, any depth, outermost first, that `reached.Holds`; empty when `reached` is null. `Open` returns it.
- [x] T129 [A2] RED (unit): `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs` `CodeMapFor_WithOpenDiffsFromAStartingBox_AnswersTheCallStack` (the same setup as `CodeMapFor_WithOpenDiffsFromAStartingBox_OpensOnlyTheReachedDiffs`; assert `CallStack` holds the starting box's ref and the opened Order's ref), plus `CodeMapFor_WithOpenDiffsAndNoStartingBoxes_AnswersAnEmptyCallStack` and `CodeMapFor_WithoutOpenDiffs_AnswersNoCallStack` (null). Fails today: `CodeMapDto` has no `CallStack`.
- [x] T130 [A2] GREEN: In `Api/CodeMapDto.cs` add `IReadOnlyList<CodeBoxRef>? CallStack = null` after `OpenedDiffs`, with a param doc. In `Core/ApiAdapters/` (`OpenSystemApi.CodeMapFor` and `CodeMapMapper`), map `DiffOpeningResult.CallStack` the way `Opened` is mapped to `OpenedDiffs`; null when `OpenDiffs` wasn't asked. Update `CodeMapRequest.OpenDiffs`'s doc to name `CallStack` too.
- [x] T131 [A2] REFACTOR: `DiffOpening`: the trace runs once and feeds both `ToOpen` and `CallStackOf` (no second trace); doc comments on `DiffOpening`, `DiffOpeningResult` and `CodeMapDto` name the call stack. Re-run `DiffOpeningTests`, `ConnectionTraceTests`, `OpenSystemApi*Tests`.
  - *Result:* done in T128 (`ReachedFrom` once, `BoxesToOpen` became the shared `BoxesWhere`). 211 tests pass.

### Desktop: which hidden boxes come back

- [x] T132 [A2] RED (unit): new `DesktopTests/ViewModels/LevelHidingTests.cs`: `IsHiddenByDiffsOnlyItself_ForABoxOutsideOnlyWithPrimarilyNodes_IsFalse`; `IsHiddenByDiffsOnlyItself_ForABoxOutsideWithoutPrimarilyNodes_IsTrue`; `IsHiddenByDiffsOnlyItself_ForABoxBroughtBackByHand_IsFalse`; `With_TakesTheUnhiddenKeysOutOfHidesList_AndPutsTheNewlyHiddenIn`; `With_BringsBackTheDiffsOnlyAndRemovedKeys`. Fails today: `IsHiddenByDiffsOnlyItself`, `With` and `BroughtBackBoxes` don't exist.
- [x] T133 [A2] GREEN: `Desktop/ViewModels/BroughtBackBoxes.cs` (sealed record: `UnhiddenKeys`, `DiffsOnlyKeys`, `RemovedKeys` as `IReadOnlySet<string>`, `NewlyHidden` as `IReadOnlyList<MapBoxViewModel>`, `IsEmpty`, and a static `None`). In `Desktop/ViewModels/LevelHiding.cs` add `IsHiddenByDiffsOnlyItself(box)` (Show Only Diffs on, not in `shownByHand`, `DiffMarks.IsOutside(false, isShowingRemoved)`) and `With(BroughtBackBoxes)` (a new rule, same settings, hidden keys minus `UnhiddenKeys` plus `NewlyHidden`'s keys, `shownByHand` plus `DiffsOnlyKeys`, `shownRemovedByHand` plus `RemovedKeys`; the given sets aren't changed).
- [x] T134 [A2] RED (unit): new `DesktopTests/ViewModels/HiddenCallStackTests.cs`, over hand-built `MapBoxViewModel` trees (namespace > types > members) and a `LevelHiding`, with `refOf = box => box.Node`:
  - `BroughtBack_AHiddenBoxOnTheCallStack_IsUnhidden_AndItsChildrenOffTheCallStackHidden` (5.1.5.1, 5.1.5.3);
  - `BroughtBack_GoesDownThroughTheCallStackInsideABroughtBackBox_HidingEachOnesOtherChildren`;
  - `BroughtBack_AHiddenBoxOffTheCallStack_StaysHidden`;
  - `BroughtBack_AShownBoxOnTheCallStack_LeavesItsChildrenShown` (additive: nothing already shown is hidden);
  - `BroughtBack_ABoxShowOnlyDiffsHides_IsBroughtBackFromIt`;
  - `BroughtBack_ABoxOnlyPrimarilyNodesHides_StaysOff` (Q23);
  - `BroughtBack_ARemovedBoxShowRemovedHides_IsBroughtBackFromIt`;
  - `BroughtBack_WithAnEmptyCallStack_IsEmpty`.
  Fails today: `HiddenCallStack` doesn't exist.
- [x] T135 [A2] GREEN: `Desktop/ViewModels/HiddenCallStack.cs`, static, `BroughtBack(IReadOnlyList<MapBoxViewModel> boxes, IReadOnlyCollection<CodeBoxRef> callStack, Func<MapBoxViewModel, CodeBoxRef?> refOf, LevelHiding hiding)` as [desktop/class-diagram.md](architecture/desktop/class-diagram.md) describes: walk from the top only into boxes on the call stack; Hide's list → `UnhiddenKeys`, and inside such a box (at any depth along the call stack) each child off the call stack → `NewlyHidden`; Show Only Diffs (`IsHiddenByDiffsOnly` and `IsHiddenByDiffsOnlyItself`) → `DiffsOnlyKeys`; Show Removed → `RemovedKeys`. Needs `LevelHiding.IsHiddenByHide(box)` or the hidden-keys check exposed; add it as a public member if so.
  - *Changed while building:* `IsHiddenByHide` was added to `LevelHiding` in T133, with a test in
    `LevelHidingTests`. A box on the call stack that only Primarily Nodes hides isn't walked into,
    since everything inside it stays off the map.
- [x] T136 [A2] REFACTOR: `HiddenCallStack`, `BroughtBackBoxes`, `LevelHiding`: one short method per rule, doc comments cite 5.1.5 and Q23, no logic in parameter lists. Re-run `LevelHidingTests`, `HiddenCallStackTests`, `DiffOpeningsTests`.

### Desktop: the level brings them back

- [x] T137 [A2] RED (unit): `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `ExpandDiffsFromHere_BringsBackAHiddenBoxOnTheCallStack_AndKeepsItOpen`: like `OpenSystemAnsweringOrderOpened`, but the answer to an `OpenDiffs` read with starting boxes also gives `CallStack = { RootRef, the Run member's ref, OrderRef, the Save member's ref }`; hide Order with Hide; select Root's Run (or Root) and run `ExpandDiffsFromHereCommand`. Assert Order isn't in `HiddenBoxes`, is in `AllBoxes`, and `Expanded` contains `OrderRef`.
  - *Changed while building:* `Expanded` is protected, so the test checks the next map request's
    `Expanded` after `Refresh()`, as the other Expand Diffs tests do. Fails today: the level ignores `CallStack`, and `KeptOf` drops Order because it's hidden.
- [x] T138 [P] [A2] RED (unit): `CodeLevelViewModelTests.ExpandDiffsFromHere_HidesTheChildrenOffTheCallStack_OfABroughtBackBox`: Order holds Save and an unchanged `Load()`; `CallStack` names Order and Save only; Order hidden. Assert `HiddenBoxes` holds `Load()`'s key and not Order's. Fails today: Order stays hidden.
- [x] T139 [P] [A2] RED (unit): `CodeLevelViewModelTests.ExpandDiffs_FromTheViewMenu_BringsNothingBack`, guard test: the answer gives `CallStack` empty; a hidden Order stays in `HiddenBoxes`. Passes today; guards 5.2's "the View menu Expand Diffs never brings a hidden box back".
- [x] T140 [P] [A2] RED (unit): `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `ExpandDiffsFromHere_BringsBackAHiddenBuildUnitOnTheCallStack`: an own build unit's box (named by its ID, with no code box ref), hidden with Hide; the answer's `CallStack` names it by `CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(...))`. Assert it isn't in `HiddenBoxes` afterwards. Fails today: nothing is brought back.
- [x] T141 [A2] GREEN: In `Desktop/ViewModels/MapLevelViewModel.cs`: add `protected virtual CodeBoxRef? BoxRefOf(MapBoxViewModel box)` (`box.Node`), and make `StartingRefOf` use it; override it in `ComponentLevelViewModel` (an own build unit's ref from its ID, as `StartingRefOf` did there, which then goes).
  - *Changed while building:* `StartingRefOf` stays as a private one-line helper over `BoxRefOf`. In `ReadKeptDiffs`, compute `BroughtBackBoxes broughtBack = HiddenCallStack.BroughtBack(boxes, map.CallStack ?? [], BoxRefOf, hiding)` and run `KeptOf` with `hiding.With(broughtBack).IsHidden`; carry `broughtBack` in `KeptDiffs`. In `ApplyKeptDiffs`, before adding kept boxes, call a new `ApplyBroughtBack(broughtBack)`: remove `UnhiddenKeys` from `hidden`, add `DiffsOnlyKeys` to `shownByHand` and `RemovedKeys` to `shownRemovedByHand`, `AddToHidden` each `NewlyHidden` box, then `NotifyHiddenBoxesChanged()` when not empty. The map read or reload that follows applies the sets.
- [x] T142 [A2] REFACTOR: `MapLevelViewModel`'s open-diffs methods stay short (read, bring back, keep, apply); no duplicate hiding logic beside `LevelHiding`. Re-run `CodeLevelViewModelTests`, `ComponentLevelViewModelTests`, `MapLevelViewModel*Tests`.

### Headless UI: the map shows the call stack

- [x] T143 [A2] RED (headless UI): `UiTests/ExpandDiffsTests.cs` `HideEverythingElse_OnAMember_ThenExpandDiffsFromHere_BringsBackTheChangedBoxesOnItsCallStack` (the reported case): open Shop and Root, select Run only, Hide Everything Else (hides Order and Invoice), then Expand Diffs From Here on Run. Change `MapFor` so a read starting from Run also answers `CallStack = { Shop, Root, Run, Order, Save }`. Assert Order and Save are laid out, and Invoice isn't and is still in `HiddenBoxes`. Fails today: Order stays hidden, so Save isn't laid out.
  - *Result:* written after T141, so it was seen failing by switching the bring-back off for one
    run (Order stayed hidden), then passing with it on.
- [x] T144 [A2] RED (headless UI), guard test: re-run the rest of `ExpandDiffsTests` (`HideEverythingElse_ThenExpandDiffsFromHere_OpensOnlyTheChangedBoxesInTheSelection` keeps Invoice hidden, since Invoice is off the call stack). They should pass unchanged after `MapFor` answers `CallStack`; if one fails, fix only the fake's answer and say so under this task.
- [x] T145 [A4] RED (headless UI), guard test: the focus flow (request 10) is T143's scenario; no separate test. Re-run T099–T100's tests and confirm they pass.
  - *Result:* the headless UI suite passes, 325 tests.

### Guards and polish for the revision

- [x] T146 Performance guard: re-run T061 (`MapActionTimingTests.CodeMapFor_OpeningDiffsFromABuildUnitOfTheCoreComponent_TakesASecondAtMost`) and T016 in Release. If over `MapActionTarget`, have `CallStackOf` walk only into boxes `Holds` says yes to, then run it again.
  - *Result:* both timings pass in Release.
- [x] T147 [P] Apply the `modules/VizArchitect.Core.Api.md` change under "After the feedback that From Here brings back hidden boxes" in [doc-changes.md](architecture/doc-changes.md).
- [x] T148 [P] Apply the `modules/VizArchitect.Core.md` change under that heading.
- [x] T149 [P] Apply the `components/vizarchitect-app-desktop/conventions.md` changes under that heading.
- [x] T150 [P] Apply the `components/vizarchitect-app-desktop/components.md` changes under that heading.
  - *Changed while building:* `components.md` lists each pure helper in its own row, so
    `HiddenCallStack` and `BroughtBackBoxes` got rows, and the `LevelHiding` row names its new
    members. The `StartingRefOf` mention in the `MapLevelViewModel` row became `BoxRefOf`.
- [x] T151 Run `dotnet test VizArchitect.sln` and the performance suite in Release; all pass (apart from the known failures recorded under T105 and T124, if they still fail on a clean tree).
  - *Result:* CLI 242, Core 1106, Core integration 135, Desktop 1009, Desktop integration 2,
    headless UI 325 pass. The only failure is the known
    `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly` (T005, T105,
    T124). Performance: 14 pass, including both Expand Diffs timings; the same 5 stop at setup
    because `MIREAD_SOURCE` isn't set.

## Dependencies

```mermaid
flowchart LR
  F[Phase 2 Foundational] --> A1[A1 Expand Diffs]
  A1 --> A2[A2 Expand Diffs From Here]
  F --> A3[A3 Hide Everything Else]
  T068[T068 IsSystemCode] --> A3
  A2 --> A4[A4 Focus on a call stack]
  A3 --> A4
  A1 --> P[Polish]
  A2 --> P
  A3 --> P
  A4 --> P
  A2 --> A2R[A2 revised: branches]
  A2R --> P2[Revision polish]
  A2R --> A2B[A2 revised: bring back the call stack]
  A2B --> P3[Bring-back polish]
```

- A2 builds on A1's open-diffs read and `OpenDiffs` command.
- A2 revised (Phase 9) changes only A2's Core trace. T117 and T118 land together.
- A2 bring-back (Phase 10) needs Phase 9's trace. The Core block (T125–T131) and the desktop
  helpers (T132–T136) are independent; the level tasks (T137–T142) need both, and the UI test
  (T143) needs T141.
- A3 needs only `MapBoxViewModel.IsSystemCode` (T067–T069). Do those first and A3 can run beside A1
  and A2.

## Parallel examples

- **Foundational:** T001 and T002 (different projects).
- **A1:** the Core block (T006–T018) and the desktop `DiffOpenings` block (T019–T025) are
  independent; T019–T023 are one file but separate tests.
- **A2:** `ConnectionTraceTests` (T042–T048) and `ReachedItemsTests` (T051–T055) can be written
  together; the desktop `IsSystemCode` block (T067–T069) can run beside all Core work.
- **A3:** `EverythingElseTests` (T082–T085) beside A2's Core work.
- **Polish:** T101–T104, four different docs.
- **A2 revised:** T107–T113 (separate tests in one file) can be written together, and beside
  T114–T116; T122 and T123 are different docs.
- **A2 bring-back:** the Core block (T125–T131) beside `LevelHidingTests` and
  `HiddenCallStackTests` (T132–T136); T138–T140 together; T147–T150, four different docs.

## Implementation strategy

1. **Smallest useful increment:** Foundational, then A1. View → Diffs → Expand Diffs works on its
   own and shows the whole diff.
2. **Then A3** (with T067–T069 pulled forward): Hide Everything Else needs no Core change, so it's
   a quick second increment.
3. **Then A2:** the trace, the biggest piece, on top of A1's read.
4. **Then A4:** one guard test that the two work together.
5. **Polish:** docs and the full runs.
6. **A2 revised (Phase 9):** the trace tests first (T106–T113), then the opening tests
   (T114–T116), then T117 and T118 together. That's the smallest useful increment: From Here
   follows branches end to end. Then the guards, the docs and the full run.
7. **A2 bring-back (Phase 10):** Core's `CallStack` first (T125–T131), then the desktop helpers
   (T132–T136), then the level (T137–T142). That's the smallest useful increment: the reported
   case works. Then the UI tests, the timing guard, the docs and the full run.

## Summary

| Action | Tasks |
|---|---|
| Foundational | 5 (T001–T005) |
| A1 Expand Diffs | 33 (T006–T038) |
| A2 Expand Diffs From Here | 43 (T039–T081) |
| A3 Hide Everything Else | 17 (T082–T098) |
| A4 Focus on a call stack | 2 (T099–T100) |
| A5 Command-line app | 0 |
| Polish | 5 (T101–T105) |
| A2 revised: branches | 16 (T106–T121) |
| Revision polish | 3 (T122–T124) |
| A2 revised: bring back the call stack | 21 (T125–T145) |
| Bring-back guards and polish | 6 (T146–T151) |
| **Total** | **151** |

Every suite has a When to use section; none is missing or `TBD`.

## Completion checks

Checked again after building, against the task list as it now stands.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task. Classes
  added while building have one too: `LevelHiding` (T004), `ReachedItems.Holds` (T056).
- [x] C3 every task traces back to the design, a decision or an answered open question. Tasks
  changed while building say how and why under the task.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it. The guard tests T071, T072, T074 and T094
  name text that didn't exist yet, so they first ran right after their GREEN task, and passed.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite (unit, headless UI and performance; no integration test was needed, as
  nothing new reads or writes the disk).

Checked again for Phase 9 (the request's non-diff tweak, Q17–Q20), after building it:

- [x] C1 every action with a flow chart has a phase. The changed From Here flows are Phase 9.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task:
  `ConnectionTrace.From` with `isDiff` and its walk and cut (T117, T119), `DiffOpening.IsDiffItem`
  (T118), the doc replacements (T122, T123). No endpoint or decision changed.
- [x] C3 every task traces back to the design, a decision or an answered open question (Q17–Q20,
  5.1.1, 5.1.4, and the revised design).
- [x] C4 every change to behavior is covered test-first: T106–T116 before T117–T118, T119 after
  them. T112, T113 and T120 are marked guard tests. T114–T116 were seen failing against the old
  trace for the reason each states (after the `DescribesType` fix noted under T114).
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite: unit for the trace and the opening. The performance suite's
  existing T061 covers this exact read, re-run as a guard (T121). No headless UI test: those tests
  answer from `FakeOpenSystem`, which can't see the trace, and nothing the desktop shows changes.

Fixed while checking: the guard tests T112 and T113 fail at first only because the new parameter
doesn't exist, so they say so (C4). Dropped a planned headless UI test, since it could only test
the fake (C5).

Checked again for Phase 10 (the request's feedback that From Here brings back hidden boxes,
Q21–Q23), after building it, against the task list as it now stands:

- [x] C1 every action with a flow chart has a phase. The changed From Here, focus and Core read
  flows are Phase 10 (the focus flow through T143 and T145).
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task:
  `DiffOpeningResult.CallStack` and `DiffOpening.CallStackOf` (T128), `CodeMapDto.CallStack` and
  its mapping (T130), `BroughtBackBoxes` and the `LevelHiding` members (T133), `HiddenCallStack`
  (T135), `BoxRefOf`, `ApplyBroughtBack` and the changed `ReadKeptDiffs` / `ApplyKeptDiffs`
  (T141), the doc changes (T147–T150). D1 stands, unchanged.
- [x] C3 every task traces back to the design, a decision or an answered open question (Q21–Q23,
  5.1.5, 5.2, 9, 10, and the revised design).
- [x] C4 every change to behavior is covered test-first: T125–T127 before T128, T129 before T130,
  T131 after; T132 before T133; T134 before T135, T136 after; T137, T138 and T140 before T141,
  T142 after; T143 needs T141 and is a real RED until then. T139, T144 and T145 are marked guard
  tests.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite: unit (Core and desktop logic), headless UI (what the map shows,
  T143–T145), performance (the existing T061 re-run as a guard, T146).

Fixed while checking: T143 was first a unit test only; what the map shows changes, so it's a
headless UI test, with the fake answering `CallStack` (C5). Added the View menu guard T139 for 5.2
(C4). After building: `LevelHiding.IsHiddenByHide` (added in T133) has its own test, and the new
`components.md` rows are under T150 (C2); T143 was seen failing by switching the bring-back off
for one run, since it was written after T141 (C4).
