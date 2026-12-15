# Tasks: Request 025, Diffs menu with Primarily Nodes and Show Removed

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: A. Second mark; D2: B. One marks value).

**Already built.** The Diffs submenu, Show Only Diffs and Primarily Nodes shipped in commit
`734fc23`. Its task list (T001–T031, all done) is in that commit's `tasks.md`. This list covers
what the second design run added: `DiffMarksDto` takes the place of the two marks (D2),
`IsWhollyRemoved` lines, and Show Removed.

## Test commands

Run from the repository root.

| What | Command |
|---|---|
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Performance tests | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used (from each suite's **When to use**):

- **Unit:** `DiffMarksDto`, `DiffFocus`, `LineTally` and the mappers in Core; the desktop view
  models.
- **Headless UI:** the Show Removed menu item (a new menu item that changes what the map shows) and
  Show All Hidden (it now also checks Show Removed). Show Hidden… and Show Connected Nodes don't
  get one: their only change is view model logic the unit tests cover.
- **Performance:** no new test. `DiffFocus` still walks the lines once; it fills four sets in that
  walk instead of two. `MapActionTimingTests` reads `IsOutsideDiffs`, so it's updated to
  `DiffMarks.Outside` (T025) and re-run in Polish.
- **Integration, release:** not used. Nothing in `Storage/`, `Settings/`, a language adapter or
  packaging changes.

---

## Phase 1: Setup

No setup. No new projects, packages or test projects.

## Phase 2: Foundational

`DiffMarksDto`, the value every box will carry. Every action needs it.

- [x] T001 RED: (unit) `DiffMarksDtoTests.IsOutside_PicksTheAnswerForEachSetting` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/DiffMarksDtoTests.cs`: a theory over the four (primarilyNodes, showRemoved) pairs, each with only its own answer set to true, checks `IsOutside` returns true for that pair only. Fails today: `DiffMarksDto` doesn't exist.
- [x] T002 RED (guard test): (unit) `DiffMarksDtoTests.Default_IsInsideForEverySetting` in the same file: `default(DiffMarksDto)` (no plan open) is never outside. Fails today only because the type doesn't exist; once T003 adds it, it passes with no extra code.
- [x] T003 GREEN: Add `src/Core/VizArchitect.Core.Api/DiffMarksDto.cs`: `public readonly record struct DiffMarksDto(bool Outside, bool OutsidePrimary, bool OutsideLessRemoved, bool OutsidePrimaryLessRemoved)` with `IsOutside(bool primarilyNodes, bool showRemoved)`, and `<summary>`/`<param>` docs in the Core.Api style.
- [x] T004 REFACTOR: Tidy the docs; re-run `DiffMarksDtoTests`.

## Phase 3: A1, a map read sets the marks (flow `core/flows/read-with-marks.md`; request 5, 5.1, 5.2, 5.3, 6)

Goal: under a plan, every box Core returns carries `DiffMarks` with all four answers, and every
code line carries `IsWhollyRemoved`. The command-line diffs-only read is unchanged. Test on its
own: `CodeMapBuilderPlanTests`, `DiffFocusTests`, `OpenSystemApiPlanTests`, `SystemMapperTests`.

**Wholly removed lines (`LineTally`)**

- [x] T005 [A1] RED: (unit) `CodeMapBuilderPlanTests.Build_RolledUpLineWhoseEveryLinkIsRemoved_IsWhollyRemoved` in `tests/Core/VizArchitect.Core.Tests/CodeMaps/CodeMapBuilderPlanTests.cs`. Fails today: `CodeMapLine.IsWhollyRemoved` doesn't exist.
- [x] T006 [A1] RED: (unit) `CodeMapBuilderPlanTests.Build_RolledUpLineWithARemovedAndAnUnchangedLink_IsNotWhollyRemovedButStaysMarkedRemoved` in the same file (request Q9: its `PlanStatus` still has Removed, colors don't change). Fails today: `IsWhollyRemoved` doesn't exist.
- [x] T007 [A1] RED: (unit) `CodeMapBuilderPlanTests.Build_LineSharingASavedLinkThePlanKeeps_IsNotWhollyRemoved` in the same file: every code link is removed but the saved link isn't. Fails today: `IsWhollyRemoved` doesn't exist.
- [x] T008 [A1] GREEN: In `src/Core/VizArchitect.Core/CodeMaps/CodeMapLine.cs` add `bool IsWhollyRemoved = false` (documented) after `PlanStatus`. In `src/Core/VizArchitect.Core/CodeMaps/LineTally.cs`, have `LineCounts` say whether every status it holds (and the saved link's, when given) has `PlanStatus.Removed`, and set `IsWhollyRemoved` in `LinesFor` and `SavedOnlyLine`. Update the class's `<summary>`.
- [x] T009 [A1] REFACTOR: Tidy `LineTally`; re-run `CodeMapBuilderPlanTests`.

**Four kept sets (`DiffFocus`)**

- [x] T010 [A1] RED: (unit) `DiffFocusTests.ForCodeMap_UnchangedBoxJoinedToADiffOnlyByAWhollyRemovedLine_IsOutsideLessRemoved` in `tests/Core/VizArchitect.Core.Tests/Planning/DiffFocusTests.cs`: inside `Outside`, outside `OutsideLessRemoved` (request 5.3, Q10). Fails today: `DiffFocusResult.OutsideLessRemoved` doesn't exist.
- [x] T011 [A1] RED: (unit) `DiffFocusTests.ForCodeMap_RemovedSourceOfAChangedLineIntoADiff_IsOutsideLessRemoved` in the same file: a removed box isn't a diff, and the line touching it isn't a changed line. Fails today: `OutsideLessRemoved` doesn't exist.
- [x] T012 [A1] RED: (unit) `DiffFocusTests.ForCodeMap_BoxChangedOnlyByHoldingARemovedItem_StaysInsideLessRemoved` in the same file (Q10, second half). Fails today: `OutsideLessRemoved` doesn't exist.
- [x] T013 [A1] RED: (unit) `DiffFocusTests.ForCodeMap_LineWithARemovedAndAnAddedLink_StillKeepsItsUnchangedNeighborLessRemoved` in the same file: a line that isn't wholly removed still counts as changed (Q9). Fails today: `OutsideLessRemoved` doesn't exist.
- [x] T014 [A1] RED: (unit) `DiffFocusTests.ForCodeMap_UnchangedSourceJoinedIntoADiffOnlyByARemovedLine_IsOutsidePrimaryLessRemoved` in the same file: inside `OutsidePrimary`, outside `OutsidePrimaryLessRemoved`. Fails today: `OutsidePrimaryLessRemoved` doesn't exist.
- [x] T015 [A1] RED: (unit) `DiffFocusTests.ForFlow_RemovedStep_IsOutsideLessRemovedAndPrimaryAnswersMatchThePlainOnes` in the same file (request 4, 5.1). Fails today: `OutsideLessRemoved` doesn't exist.
- [x] T016 [A1] RED: (unit) `DiffFocusTests.ForWorld_ExternalSystemJoinedOnlyByARemovedLink_IsOutsideLessRemoved` in the same file. Fails today: `OutsideLessRemoved` doesn't exist.
- [x] T017 [A1] RED: (unit) `DiffFocusTests.MarksOf_GivesEveryAnswerForTheBox` in the same file: `MarksOf(key)` returns a `DiffMarksDto` matching the four sets. Fails today: `MarksOf` doesn't exist.
- [x] T018 [A1] GREEN: In `src/Core/VizArchitect.Core/Planning/DiffFocus.cs`: `ForCodeMap` passes the removed box keys (`PlanStatus.Has(Removed)`) and the lines that are `IsWhollyRemoved`; `ForFlow` passes removed steps; `ForWorld` passes removed external systems (and the system) and removed links. `Focus` runs today's two rules again with removed boxes taken out of the diffs, and wholly removed lines and lines touching a removed box taken out of the changed lines. Holders are added to each set. In `src/Core/VizArchitect.Core/Planning/DiffFocusResult.cs` add `OutsideLessRemoved`, `OutsidePrimaryLessRemoved` and `MarksOf(key)`; `WithLeftOutNeighbors` stays based on today's set.
- [x] T019 [A1] REFACTOR: Tidy `Focus` (keep one walk over the lines) and update the `<summary>` docs of `DiffFocus` and `DiffFocusResult`; re-run `DiffFocusTests`.

**DTOs and mappers**

- [x] T020 [A1] RED: (unit) In `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`, change the existing tests that read `IsOutsideDiffs` / `IsOutsidePrimaryDiffs` to read `DiffMarks.Outside` / `DiffMarks.OutsidePrimary`, and add `CodeMapFor_UnderAPlan_MarksAnUnchangedBoxJoinedOnlyByARemovedLineOutsideLessRemoved`. Fails today: `CodeBoxDto.DiffMarks` doesn't exist.
- [x] T021 [A1] RED: (unit) `OpenSystemApiPlanTests.CodeMapFor_UnderAPlan_SetsIsWhollyRemovedOnALineWhoseEveryLinkIsRemoved` in the same file. Fails today: `CodeLineDto.IsWhollyRemoved` doesn't exist.
- [x] T022 [A1] RED: (unit) `OpenSystemApiPlanTests.MethodFlowFor_UnderAPlan_MarksARemovedStepOutsideLessRemoved` in the same file. Fails today: `FlowNodeDto.DiffMarks` doesn't exist.
- [x] T023 [A1] RED: (unit) In `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs`, change the tests reading the old marks to `DiffMarks`, and add `ToDto_UnderAPlan_MarksAnExternalSystemJoinedOnlyByARemovedLinkOutsideLessRemoved`. Fails today: `ExternalSystemDto.DiffMarks` doesn't exist.
- [x] T024 [A1] RED (guard test): (unit) `OpenSystemApiPlanTests.CodeMapFor_DiffsOnlyRequest_StillLeavesOutOnlyTodaysOutsideBoxes` in the same file as T020: a box outside `OutsideLessRemoved` but inside `Outside` is still returned (request 6, Q7, Q13). Expected to pass: `CodeMapMapper.ShownBoxes` keeps using `IsOutside`.
- [x] T025 [A1] GREEN: In `src/Core/VizArchitect.Core.Api/`, replace `IsOutsideDiffs` and `IsOutsidePrimaryDiffs` with `DiffMarksDto DiffMarks = default` on `CodeBoxDto`, `FlowNodeDto`, `SystemDto` and `ExternalSystemDto`, and add `bool IsWhollyRemoved = false` to `CodeLineDto` (all with `<param>` docs). In `src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs`, `FlowMapper.cs` and `SystemMapper.cs`, set `DiffMarks` from `DiffFocusResult.MarksOf` and copy `IsWhollyRemoved` onto `CodeLineDto`. Keep the build green with no behavior change: in `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs`, `WorldLevelViewModel.cs` and `SystemLevelViewModel.cs`, read `DiffMarks.Outside` / `DiffMarks.OutsidePrimary` where they read the old fields; in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs:150` assert on `box.DiffMarks.Outside`.
- [x] T026 [A1] In `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.DiffsOnly.cs`, keep `OutsideDiffs…` and `OutsidePrimaryDiffs…`, add `OutsideDiffsLessRemoved`, `OutsideDiffsLessRemovedFlowPaths`, `OutsideDiffsLessRemovedSystems`, `OutsidePrimaryDiffsLessRemoved`, `OutsidePrimaryDiffsLessRemovedFlowPaths`, `OutsidePrimaryDiffsLessRemovedSystems`, building `DiffMarks` from all four; and `WhollyRemovedLines` (by `From`/`To` box refs) to set `IsWhollyRemoved`. Update the class `<summary>`. Then point every desktop and headless UI test that set the old fields on hand-made DTOs at `DiffMarks` (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/*LevelViewModelTests.cs`, `MapLevelViewModelTests.cs`, `tests/Apps/VizArchitect.App.Desktop.UiTests/HideTests.cs`, `PlanTests.cs`, `ViewMenuTests.cs`).
  - *Changed while building:* no test set the old fields on a hand-made record; they all script
    marks through the fake's sets, so only the fake changed. The tests that read the box view
    model's `IsOutsideDiffs` / `IsOutsidePrimaryDiffs` are renamed in A2 (T028–T032).
- [x] T027 [A1] REFACTOR: Tidy the mappers; re-run `OpenSystemApiPlanTests`, `SystemMapperTests`, `DiffFocusTests`, the CLI tests (`tests/Apps/VizArchitect.App.Cli.Tests`, unchanged behavior) and the desktop unit tests.

## Phase 4: A2, Show Only Diffs reads `DiffMarks` (flow `desktop/flows/show-only-diffs.md`; request 2, 2.2)

Goal: a box view model carries `DiffMarks`, and a level asks it which answer is in force. Test on
its own: the desktop level view model tests named below.

- [x] T028 [A2] RED: (unit) In `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemLevelViewModelTests.cs`, rename `Reload_UnderAPlan_TakesIsOutsidePrimaryDiffsFromTheCodeMapBox` to `Reload_UnderAPlan_TakesDiffMarksFromTheCodeMapBox`, asserting the box view model's `DiffMarks` equals the DTO's. Fails today: `MapBoxViewModel.DiffMarks` doesn't exist.
- [x] T029 [P] [A2] RED: (unit) `WorldLevelViewModelTests.Reload_UnderAPlan_CarriesDiffMarks` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/WorldLevelViewModelTests.cs` (replacing `Reload_UnderAPlan_CarriesIsOutsidePrimaryDiffs`). Fails today: `MapBoxViewModel.DiffMarks` doesn't exist.
- [x] T030 [P] [A2] RED: (unit) `MethodFlowLevelViewModelTests.Reload_UnderAPlan_CarriesDiffMarks` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MethodFlowLevelViewModelTests.cs` (replacing `Reload_UnderAPlan_CarriesIsOutsidePrimaryDiffs`). Fails today: `MapBoxViewModel.DiffMarks` doesn't exist.
- [x] T031 [P] [A2] RED: (unit) `ComponentLevelViewModelTests.Reload_UnderAPlan_CarriesDiffMarks` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`. Fails today: `MapBoxViewModel.DiffMarks` doesn't exist.
- [x] T032 [P] [A2] RED: (unit) `CodeLevelViewModelTests.Reload_UnderAPlan_CarriesDiffMarks` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`. Fails today: `MapBoxViewModel.DiffMarks` doesn't exist.
- [x] T033 [A2] GREEN: In `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs`, replace `IsOutsideDiffs` and `IsOutsidePrimaryDiffs` with `DiffMarksDto DiffMarks` (from `CodeBoxDto`, `FlowNodeDto` and a constructor parameter). `WorldLevelViewModel` and `SystemLevelViewModel` pass `SystemDto` / `ExternalSystemDto` / `CodeBoxDto` `DiffMarks`. In `MapLevelViewModel.IsHiddenByDiffsOnly` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:1671`), return `box.DiffMarks.IsOutside(IsPrimarilyNodes, showRemoved: true)` until Show Removed exists (T053).
- [x] T034 [A2] REFACTOR: Tidy the docs that named the old properties (`MapLevelViewModel` `IsDiffsOnly` and `IsPrimarilyNodes` remarks); re-run the desktop unit tests. The existing Show Only Diffs tests (`CodeLevelViewModelTests`, `MapLevelViewModelTests`, `ViewMenuTests.ShowOnlyDiffs_…`) are the guard that nothing changed.

## Phase 5: A3, Primarily Nodes picks from `DiffMarks` (flow `desktop/flows/primarily-nodes.md`; request 3, 3.3)

Goal: Primarily Nodes keeps working through `DiffMarks.IsOutside`. Test on its own:
`CodeLevelViewModelTests`, `ViewMenuTests`.

- [x] T035 [A3] RED (guard test): (unit) Re-script `CodeLevelViewModelTests.Reload_WhileDiffsOnlyAndPrimarilyNodes_HidesBoxesMarkedOutsidePrimaryDiffs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs` so the fake sets only `OutsidePrimaryDiffs` (not `OutsideDiffs`) for the target. Expected to pass: T033 picks `DiffMarks.OutsidePrimary` while `IsPrimarilyNodes`.
  - *Changed while building:* the test already scripted only `OutsidePrimaryDiffs`, so it needed no edit; it passes as a guard.
- [x] T036 [A3] REFACTOR: Re-run `CodeLevelViewModelTests` and `ViewMenuTests.PrimarilyNodes_WhileShowingOnlyDiffs_HidesUnchangedTargetsRightAway`.

## Phase 6: A4, turn Show Removed on or off (flow `desktop/flows/show-removed.md`; request 5, 5.1–5.4, 5.7, 5.8)

Goal: a window's Show Removed setting, off, hides removed boxes and wholly removed lines on every
level, and makes Show Only Diffs use the "less removed" answers. Test on its own: the desktop
view model tests named below.

**The setting**

- [x] T037 [A4] RED: (unit) `SystemMapViewModelTests.IsShowingRemoved_StartsOn` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`. Fails today: `SystemMapViewModel.IsShowingRemoved` doesn't exist.
- [x] T038 [A4] RED: (unit) `SystemMapViewModelTests.ToggleShowRemoved_SetsItOnEveryKeptLevelAndNewOnes` in the same file. Fails today: `ToggleShowRemoved` doesn't exist.
- [x] T039 [A4] RED: (unit) `SystemMapViewModelTests.ToggleShowRemoved_ReloadsTheShownLevelRightAway` in the same file (request 5.4): turning it off while a plan is open, with Show Only Diffs off, takes a removed box off the shown level. Fails today: `ToggleShowRemoved` doesn't exist.
- [x] T040 [A4] RED: (unit) `SystemMapViewModelTests.ApplyViewState_CopiesShowRemoved` in the same file (Q12). Fails today: `MapViewState.IsShowingRemoved` doesn't exist.
- [x] T041 [A4] RED: (unit) `AppSessionViewModelPlanTests.ToggleShowRemoved_FlipsIsShowingRemoved` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/AppSessionViewModelPlanTests.cs`. Fails today: `MainWindowViewModel.ToggleShowRemovedCommand` doesn't exist.
- [x] T042 [A4] GREEN: In `src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs` add `IsShowingRemoved`. In `SystemMapViewModel.cs` add `IsShowingRemoved` (starts true), `ToggleShowRemoved()`, `OnIsShowingRemovedChanged` setting every kept level, set it on each new level where `IsPrimarilyNodes` is set (lines ~540, 563, 581 and the world/system levels), and copy it in `ViewStateCopy` / `ApplyViewState`. In `MainWindowViewModel.cs` add `IsShowingRemoved`, `ToggleShowRemovedCommand` (same can-execute and property-changed wiring as `TogglePrimarilyNodesCommand`). Add `MapLevelViewModel.IsShowingRemoved` (starts true; when changed, reloads the shown level like `IsPrimarilyNodes`, but whether or not `IsDiffsOnly` is on).
- [x] T043 [A4] REFACTOR: Tidy; re-run `SystemMapViewModelTests` and `AppSessionViewModelPlanTests`.

**What a level hides**

- [x] T044 [A4] RED: (unit) `CodeLevelViewModelTests.Reload_WhileShowRemovedOff_HidesRemovedBoxesWithoutShowOnlyDiffs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs` (Q8). Fails today: `MapBoxViewModel.IsRemoved` doesn't exist.
- [x] T045 [A4] RED: (unit) `CodeLevelViewModelTests.Reload_WhileShowRemovedOff_DropsWhollyRemovedLines` in the same file, using the fake's `WhollyRemovedLines`. Fails today: `MapLineViewModel.IsWhollyRemoved` doesn't exist.
- [x] T046 [A4] RED (guard test): (unit) `CodeLevelViewModelTests.Reload_WhileShowRemovedOff_KeepsARemovedLineThatIsNotWhollyRemoved` in the same file (Q9). Expected to fail only until T045's property exists; it needs no code of its own.
  - *Note:* the A4 RED tests compiled only once T053 added `IsRemoved` and `IsWhollyRemoved`, so all of T044–T052 went green together at T053.
- [x] T047 [A4] RED: (unit) `CodeLevelViewModelTests.Reload_WhileDiffsOnlyAndShowRemovedOff_HidesBoxesMarkedOutsideLessRemoved` and `Reload_WhileDiffsOnlyPrimarilyNodesAndShowRemovedOff_HidesBoxesMarkedOutsidePrimaryLessRemoved` in the same file (request 5.3). Fail today: T033 always asks with `showRemoved: true`.
- [x] T048 [P] [A4] RED: (unit) `SystemLevelViewModelTests.Reload_WhileShowRemovedOff_DropsARemovedHandMadeLine` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemLevelViewModelTests.cs`: a one-link `IntegrationDto` whose `PlanStatus` has Removed. Fails today: `LineFor(IntegrationDto)` doesn't set `IsWhollyRemoved`.
  - *Changed while building:* the System level's lines come from Core's code map (`CodeLineDto`), not hand-made `IntegrationDto` links; only the world level draws those. The test became `SystemLevelViewModelTests.Reload_WhileShowRemovedOff_DropsAWhollyRemovedLine` (a code line in the fake's `WhollyRemovedLines`), and T049 now also covers a removed hand-made link on the world level (`Reload_WhileShowRemovedOff_HidesARemovedExternalSystemAndARemovedLink`).
- [x] T049 [P] [A4] RED: (unit) `WorldLevelViewModelTests.Reload_WhileShowRemovedOff_HidesARemovedExternalSystemAndItsLink` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/WorldLevelViewModelTests.cs`. Fails today: `IsRemoved` doesn't exist.
- [x] T050 [P] [A4] RED: (unit) `MethodFlowLevelViewModelTests.Reload_WhileShowRemovedOff_HidesARemovedStep` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MethodFlowLevelViewModelTests.cs` (request 5.1). Fails today: `IsRemoved` doesn't exist.
- [x] T051 [A4] RED: (unit) `MapLevelViewModelTests.ShownEmptyHint_WhenShowRemovedHidesEveryBoxWithoutShowOnlyDiffs_IsTheLevelsOwnHint` and `ShownEmptyHint_WhileDiffsOnlyAndEveryBoxHiddenByDiffsOrShowRemoved_IsTheDiffsOnlyHint` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs` (request 5.8). Fail today: Show Removed hides nothing.
- [x] T052 [A4] RED (guard test): (unit) `CodeLevelViewModelTests.Reload_WithNoPlanOpenAndShowRemovedOff_HidesNothing` in the same file as T044. Expected to pass once T044's property exists: with no plan, no box or line has a Removed status.
- [x] T053 [A4] GREEN: In `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs` add `IsRemoved` (its `PlanStatus` has Removed). In `MapLineViewModel.cs` add `IsWhollyRemoved`; in `MapLevelViewModel.LineFor(CodeLineDto, …)` copy it, and in `LineFor(IntegrationDto)` set it from `PlanStatus` having Removed. In `MapLevelViewModel.cs`: rename `hiddenByDiffsOnly` to `hiddenByView`; add `RemovedHiddenKeysOf` (removed boxes while `!IsShowingRemoved`) and union it with the Show Only Diffs keys in `ReplaceBoxes`; `IsHiddenByDiffsOnly` asks `DiffMarks.IsOutside(IsPrimarilyNodes, IsShowingRemoved)`; `ReplaceLines` also drops `IsWhollyRemoved` lines while `!IsShowingRemoved`; the "Nothing in this plan changes here." hint shows when `IsDiffsOnly` and every box is hidden by either.
- [x] T054 [A4] REFACTOR: Tidy `MapLevelViewModel` (rename `isEveryBoxHiddenByDiffsOnly` if it now covers both) and its docs; re-run the desktop unit tests.

## Phase 7: A5, get back what Show Removed hid (flow `desktop/flows/show-connected-nodes.md`; request 5.5, 5.6)

Goal: Show Hidden…, Show Connected Nodes and Show All Hidden work on boxes Show Removed hides.
Test on its own: `MapLevelViewModelTests`, `SystemMapViewModelTests`, `HideTests`.

- [x] T055 [A5] RED (guard test): (unit) `MapLevelViewModelTests.HiddenBoxes_WhileShowRemovedOff_ListsTheRemovedBox` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs` (request 5.5). Expected to pass: T053 fills `hiddenByView`, which `HiddenBoxes` lists, with the removed boxes too.
- [x] T056 [A5] RED: (unit) `MapLevelViewModelTests.Show_RemovedBoxPickedFromShowHidden_StaysShownWhileShowRemovedOffWithItsLines` in the same file (Q11). Fails today: no `shownRemovedByHand`, so the next reload hides it again.
- [x] T057 [A5] RED: (unit) `MapLevelViewModelTests.ShowConnectedNodes_WhileShowRemovedOff_BringsBackTheRemovedNeighborAndItsWhollyRemovedLine` in the same file. Fails today: `ShowConnectedNodes` only fills `shownByHand`, and `ReplaceLines` drops the line.
- [x] T058 [A5] RED: (unit) `MapLevelViewModelTests.Show_BoxHiddenByShowOnlyDiffsAndShowRemoved_ComesBack` in the same file: picked once, it's added to both sets. Fails today: it goes only into `shownByHand`.
- [x] T059 [A5] RED: (unit) `MapLevelViewModelTests.IsShowingRemoved_TurnedOn_ForgetsRemovedBoxesBroughtBack` in the same file: on then off again hides the box. Fails today: no `shownRemovedByHand` to clear.
- [x] T060 [A5] RED: (unit) `MapLevelViewModelTests.IsDiffsOnly_TurnedOff_KeepsRemovedBoxesBroughtBack` in the same file. Fails today: no `shownRemovedByHand`.
- [x] T061 [A5] RED: (unit) `SystemMapViewModelTests.ShowAllHidden_WhileShowRemovedOff_TurnsShowRemovedOnEverywhere` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs` (Q14). Fails today: `MapLevelViewModel.TurnOnShowRemoved` doesn't exist.
- [x] T062 [A5] RED: (unit) `SystemMapViewModelTests.ApplyViewState_KeepsRemovedBoxesBroughtBackByHand` in the same file. Fails today: `LevelViewState.ShownRemovedByHand` doesn't exist.
- [x] T063 [A5] RED: (headless UI) `HideTests.ShowAllHidden_WhileShowRemovedOff_BringsBackRemovedBoxesAndChecksShowRemoved` in `tests/Apps/VizArchitect.App.Desktop.UiTests/HideTests.cs`. Fails today: Show All Hidden leaves Show Removed off. (Needs `MainWindow.ShowRemovedMenuItemName` from T068; if A6 isn't done yet, check `MainWindowViewModel.IsShowingRemoved` instead and switch to the menu item in T070.)
  - *Changed while building:* it checks `MainWindowViewModel.IsShowingRemoved` and the canvas, on the world level with a removed external system; T070 switches it to the menu item.
- [x] T064 [A5] GREEN: In `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`: add `shownRemovedByHand`, taken away from `RemovedHiddenKeysOf`; `Show` and `ShowConnectedNodes` add a box to each set that hides it; `ReplaceLines` keeps a wholly removed line when an end is in `shownRemovedByHand`; `IsShowingRemoved` turned on clears only `shownRemovedByHand`; add `TurnOnShowRemoved` (an `Action?` like `TurnOffDiffsOnly`) and have `ShowAllHidden` call it (or set `IsShowingRemoved = true` when unset). In `LevelViewState.cs` add `ShownRemovedByHand`, saved and refilled next to `ShownByHand`. In `SystemMapViewModel.cs`, set each level's `TurnOnShowRemoved` to turn Show Removed on for the window.
  - *Changed while building:* the level also keeps the keys Diffs Only and Show Removed each hid on the last reload, so a box brought back goes only into the set of the one that hid it. Hide also takes a box out of `shownRemovedByHand`.
- [x] T065 [A5] REFACTOR: Tidy; re-run `MapLevelViewModelTests`, `SystemMapViewModelTests` and `HideTests`.

## Phase 8: A6, the Diffs submenu holds Show Removed (flow `desktop/flows/diffs-menu.md`; request 1, 1.1, 5, Q12)

Goal: View → Diffs → Show Removed, checked at first, only while a plan is open, and left as it is
when the plan closes. Test on its own: `ViewMenuTests`, `SystemMapViewModelTests`.

- [x] T066 [A6] RED: (headless UI) `ViewMenuTests.ShowRemoved_UnderAPlan_IsCheckedAtFirstAndTurningItOffHidesRemovedBoxesRightAway` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ViewMenuTests.cs`: finds `MainWindow.ShowRemovedMenuItemName` in the Diffs submenu after Primarily Nodes, header `WindowText.ShowRemoved`, checked; clicking it unchecks it and takes the removed box off the canvas. Fails today: neither constant exists.
  - *Changed while building:* the test runs on the world level with a removed external system. The component level takes a build unit's plan status from the system, not from the code map box, so a code map fixture there showed nothing removed.
- [x] T067 [A6] RED (guard test): (unit) `SystemMapViewModelTests.ClosePlan_WhileShowRemovedOff_KeepsItOff` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs` (Q12). Expected to pass after T042: nothing turns it back on when the plan closes.
- [x] T068 [A6] GREEN: In `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml`, add `ShowRemovedMenuItem` inside `DiffsMenuItem` after `PrimarilyNodesMenuItem` (`ToggleType="CheckBox"`, `StaysOpenOnClick`, `IsChecked="{Binding IsShowingRemoved, Mode=OneWay}"`, `Command="{Binding ToggleShowRemovedCommand}"`). In `MainWindow.axaml.cs` add `ShowRemovedMenuItemName`. In `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs` add `ShowRemoved = "Show _Removed"`.
- [x] T069 [A6] RED (guard test): (headless UI) extend `ViewMenuTests.DiffsSubmenu_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsShowOnlyDiffsOff` in the same file as T066 to check the submenu holds the three items in order. Expected to pass after T068.
- [x] T070 [A6] REFACTOR: If T063 checked the view model, switch it to the menu item; re-run the headless UI suite.

## Phase 9: Polish

- [x] T071 [P] Apply the `docs/architecture/components/vizarchitect-app-desktop/conventions.md` changes in `architecture/doc-changes.md` (View menu entry, the hiding paragraph, the levels paragraph).
- [x] T072 [P] Apply the `docs/architecture/components/vizarchitect-app-desktop/components.md` changes in `architecture/doc-changes.md` (`MainWindow.axaml(.cs)`, text, `MainWindowViewModel`, `SystemMapViewModel`, `MapLevelViewModel`).
- [x] T073 [P] Apply the `docs/architecture/modules/VizArchitect.Core.md` changes in `architecture/doc-changes.md` (`DiffFocus` paragraph, `LineTally` sentence).
- [x] T074 [P] Apply the `docs/architecture/modules/VizArchitect.Core.Api.md` changes in `architecture/doc-changes.md` (read flags, DTO list, fakes note).
  - *Changed while building:* `VizArchitect.Core.Api.md` had no fakes note on `OutsideDiffs` to replace, so the fakes sentence was added to the `FakeOpenSystem` paragraph instead.
- [x] T075 Run `grep -rn "IsOutsideDiffs\|IsOutsidePrimaryDiffs" src tests docs --include=*.cs --include=*.md --include=*.axaml` and remove every leftover (bin/obj excluded); then run the performance suite and the full suite (`dotnet test VizArchitect.sln`).
  - *Changed while building:* the grep also found the old field in `docs/architecture/services.md` (the Core.Api row), which the doc plan missed; it now names `DiffMarks` and `CodeLineDto.IsWhollyRemoved`.
  - *Results:* the performance tests are explicit-only (`-- xUnit.Explicit=on`): 11 pass; 5 need `MIREAD_SOURCE` (not set here); `Save_TheBiggestBuildUnitsCode_StaysUnderTheTarget` misses its 100 ms target (105–118 ms), and it misses by the same amount on the last commit (5acf36b), so it isn't from this work. Full suite: Core 1065, Core integration 135, CLI 242, Desktop 945, Desktop integration 2, headless UI 319 all pass; `CSharpCodeAdapterTests.Read_PackageCalls_GivesPackageWithTouchedNodesOnly` in the C# adapter's integration tests fails, in a project this work doesn't touch (it references only `VizArchitect.CodePort`).

## Dependencies

```text
Foundational (DiffMarksDto)
  → A1 (Core: LineTally, DiffFocus, DTOs, mappers, fakes)
    → A2 (desktop carries DiffMarks)
      → A3 (Primarily Nodes guard)
      → A4 (Show Removed setting and hiding)
          → A5 (getting removed boxes back)
          → A6 (Show Removed menu item)
            → Polish
```

A3 needs only A2. A5 and A6 both need only A4, so they can run in parallel (T063 has a note for
that case).

## Parallel examples

| Action | Can run together |
|---|---|
| Foundational | T001 and T002 (same file, written together) |
| A1 | The `LineTally` RED tests (T005–T007) and the `DiffFocus` RED tests for flows and the world (T015, T016) are in different files; T020–T023 can be written together |
| A2 | T029, T030, T031, T032 (different test files) |
| A3 | Single guard test |
| A4 | T048, T049, T050 (different test files); T037–T041 while T044–T047 are written |
| A5 | T055–T060 (one file) alongside T061–T062 and T063 |
| A6 | T066 and T067 (different suites) |
| Polish | T071, T072, T073, T074 |

## Implementation strategy

1. **Smallest useful increment: Foundational + A1.** Core answers every question the desktop
   will ask, and `IsWhollyRemoved` is on the lines. Nothing visible changes yet, and the existing
   tests prove the swap to `DiffMarks` broke nothing.
2. **A2 + A3.** The desktop reads `DiffMarks`. Still no visible change.
3. **A4.** Show Removed works from the view models (and the command, for testing by hand once A6
   lands).
4. **A6, then A5.** The menu item makes it usable; A5 makes the "get it back" paths complete.
5. **Polish.** Docs and the full suite.

## Report

- **Total tasks:** 75.
- **Per action:** Foundational 4, A1 23, A2 7, A3 2, A4 18, A5 11, A6 5, Polish 5.
- **Tested on its own:** A1 by the Core unit tests; A2–A5 by the desktop view model tests (A5
  also `HideTests`); A6 by `ViewMenuTests`.
- **Suites with a missing or `TBD` When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Re-checked by `/mich-implement` against the task list as built: all five still pass. The tasks changed while building (T048, T049, T063, T064, T066, T074, T075) still trace to the design, keep their RED → GREEN → REFACTOR order, and name their suites; the members added while building (`MapBoxViewModel.IsRemoved`, `MapLineViewModel.IsWhollyRemoved`, `MapLevelViewModel.TurnOnShowRemoved`, `SystemMapViewModel.TurnOnShowRemoved`) belong to T053 and T064.

Fixed while checking:

- C1: the show-only-diffs and primarily-nodes flows changed (they now ask `DiffMarks`), so each got
  its own phase (A2, A3) instead of being folded into A1.
- C2: added `ComponentLevelViewModel` and `CodeLevelViewModel` (T031, T032), `LevelViewState.ShownRemovedByHand`
  (T062, T064), `DiffFocusResult.MarksOf` (T017), and the perf test's use of the old field (T025).
- C4: T026 (fakes) and T025's desktop compile fix change no behavior, so they end with re-runs
  (T027) instead of RED tasks.
- C5: added the headless UI test for Show All Hidden (T063), since it now changes a menu item's
  check state.
