# Tasks: Request 025, Diffs menu with Primarily Nodes

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: A. Second mark). Written as the work goes (incremental mode).

## Test commands

Run from the repository root.

| What | Command |
|---|---|
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used (from each suite's **When to use**):

- **Unit:** `DiffFocus` and the mappers in Core; desktop view models.
- **Headless UI:** the Diffs submenu (a changed menu item) and Primarily Nodes (what the map shows).
- **Performance:** not used. `DiffFocus` already walks every line once per read; the second set
  reuses the same pass over the same lines.
- **Integration, release:** not used. Nothing in `Storage/`, `Settings/`, a language adapter or
  packaging changes.

---

## Phase 1: Setup

No setup. No new projects, packages or test projects.

## Phase 2: Foundational

The rule every action needs: `DiffFocus` works out the primary kept set next to today's.

- [x] T001 RED: (unit) `DiffFocusTests.ForCodeMap_UnchangedTargetOfAChangedLine_IsOutsidePrimary` in `tests/Core/VizArchitect.Core.Tests/Planning/DiffFocusTests.cs`: a changed line from a diff box to an unchanged box keeps the target inside today's set but outside the primary set. Fails today: `DiffFocusResult.IsOutsidePrimary` doesn't exist.
- [x] T002 RED: (unit) `DiffFocusTests.ForCodeMap_UnchangedSourceOfAChangedLineIntoADiff_StaysInsidePrimary` in the same file: the unchanged source stays in the primary set (request Q4). Fails today: `IsOutsidePrimary` doesn't exist.
- [x] T003 RED: (unit) `DiffFocusTests.ForCodeMap_ExpandedBoxHoldingOnlyAnUnchangedTarget_IsOutsidePrimary` in the same file: an unchanged box kept only because it holds an unchanged target goes too. Fails today: `IsOutsidePrimary` doesn't exist.
- [x] T004 RED: (unit) `DiffFocusTests.ForWorld_ExternalSystemAPlannedLinkFromTheSystemEndsAt_IsOutsidePrimary` in the same file. Fails today: `IsOutsidePrimary` doesn't exist.
- [x] T005 GREEN: In `src/Core/VizArchitect.Core/Planning/DiffFocus.cs`, make `Focus` work out the primary kept set (diffs, sources of changed lines into a diff, and their holders) and pass its outside keys to `DiffFocusResult`; in `src/Core/VizArchitect.Core/Planning/DiffFocusResult.cs` add `OutsidePrimary` and `IsOutsidePrimary(key)`.
- [x] T006 REFACTOR: Tidy `DiffFocus` and its docs; re-run `DiffFocusTests`.

## Phase 3: A1, a map read sets both marks (request 2, 3.1, 3.2, 4)

Goal: every box Core returns under a plan says whether Show Only Diffs hides it with Primarily
Nodes on. Test on its own: `OpenSystemApiPlanTests` and `SystemMapperTests`.

- [x] T007 [A1] RED: (unit) `OpenSystemApiPlanTests.CodeMapFor_UnderAPlan_MarksAnUnchangedTargetOutsidePrimaryDiffs` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`: removing a link from Orders API to Domain leaves Domain inside the diffs but outside the primary diffs. Fails today: `CodeBoxDto.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T008 [A1] RED: (unit) `SystemMapperTests.ToDto_UnderAPlan_MarksTheTargetOfAPlannedLinkOutsidePrimaryDiffs` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs`. Fails today: `ExternalSystemDto.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T009 [A1] RED: (unit) `OpenSystemApiPlanTests.MethodFlowFor_UnderAPlan_MarksPrimaryDiffsLikeDiffs` in the same file as T007. Fails today: `FlowNodeDto.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T010 [A1] GREEN: Add `bool IsOutsidePrimaryDiffs = false` (with `<param>` docs) as the last parameter of `CodeBoxDto`, `FlowNodeDto`, `SystemDto` and `ExternalSystemDto` in `src/Core/VizArchitect.Core.Api/`, and set it from `DiffFocusResult.IsOutsidePrimary` in `src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs`, `FlowMapper.cs` and `SystemMapper.cs`.
- [x] T011 [A1] Add `OutsidePrimaryDiffs`, `OutsidePrimaryDiffsFlowPaths` and `OutsidePrimaryDiffsSystems` to `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.DiffsOnly.cs`, setting `IsOutsidePrimaryDiffs` the way `IsOutsideDiffs` is set.
- [x] T012 [A1] REFACTOR: Tidy the mappers; re-run `OpenSystemApiPlanTests`, `SystemMapperTests`, `DiffFocusTests`.

## Phase 4: A2, turn Primarily Nodes on or off (request 3, 3.1, 3.2, 3.3, 3.4)

Goal: a window's Primarily Nodes setting makes Show Only Diffs hide the boxes Core marks outside
the primary diffs. Test on its own: the desktop view model tests named below.

- [x] T013 [A2] RED: (unit) `CodeLevelViewModelTests.Reload_WhileDiffsOnlyAndPrimarilyNodes_HidesBoxesMarkedOutsidePrimaryDiffs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`: with Primarily Nodes off the target shows; on, it's hidden. Fails today: `MapLevelViewModel.IsPrimarilyNodes` doesn't exist.
- [x] T014 [A2] RED: (unit) `SystemLevelViewModelTests.Reload_UnderAPlan_TakesIsOutsidePrimaryDiffsFromTheCodeMapBox` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemLevelViewModelTests.cs`. Fails today: `MapBoxViewModel.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T015 [A2] RED: (unit) `WorldLevelViewModelTests.Reload_UnderAPlan_CarriesIsOutsidePrimaryDiffs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/WorldLevelViewModelTests.cs`. Fails today: `MapBoxViewModel.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T016 [A2] RED: (unit) `MethodFlowLevelViewModelTests.Reload_UnderAPlan_CarriesIsOutsidePrimaryDiffs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MethodFlowLevelViewModelTests.cs`. Fails today: `MapBoxViewModel.IsOutsidePrimaryDiffs` doesn't exist.
- [x] T017 [A2] RED: (unit) `SystemMapViewModelTests.TogglePrimarilyNodes_SetsItOnEveryKeptLevelAndNewOnes` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`. Fails today: `SystemMapViewModel.TogglePrimarilyNodes` doesn't exist.
- [x] T018 [A2] RED: (unit) `SystemMapViewModelTests.ClosePlan_WhilePrimarilyNodes_KeepsItOn` in the same file (request Q6). Fails today: `TogglePrimarilyNodes` doesn't exist.
- [x] T019 [A2] RED: (unit) `SystemMapViewModelTests.ApplyViewState_CopiesPrimarilyNodes` in the same file. Fails today: `MapViewState.IsPrimarilyNodes` doesn't exist.
- [x] T020 [A2] RED: (unit) `AppSessionViewModelPlanTests.TogglePrimarilyNodes_FlipsIsPrimarilyNodes` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/AppSessionViewModelPlanTests.cs`. Fails today: `MainWindowViewModel.TogglePrimarilyNodesCommand` doesn't exist.
- [x] T021 [A2] GREEN: In `src/Apps/VizArchitect.App.Desktop/ViewModels/`: `MapBoxViewModel` gains `IsOutsidePrimaryDiffs` (from `CodeBoxDto`, `FlowNodeDto` and a constructor parameter); `WorldLevelViewModel` and `SystemLevelViewModel` pass it; `MapLevelViewModel` gains `IsPrimarilyNodes` (reloads when shown) and hides by the mark in force; `SystemMapViewModel` gains `IsPrimarilyNodes`, `TogglePrimarilyNodes`, sets it on every kept and new level, and copies it in `MapViewState`; `MainWindowViewModel` gains `IsPrimarilyNodes` and `TogglePrimarilyNodesCommand`.
- [x] T022 [A2] REFACTOR: Tidy the view models and docs; re-run the desktop unit tests.

## Phase 5: A3, the Diffs submenu (request 1, 1.1, 2, 3)

Goal: View → Diffs holds Show Only Diffs and Primarily Nodes, only while a plan is open. Test on
its own: `ViewMenuTests` and `WindowTests` in the headless UI suite.

- [x] T023 [A3] RED: (headless UI) rename `ViewMenuTests.DiffsOnly_UnderAPlan_HidesUnchangedBoxesAndTurningItOffBringsThemBack` to `ShowOnlyDiffs_UnderAPlan_HidesUnchangedBoxesAndTurningItOffBringsThemBack` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ViewMenuTests.cs`, finding `MainWindow.ShowOnlyDiffsMenuItemName` and checking its header is `WindowText.ShowOnlyDiffs`. Fails today: neither constant exists.
- [x] T024 [A3] RED: (headless UI) rename `ViewMenuTests.DiffsOnly_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsItOff` to `DiffsSubmenu_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsShowOnlyDiffsOff` in the same file, checking `MainWindow.DiffsMenuItemName`'s visibility and header `WindowText.Diffs`. Fails today: neither constant exists.
- [x] T025 [A3] RED: (headless UI) `ViewMenuTests.PrimarilyNodes_WhileShowingOnlyDiffs_HidesUnchangedTargetsRightAway` in the same file: clicking `MainWindow.PrimarilyNodesMenuItemName` checks it and takes the box marked outside the primary diffs off the canvas. Fails today: the constant doesn't exist.
- [x] T026 [A3] RED: (headless UI) in `tests/Apps/VizArchitect.App.Desktop.UiTests/WindowTests.cs`, the plan-opens test finds `MainWindow.DiffsMenuItemName` instead of `DiffsOnlyMenuItemName`. Fails today: the constant doesn't exist.
- [x] T027 [A3] GREEN: In `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml`, replace `DiffsOnlyMenuItem` with the `DiffsMenuItem` submenu (visible while a plan is open) holding `ShowOnlyDiffsMenuItem` and `PrimarilyNodesMenuItem`; in `MainWindow.axaml.cs`, replace `DiffsOnlyMenuItemName` with `DiffsMenuItemName`, `ShowOnlyDiffsMenuItemName` and `PrimarilyNodesMenuItemName`; in `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`, replace `DiffsOnly` with `Diffs`, `ShowOnlyDiffs` and `PrimarilyNodes`.
- [x] T028 [A3] REFACTOR: Tidy; re-run the headless UI suite.

## Phase 6: A4, get back what Primarily Nodes hid (request 3.1.2)

Goal: Show Connected Nodes and Show Hidden… work on the boxes Primarily Nodes hides. Test on its
own: `MapLevelViewModelTests`.

- [x] T029 [A4] RED (guard test): (unit) `MapLevelViewModelTests.ShowConnectedNodes_WhilePrimarilyNodes_BringsBackTheUnchangedTarget` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs`. Expected to pass: hiding goes through the same hidden-key set T021 now fills from the mark in force.
- [x] T030 [A4] RED (guard test): (unit) `MapLevelViewModelTests.HiddenBoxes_WhilePrimarilyNodes_ListsTheUnchangedTarget` in the same file. Expected to pass for the same reason.
- [x] T031 [A4] REFACTOR: Re-run `MapLevelViewModelTests`.

## Dependencies

Foundational (`DiffFocus`) → A1 (Core marks) → A2 (view models) → A3 (menu) and A4 (getting
boxes back). A3 and A4 both need A2 only, so they could run in parallel.

## Implementation strategy

Smallest useful step first: the Core rule, then the mark on every box, then the desktop setting,
then the menu that lets the architect flip it.

## Docs changed

- `docs/architecture/components/vizarchitect-app-desktop/conventions.md`: the View menu entry, the hiding paragraph, the levels paragraph.
- `docs/architecture/components/vizarchitect-app-desktop/components.md`: `MainWindow.axaml(.cs)`, the text classes, `MainWindowViewModel`, `SystemMapViewModel`, `MapLevelViewModel`.
- `docs/architecture/modules/VizArchitect.Core.md`: the `DiffFocus` paragraph.
- `docs/architecture/modules/VizArchitect.Core.Api.md`: the read flags paragraph. The planned
  note on the fake's new sets was left out: no doc describes the fake's Diffs Only scripting.
- Domain docs: none. The request lists no domain changes.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.
