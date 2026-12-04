# Tasks: Request 016, Diffs Only view

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: Core marks, and leaves out on request; D2: a level works it out on every reload).

## Test commands

Run from the repository root.

| What | Command |
|---|---|
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| CLI unit tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Performance tests | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used (from each suite's **When to use**):

- **Unit:** Core logic, desktop view models, CLI commands and output mapping.
- **Headless UI:** one test per user action that adds or changes a menu item, a dialog, or what the
  map shows.
- **Performance:** every map read under a plan now runs the Diffs Only rule.
- **Integration:** not used. Nothing in `Storage/`, `Settings/` or a language adapter changes.

---

## Phase 1: Setup

No setup. No new projects, packages or test projects.

## Phase 2: Foundational

The contract fields every action needs. Each new field has a default, so no behavior changes yet.

- [ ] T001 Add `bool DiffsOnly = false` as the last parameter of `CodeMapRequest` (`src/Core/VizArchitect.Core.Api/CodeMapRequest.cs`) and `MethodFlowRequest` (`src/Core/VizArchitect.Core.Api/MethodFlowRequest.cs`), each documented with a `<param>` tag: "Whether to leave out the boxes outside the open plan's diffs, and every line to them. Needs an open plan."
- [ ] T002 [P] Add `bool IsOutsideDiffs = false` and `bool HasLeftOutNeighbors = false` as the last parameters of `CodeBoxDto` (`src/Core/VizArchitect.Core.Api/CodeBoxDto.cs`) and `FlowNodeDto` (`src/Core/VizArchitect.Core.Api/FlowNodeDto.cs`), with `<param>` docs: "With a plan open, whether Diffs Only would hide it." / "In a diffs-only read, whether a line joins it to a box that was left out."
- [ ] T003 [P] Add `bool IsOutsideDiffs = false` as the last parameter of `SystemDto` (`src/Core/VizArchitect.Core.Api/SystemDto.cs`) and `ExternalSystemDto` (`src/Core/VizArchitect.Core.Api/ExternalSystemDto.cs`), documented as in T002.
- [ ] T004 Let tests set the marks in `FakeOpenSystem` (`tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.cs`, `FakeOpenSystem.Plans.cs`): add an `OutsideDiffs` set of box keys. `CodeMapFor`, `MethodFlowFor` and `Current` set `IsOutsideDiffs` from it while a plan is open, and `CodeMapFor` / `MethodFlowFor` with `DiffsOnly` leave those boxes and their lines out, or throw `DomainRuleException` with no plan open.
- [ ] T005 Run the full suite (`dotnet test VizArchitect.sln`). Nothing should change.

---

## Phase 3: A1, a map read marks and leaves out (Core) [core/flows/read-with-diff-marks.md]

**Goal:** `CodeMapFor`, `MethodFlowFor` and `Current` mark which boxes Diffs Only would hide, and
a `DiffsOnly` read leaves them out (request 2, 3, 4.2, 8, 8.3).

**Test on its own:** the Core unit tests in `DiffFocusTests`, `OpenSystemApiPlanTests` and
`SystemMapperTests`, against an in-memory system with a plan open. No app involved.

### The rule (`DiffFocus`)

- [ ] T006 [A1] RED (unit): `DiffFocusTests.ForCodeMap_UnchangedBoxWithNoLineToADiff_IsOutside` in `tests/Core/VizArchitect.Core.Tests/Planning/DiffFocusTests.cs`. It should fail today because `DiffFocus` doesn't exist (compile error).
- [ ] T007 [A1] GREEN: Create `DiffFocusResult` (`src/Core/VizArchitect.Core/Planning/DiffFocusResult.cs`: `Outside`, `WithLeftOutNeighbors`, `IsOutside(key)`) and `DiffFocus.ForCodeMap(CodeMap)` (`src/Core/VizArchitect.Core/Planning/DiffFocus.cs`). A box is a diff box when its `PlanStatus` has any status but unchanged. Any other box is outside.
- [ ] T008 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_FlaggedBox_StaysInside`. It should fail because flagged boxes with no other status aren't treated as diffs yet.
- [ ] T009 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_BoxJoinedToADiffByALineEitherWay_StaysInside` (one case per direction). It should fail because neighbors aren't counted yet.
- [ ] T010 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_BoxJoinedByARolledUpLine_StaysInside`. It should fail for the same reason, on a rolled-up `CodeMapLine`.
- [ ] T011 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_NeighbourOfANeighbour_IsOutside`. It should fail if T012 counts more than one step out. Write it with T012, and mark it a **guard test** if it passes straight away.
- [ ] T012 [A1] GREEN: In `DiffFocus.ForCodeMap`, count flagged boxes as diffs, and keep the far end of every line (at any depth of expanded boxes) that touches a diff box. One step only.
- [ ] T013 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_ExpandedBoxHoldingAKeptChild_StaysInside`. It should fail because holders aren't kept yet: the holder is unchanged and joined to nothing.
- [ ] T014 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_TargetOfAPlannedLink_StaysInsideButItsOtherNeighboursDont`. It should fail on the second half until the rule is one step from diff boxes only (request Q3, Reading B).
- [ ] T015 [A1] GREEN: In `DiffFocus.ForCodeMap`, keep every ancestor of a kept box. Make sure a link target counts only as a neighbor, never as a diff box.
- [ ] T016 [P] [A1] RED (unit): `DiffFocusTests.ForCodeMap_KeptBoxJoinedToAnOutsideBox_HasLeftOutNeighbours`. It should fail because `WithLeftOutNeighbors` is empty.
- [ ] T017 [A1] GREEN: Fill `WithLeftOutNeighbors` in `DiffFocus.ForCodeMap`: kept boxes with a line to an outside box.
- [ ] T018 [P] [A1] RED (unit): `DiffFocusTests.ForFlow_ChangedStep_KeepsItsParentChildrenAndAncestors` and `DiffFocusTests.ForFlow_UnchangedSubtreeAwayFromChanges_IsOutside`. They should fail because `ForFlow` doesn't exist.
- [ ] T019 [P] [A1] RED (unit): `DiffFocusTests.ForFlow_ArrowBackToAChangedNode_KeepsTheArrowNode`. It should fail because `ForFlow` doesn't exist.
- [ ] T020 [A1] GREEN: Add `DiffFocus.ForFlow(MethodFlowTree, Func<FlowTreeNode, PlanStatusSet?> statusOf)`. Neighbors are parent–child edges and arrows back. A node's ancestors hold it.
- [ ] T021 [P] [A1] RED (unit): `DiffFocusTests.ForWorld_ExternalSystemNotLinkedToAChangedSystem_IsOutside` and `DiffFocusTests.ForWorld_PlanWithNoChanges_PutsTheSystemOutside`. They should fail because `ForWorld` doesn't exist.
- [ ] T022 [A1] GREEN: Add `DiffFocus.ForWorld(SoftwareSystem, PlannedSystem)`, using the system's and external systems' statuses and the integrations between them.
- [ ] T023 [A1] REFACTOR: Pull the shared "diffs, plus neighbors one step out, plus holders" walk in `DiffFocus.cs` into one private method that all three entries use. Re-run `DiffFocusTests`.

### The reads

- [ ] T024 [P] [A1] RED (unit): `OpenSystemApiPlanTests.CodeMapFor_UnderAPlan_MarksBoxesOutsideTheDiffs` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`. It should fail because `IsOutsideDiffs` is always false.
- [ ] T025 [P] [A1] RED (unit): `OpenSystemApiPlanTests.CodeMapFor_WithNoPlanOpen_MarksNothing`. This is a **guard test**: it passes today, and must keep passing after T027.
- [ ] T026 [P] [A1] RED (unit): `OpenSystemApiPlanTests.CodeMapFor_DiffsOnly_LeavesOutOutsideBoxesAndTheirLinesAndMarksLeftOutNeighbours`. It should fail because `DiffsOnly` is ignored.
- [ ] T027 [A1] GREEN: In `OpenSystemApi.CodeMapFor` (`src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`), run `DiffFocus.ForCodeMap` when `read.Planned` isn't null. Pass the result and `request.DiffsOnly` to `CodeMapMapper.ToDto` (`src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs`), which sets the marks. With `DiffsOnly`, it drops the outside boxes (children included) and every line with an end among them.
- [ ] T028 [P] [A1] RED (unit): `OpenSystemApiPlanTests.CodeMapFor_DiffsOnlyWithNoPlanOpen_IsRefused`. It should fail because no exception is thrown.
- [ ] T029 [A1] GREEN: At the start of `CodeMapFor` and `MethodFlowFor`, throw `DomainRuleException("Diffs only needs an open plan.")` when `DiffsOnly` is set and no plan is open.
- [ ] T030 [P] [A1] RED (unit): `OpenSystemApiPlanTests.MethodFlowFor_UnderAPlan_MarksNodesAndDiffsOnlyLeavesThemOut`. It should fail because flow nodes aren't marked.
- [ ] T031 [A1] GREEN: In `OpenSystemApi.MethodFlowFor`, run `DiffFocus.ForFlow` under a plan. `FlowMapper.ToDto` (`src/Core/VizArchitect.Core/ApiAdapters/FlowMapper.cs`) sets the marks. With `DiffsOnly`, it drops outside nodes from `Branches`, and class boxes left with no node.
- [ ] T032 [P] [A1] RED (unit): `SystemMapperTests.ToDto_UnderAPlan_MarksExternalSystemsOutsideTheDiffs` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs`. It should fail because `IsOutsideDiffs` is always false.
- [ ] T033 [A1] GREEN: In `SystemMapper` (`src/Core/VizArchitect.Core/ApiAdapters/SystemMapper.cs`), set `SystemDto.IsOutsideDiffs` and `ExternalSystemDto.IsOutsideDiffs` from `DiffFocus.ForWorld` when a plan is open.
- [ ] T034 [A1] REFACTOR: Put the "leave out outside boxes and their lines" step in one place in `CodeMapMapper`, and the flow one in `FlowMapper`. Check that the mappers' signatures read clearly. Re-run `OpenSystemApiPlanTests` and `SystemMapperTests`.

### Speed

- [ ] T035 [P] [A1] RED (performance): `MapActionTimingTests.ComponentCodeMap_UnderAPlanWithDiffMarks_TakesASecondAtMost` and `MapActionTimingTests.MethodFlowFor_UnderAPlanWithDiffMarks_TakesOneSecondAtMost` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs`. They plan one change in the MiRead copy, then time the reads. These are **guard tests**, written before T027 and T031: they pass today and must stay under target after them. Re-run them after T034.

---

## Phase 4: A2, an agent reads a level as diffs only (CLI) [cli/flows/diffs-only-read.md]

**Goal:** `map show --diffs-only` and `flow show --diffs-only` under a plan (request 8, 8.1–8.4,
Q12–Q15).

**Test on its own:** `MapCommandsTests` and `FlowCommandsTests` against `FakeOpenSystem` with
`OutsideDiffs` set (T004). Doesn't need A1's Core code.

- [ ] T036 [P] [A2] RED (unit): `MapCommandsTests.MapShow_DiffsOnlyUnderAPlan_PrintsOnlyKeptBoxesWithHasLeftOutNeighbours` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/MapCommandsTests.cs`. It should fail because `--diffs-only` is an unknown option (a `usage` answer).
- [ ] T037 [P] [A2] RED (unit): `MapCommandsTests.MapShow_WithoutDiffsOnly_LeavesHasLeftOutNeighboursOut`. This is a **guard test**: it passes today, and must keep passing after T039.
- [ ] T038 [P] [A2] RED (unit): `MapCommandsTests.MapShow_DiffsOnlyWithNoPlan_AnswersARuleFailure`. It should fail because the option is unknown (`usage`, not `rule`).
- [ ] T039 [A2] GREEN: Add `OptionNames.DiffsOnly` (`src/Apps/VizArchitect.App.Cli/Commands/OptionNames.cs`) and `CliText.DiffsOnlyOption` (`src/Apps/VizArchitect.App.Cli/Text/CliText.cs`). In `MapCommands.BuildShow` (`src/Apps/VizArchitect.App.Cli/Commands/MapCommands.cs`), declare `--diffs-only`, pass it as `CodeMapRequest.DiffsOnly`, and declare `CommandFailures.ReadRefusable`. Add `bool? HasLeftOutNeighbors` to `BoxOutput` (`src/Apps/VizArchitect.App.Cli/Output/BoxOutput.cs`). `OutputMapper.CodeMapOf` (`src/Apps/VizArchitect.App.Cli/Output/OutputMapper.cs`) sets it only when the read was diffs only.
- [ ] T040 [P] [A2] RED (unit): `FlowCommandsTests.FlowShow_DiffsOnlyUnderAPlan_PrintsOnlyKeptNodesWithHasLeftOutNeighbours` and `FlowCommandsTests.FlowShow_DiffsOnlyWithNoPlan_AnswersARuleFailure` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/FlowCommandsTests.cs`. They should fail because the option is unknown.
- [ ] T041 [A2] GREEN: In `FlowCommands.BuildShow` (`src/Apps/VizArchitect.App.Cli/Commands/FlowCommands.cs`), declare `--diffs-only` and pass it as `MethodFlowRequest.DiffsOnly`. Add `bool? HasLeftOutNeighbors` to `FlowNodeOutput` (`src/Apps/VizArchitect.App.Cli/Output/FlowNodeOutput.cs`), set by `OutputMapper.FlowOf` only for a diffs-only read.
- [ ] T042 [P] [A2] RED (unit): `DescribeCommandTests.Describe_MapShowAndFlowShow_ListDiffsOnlyAndHasLeftOutNeighbours` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/DescribeCommandTests.cs`. It should fail because the result field isn't declared.
- [ ] T043 [A2] GREEN: Declare `hasLeftOutNeighbors` in `ResultFields` (`src/Apps/VizArchitect.App.Cli/Commands/ResultFields.cs`), with `CliText.HasLeftOutNeighborsField`, on both commands' `ResultFields`.
- [ ] T044 [A2] REFACTOR: Share the "was this a diffs-only read" handling between `CodeMapOf` and `FlowOf` in `OutputMapper` if it's repeated. Re-run `MapCommandsTests`, `FlowCommandsTests` and `DescribeCommandTests`.

---

## Phase 5: A3, turn Diffs Only on or off (desktop) [desktop/flows/toggle-diffs-only.md]

**Goal:** View → Diffs Only hides, on every level, the boxes Core marks outside the diffs. Turning
it off undoes only its own hiding (request 1, 1.1, 4, 4.1, 4.2, 4.4, 5, 5.1, 5.3; D2).

**Test on its own:** desktop view model tests against `FakeOpenSystem` with `OutsideDiffs` set,
and one headless UI test. Doesn't need A1's Core code.

### Marks reach the boxes

- [ ] T045 [P] [A3] RED (unit): `CodeLevelViewModelTests.Reload_UnderAPlan_CarriesIsOutsideDiffsOntoTheBoxes` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`. It should fail because `MapBoxViewModel` has no `IsOutsideDiffs`.
- [ ] T046 [A3] GREEN: Add `IsOutsideDiffs` to `MapBoxViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs`), kept by `Without`. Set it from `CodeBoxDto` in `CodeLevelViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`).
- [ ] T047 [P] [A3] RED (unit): One test per level: `MethodFlowLevelViewModelTests.Reload_UnderAPlan_CarriesIsOutsideDiffs` (from `FlowNodeDto`), `WorldLevelViewModelTests.Reload_UnderAPlan_CarriesIsOutsideDiffs` (from `SystemDto` / `ExternalSystemDto`), `SystemLevelViewModelTests.Reload_UnderAPlan_TakesIsOutsideDiffsFromTheCodeMapBox` and `ComponentLevelViewModelTests.Reload_UnderAPlan_TakesIsOutsideDiffsFromTheCodeMapBox`, all in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/`. They should fail because those levels don't set the mark.
- [ ] T048 [A3] GREEN: Set `IsOutsideDiffs` in `MethodFlowLevelViewModel`, `WorldLevelViewModel`, `SystemLevelViewModel` and `ComponentLevelViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/`). The System and component levels look up the `CodeMapFor` box with the same key, from the read they already make for lines.

### Hiding

- [ ] T049 [P] [A3] RED (unit): `MapLevelViewModelTests.ReplaceBoxes_WhileDiffsOnly_HidesBoxesMarkedOutsideAndTheirLines` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs`. It should fail because `IsDiffsOnly` doesn't exist.
- [ ] T050 [P] [A3] RED (unit): `MapLevelViewModelTests.TurningDiffsOnlyOff_KeepsBoxesHiddenByHand`. It should fail because `IsDiffsOnly` doesn't exist.
- [ ] T051 [P] [A3] RED (unit): `MapLevelViewModelTests.HideWhileDiffsOnly_StaysHiddenAfterTurningItOff`. It should fail because `IsDiffsOnly` doesn't exist.
- [ ] T052 [A3] GREEN: In `MapLevelViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`):
  - add `IsDiffsOnly` (setting it reloads when shown, else marks the level out of date) and a `shownByHand` set;
  - `ReplaceBoxes` hides Hide's list ∪ (boxes marked outside − `shownByHand`) while it's on;
  - `ReplaceLines` keeps every line it's given in `allLines`;
  - Hide takes the box out of `shownByHand`;
  - turning off clears `shownByHand`.
- [ ] T053 [P] [A3] RED (unit): `MapLevelViewModelTests.ShownEmptyHint_EveryBoxHiddenByDiffsOnly_SaysNothingChangesHere` and `MapLevelViewModelTests.ShownEmptyHint_LevelWithNoBoxes_IsTheLevelsOwnHint`. The first should fail because `ShownEmptyHint` doesn't exist.
- [ ] T054 [A3] GREEN: Add `MapText.DiffsOnlyEmptyHint` ("Nothing in this plan changes here.") in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`, and `ShownEmptyHint` to `MapLevelViewModel`. Bind the empty hint in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml` to `ShownEmptyHint`.

### The toggle

- [ ] T055 [P] [A3] RED (unit): `SystemMapViewModelTests.ToggleDiffsOnly_SetsItOnEveryKeptLevel` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`. It should fail because `ToggleDiffsOnly` doesn't exist.
- [ ] T056 [A3] GREEN: Add `IsDiffsOnly`, `ToggleDiffsOnly()` and `TurnOffDiffsOnly()` to `SystemMapViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`). They set the flag on the world level, the System level, and every kept component, code and flow level, and set it on new levels as they're made.
- [ ] T057 [P] [A3] RED (unit): `MainWindowViewModelPlanTests.ToggleDiffsOnly_FlipsIsDiffsOnly` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelPlanTests.cs`. It should fail because the command doesn't exist.
- [ ] T058 [A3] GREEN: Add `ToggleDiffsOnlyCommand` and `IsDiffsOnly` to `MainWindowViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`). Add `WindowText.DiffsOnly` ("_Diffs Only") in `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`. Add `DiffsOnlyMenuItem` to the View menu in `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml`, after Show Other Build Units, with `ToggleType="CheckBox"`, `StaysOpenOnClick="True"`, `IsChecked="{Binding IsDiffsOnly, Mode=OneWay}"` and `IsVisible="{Binding IsPlanOpen}"`. Expose the name as a constant in `MainWindow.axaml.cs`.
- [ ] T059 [A3] RED (headless UI): `ViewMenuTests.DiffsOnly_UnderAPlan_HidesUnchangedBoxesAndTurningItOffBringsThemBack` in `tests/Apps/VizArchitect.App.Desktop.UiTests/ViewMenuTests.cs`. It should fail until T058's menu item exists. Write it before T058 if working strictly in order.
- [ ] T060 [A3] REFACTOR: Tidy `MapLevelViewModel`'s hiding code: one private "keys hidden now" method used by `ReplaceBoxes` and `HiddenBoxes`. Re-run the desktop unit tests and `ViewMenuTests`.

---

## Phase 6: A4, the plan closes or another opens (desktop) [desktop/flows/plan-opens-or-closes.md]

**Goal:** Closing the plan turns Diffs Only off and hides the menu item. Opening another plan keeps
it on (request 1.2, 1.2.1, Q1).

**Test on its own:** `SystemMapViewModelTests` with `FakeOpenSystem` opening and closing plans,
plus one headless UI test.

- [ ] T061 [P] [A4] RED (unit): `SystemMapViewModelTests.ClosePlan_WhileDiffsOnly_TurnsItOffOnEveryLevel`. It should fail because nothing turns it off.
- [ ] T062 [P] [A4] RED (unit): `SystemMapViewModelTests.OpenAnotherPlan_WhileDiffsOnly_KeepsItOn`. This is a **guard test**: it passes once T056 exists, and must keep passing after T063.
- [ ] T063 [A4] GREEN: In `SystemMapViewModel`'s `Changed` handler, call `TurnOffDiffsOnly()` when `IOpenSystem.OpenPlanId` is null and `IsDiffsOnly` is on. Raise `IsDiffsOnly` changed on `MainWindowViewModel`.
- [ ] T064 [A4] RED (headless UI): `ViewMenuTests.DiffsOnly_IsHiddenWithNoPlanOpenAndClosingThePlanTurnsItOff`. It should fail because closing the plan leaves Diffs Only on (it passes once T063 is done).
- [ ] T065 [A4] REFACTOR: Check that `MainWindowViewModel` raises `IsPlanOpen` and `IsDiffsOnly` together in one place. Re-run `SystemMapViewModelTests` and `ViewMenuTests`.

---

## Phase 7: A5, the plan changes while Diffs Only is on (desktop) [desktop/flows/plan-changes-while-on.md]

**Goal:** a plan edit shows or hides boxes right away. Boxes the user brought back stay (request 4.3).

**Test on its own:** `CodeLevelViewModelTests` with `FakeOpenSystem` changing `OutsideDiffs` and
raising `Changed`.

- [ ] T066 [P] [A5] RED (unit): `CodeLevelViewModelTests.Changed_WhileDiffsOnly_HidesAndShowsBoxesByTheNewMarks`. This is a **guard test** once A3 is done (levels already reload on `Changed`). It proves request 4.3.
- [ ] T067 [P] [A5] RED (unit): `CodeLevelViewModelTests.Changed_WhileDiffsOnly_KeepsBoxesShownByHand`. This is a **guard test** once A3 is done.
- [ ] T068 [A5] RED (headless UI): `PlanTests.DiffsOnly_AddingAChange_ShowsItsBoxRightAway` in `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanTests.cs`. This is a **guard test** once A3 is done.
- [ ] T069 [A5] GREEN: Only if T066–T068 fail: make the reload on `Changed` carry `IsDiffsOnly` and `shownByHand` through (`MapLevelViewModel`). Otherwise nothing to write.
- [ ] T070 [A5] REFACTOR: None expected. Re-run `CodeLevelViewModelTests` and `PlanTests`.

---

## Phase 8: A6, Show Hidden… and Show All Hidden while Diffs Only is on (desktop) [desktop/flows/show-hidden.md]

**Goal:** Show Hidden… lists boxes hidden by Diffs Only. Picking one keeps it shown. Show All
Hidden shows everything and turns Diffs Only off (request 5.2, Q10).

**Test on its own:** `MapLevelViewModelTests` and `ShowHiddenDialogViewModelTests`, plus one
headless UI test.

- [ ] T071 [P] [A6] RED (unit): `MapLevelViewModelTests.HiddenBoxes_WhileDiffsOnly_ListsHiddenByHandAndByDiffsOnly`. It should fail because `HiddenBoxes` is Hide's list only.
- [ ] T072 [P] [A6] RED (unit): `ShowHiddenDialogViewModelTests.PickingABoxHiddenByDiffsOnly_ShowsItWhileDiffsOnlyStaysOn` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ShowHiddenDialogViewModelTests.cs`. It should fail because `Show` only takes boxes out of Hide's list.
- [ ] T073 [A6] GREEN: In `MapLevelViewModel`, make `HiddenBoxes` cover Hide's list plus the boxes hidden by Diffs Only (as `HiddenBoxViewModel`, in map order after Hide's). `Show(boxes)` adds a box marked outside to `shownByHand`. The Show Hidden and Show All Hidden `CanExecute` read `HiddenBoxes`.
- [ ] T074 [P] [A6] RED (unit): `MapLevelViewModelTests.ShowAllHidden_WhileDiffsOnly_ShowsEverythingAndTurnsDiffsOnlyOff`. It should fail because nothing turns Diffs Only off.
- [ ] T075 [A6] GREEN: Give `MapLevelViewModel` a `turnOffDiffsOnly` callback, set by `SystemMapViewModel` to `TurnOffDiffsOnly`. `ShowAllHidden` clears Hide's list and `shownByHand`, then calls it while `IsDiffsOnly`.
- [ ] T076 [A6] RED (headless UI): `HideTests.ShowHidden_WhileDiffsOnly_ListsBoxesDiffsOnlyHid` in `tests/Apps/VizArchitect.App.Desktop.UiTests/HideTests.cs`. It should fail until T073.
- [ ] T077 [A6] REFACTOR: Make sure `ShowHiddenDialogViewModel` needs no change beyond reading `HiddenBoxes`. Re-run `MapLevelViewModelTests`, `ShowHiddenDialogViewModelTests` and `HideTests`.

---

## Phase 9: A7, Show Connected Nodes (desktop) [desktop/flows/show-connected-nodes.md]

**Goal:** a box with a neighbor hidden by Hide or Diffs Only offers Show Connected Nodes. It brings
those neighbors back, one step out, and their lines while connections are hidden. It works with
or without a plan (request 6, 6.1, 6.2, 7, 7.1, 7.2, Q11).

**Test on its own:** `MapLevelViewModelTests` and the per-level box menu tests, plus one headless
UI test.

- [ ] T078 [P] [A7] RED (unit): `MapLevelViewModelTests.ShowConnectedNodes_BringsBackNeighboursHiddenByHideWithNoPlan`. It should fail because the command doesn't exist.
- [ ] T079 [P] [A7] RED (unit): `MapLevelViewModelTests.ShowConnectedNodes_WhileDiffsOnly_BringsBackNeighboursEitherDirectionOneStepOut`. It should fail because the command doesn't exist.
- [ ] T080 [A7] GREEN: Add `ShowConnectedNodesCommand` to `MapLevelViewModel`. It finds the far ends of the lines in `allLines` that touch the selected box or a box inside it. For each one hidden by Hide or Diffs Only, it takes it out of Hide's list, and adds it to `shownByHand` when it's marked outside. Then it reloads.
- [ ] T081 [P] [A7] RED (unit): `MapLevelViewModelTests.ShowConnectedNodes_WhileConnectionsHidden_ShowsOnlyTheLinesToTheBroughtBackBoxes`. It should fail because those lines stay hidden.
- [ ] T082 [A7] GREEN: Add `connectionsShownBetween` (box-key pairs) to `MapLevelViewModel`. `ShownConnections` includes lines whose ends are a pair in it. Hide All Connections and Show All Connections clear it. Show Connected Nodes adds its pairs while connections are hidden.
- [ ] T083 [P] [A7] RED (unit): `MapLevelViewModelTests.BoxMenu_NoHiddenNeighbour_HasNoShowConnectedNodes` and `MapLevelViewModelTests.BoxMenu_HiddenNeighbour_HasShowConnectedNodesAfterHide`. The second should fail because the menu item doesn't exist.
- [ ] T084 [A7] GREEN: Add `MapText.ShowConnectedNodes` ("Show Connected Nodes") in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`, and a protected `ShowConnectedNodesMenuItems()` to `MapLevelViewModel` that yields the item only while the selected box has a hidden neighbor. Put it right after `HideMenuItem()` in the box menus of `WorldLevelViewModel`, `SystemLevelViewModel`, `ComponentLevelViewModel` and `CodeLevelViewModel`, and in `MethodFlowLevelViewModel`'s node menu.
- [ ] T085 [P] [A7] RED (unit): `MethodFlowLevelViewModelTests.NodeMenu_WhileDiffsOnlyWithAHiddenNeighbour_HasShowConnectedNodes`. It should fail until T084 adds it to the flow menu.
- [ ] T086 [A7] RED (headless UI): `HideTests.ShowConnectedNodes_BringsBackAHiddenNeighbour` in `tests/Apps/VizArchitect.App.Desktop.UiTests/HideTests.cs`. It should fail until T084.
- [ ] T087 [A7] REFACTOR: Make the "far ends of lines touching a box or a box inside it" lookup one private method, reused by `ShowConnectedNodes` and its menu check. Re-run `MapLevelViewModelTests`, `MethodFlowLevelViewModelTests` and `HideTests`.

---

## Final phase: Polish

- [ ] T088 [P] Update the architecture docs as `architecture/doc-changes.md` lists:
  - `docs/architecture/services.md`;
  - `docs/architecture/modules/VizArchitect.Core.md` and `VizArchitect.Core.Api.md`;
  - `docs/architecture/components/vizarchitect-app-desktop/conventions.md` and `components.md`;
  - `docs/architecture/components/vizarchitect-app-cli/components.md`.
- [ ] T089 [P] Update the shipped command-line docs:
  - `docs/cli/commands.md` and `docs/cli/vizarchitect.1`: `--diffs-only` on `map show` and `flow show`, `hasLeftOutNeighbors`, and the `rule` failure;
  - `docs/cli/guides/plans.md`: a "Focus on the changes" section;
  - `docs/cli/answers-and-failures.md`: "Diffs only needs an open plan.".
- [ ] T090 Run the full suite (`dotnet test VizArchitect.sln`) and the performance suite (`dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only`). Both must pass.

---

## Dependencies

```mermaid
flowchart LR
  F[Phase 2: Foundational T001–T005] --> A1[A1 Core marks]
  F --> A2[A2 CLI read]
  F --> A3[A3 Toggle]
  A3 --> A4[A4 Plan opens/closes]
  A3 --> A5[A5 Plan changes]
  A3 --> A6[A6 Show Hidden]
  A3 --> A7[A7 Show Connected Nodes]
  A1 --> P[Polish]
  A2 --> P
  A4 --> P
  A5 --> P
  A6 --> P
  A7 --> P
```

- A1, A2 and A3 each need only the Foundational contract and fakes, so they can run side by side.
  The apps' tests use `FakeOpenSystem`, so A2 and A3 don't wait on A1's Core code. Running the
  real apps end to end needs A1.
- A4–A7 build on A3's `IsDiffsOnly`, `shownByHand` and `allLines`. A7's no-plan path (T078) needs
  only `allLines`.

## Parallel examples

- **A1:** T008, T009, T010 together (one test file, separate tests). Later T024, T025, T026, T028,
  T030, T032 together (two test files). T035 alongside any of them.
- **A2:** T036, T037, T038 together; T040 and T042 alongside them.
- **A3:** T045 and T047 together (different test files); T049, T050, T051, T053 together; T055 and
  T057 alongside them.
- **A4:** T061 and T062 together.
- **A5:** T066 and T067 together.
- **A6:** T071, T072 and T074 together.
- **A7:** T078, T079, T081, T083, T085 together.
- **Across actions:** A1 (Core), A2 (CLI) and A3 (desktop) touch different projects and can be
  worked by three people at once after Phase 2.

## Implementation strategy

1. **First increment: Foundational + A1.** Core then marks and leaves out correctly, proven by
   unit and performance tests. It's the smallest piece that's useful on its own, and both apps
   need it.
2. **A2.** Agents can read diffs only straight away. It's small (one option, one field) and
   independent of the desktop.
3. **A3.** The desktop toggle: the main thing architects see.
4. **A4, then A5.** They make the toggle behave correctly around plan changes. A5 is mostly
   guard tests.
5. **A6, then A7.** Show Hidden and Show Connected Nodes build on A3's state.
6. **Polish.** Docs and the full and performance runs.

## Summary

| Action | Tasks |
|---|---|
| Foundational | 5 |
| A1 Core marks and leaves out | 30 |
| A2 CLI diffs-only read | 9 |
| A3 Toggle Diffs Only | 16 |
| A4 Plan opens or closes | 5 |
| A5 Plan changes while on | 5 |
| A6 Show Hidden / Show All Hidden | 7 |
| A7 Show Connected Nodes | 10 |
| Polish | 3 |
| **Total** | **90** |

Test suites whose **When to use** is missing or `TBD`: none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking:

- Added the performance guard tests (T035): every map read under a plan now runs the rule, which
  the performance suite's When to use calls for (C5).
- Added `FakeOpenSystem` support (T004), so the app phases can be tested on their own (C2, C4).
- Added a headless UI test to each desktop action that changes a menu item, a dialog or what the
  map shows: T059, T064, T068, T076, T086 (C5).
- Added the `describe` result-field test and task (T042, T043) and the shipped CLI docs (T089), for
  the CLI conventions (C2).
