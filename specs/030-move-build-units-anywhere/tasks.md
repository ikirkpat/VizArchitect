# Tasks: Move Build Units Anywhere (030)

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(D1: one list method, D2: all targets on drag start, D3: Core's Find, components only).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <project> --filter "FullyQualifiedName~<ClassOrTest>"` |
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| CLI unit tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used, from their **When to use**: **unit** (logic in Core classes, desktop view models and
map helpers, CLI commands) and **headless UI** (each user action that adds or changes a menu item,
a dialog or what the map shows). **Integration** isn't needed: no code in Core's `Storage/` or
`Settings/` changes (the new change only lists files for the existing store to write). **Performance**
isn't needed: the per-component verdict read grows with the number of components, which stays
small. **Release** isn't needed: no packaging change.

## Phase 1: Setup

- [x] T001 Read `docs/conventions/` and the desktop and CLI `conventions.md` through the `mich-write-code` skill before the first code task.

## Phase 2: Foundational

None. Each Core.Api addition is made in the first action that needs it, with its test fake.

## Phase 3: A1 — Core moves build units, with or without a plan (request 1, 2, 2.1–2.3, 3, 8)

**Goal:** `IOpenSystem.MoveBuildUnits(list, to)` replaces `MoveBuildUnit`. It skips build units
already in the target, refuses as a whole, and works on the actual state or the open plan.
**Test on its own:** Core unit tests only; no front end needed.

- [x] T002 [P] [A1] RED (unit): `SoftwareSystemTests.MovesNeeded_LeavesOutBuildUnitsAlreadyInTheTarget` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs`. Fails today: `MovesNeeded` doesn't exist.
- [x] T003 [P] [A1] RED (unit): `SoftwareSystemTests.MoveRefusalFor_NameTakenInTarget_GivesTheReason` and `MoveRefusalFor_TwoMovedShareAName_GivesTheReason` and `MoveRefusalFor_NoSuchComponent_GivesTheReason`, same file. Fail today: `MoveRefusalFor` doesn't exist.
- [x] T004 [P] [A1] RED (unit): `SoftwareSystemTests.MoveBuildUnits_OneRefused_MovesNone` and `MoveBuildUnits_MovesEachWithItsLinksAndCode`, same file. Fail today: `MoveBuildUnits` doesn't exist.
- [x] T005 [P] [A1] RED (unit): `SoftwareSystemPackageGroupTests.MoveBuildUnit_TakesItsGroupsHomeLevelsWithIt` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails today: `MoveBuildUnit` doesn't re-point group homes.
- [x] T005a [A1] RED (unit): `SoftwareSystemIntegrationTests.AddIntegration_HandMadeBetweenBuildUnitsInDifferentComponents_IsAllowed` and `MoveBuildUnit_WithAHandMadeLinkToABuildUnitLeftBehind_KeepsTheLink` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemIntegrationTests.cs`. Fails today: `RequireEndsDiffer` throws `OtherComponentReason`.
  *Added during implementation:* the user decided (2026-12-17) that hand-drawn links may cross components, so a moved build unit keeps its links and a saved folder still opens. Drawing on the map still offers only the build units on the level.
- [x] T005b [A1] GREEN: in `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs` drop the different-components check from `RequireEndsDiffer` and delete the now unused `OtherComponentReason`. T005a passes.
- [x] T005c [A1] RED (integration, guard test): `JsonSystemFolderStoreTests.Save_HandMadeLinkToOtherComponent_RoundTrips` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`. Storage code is unchanged, so this passes once T005b is in; it guards that a moved build unit's folder still loads.
- [x] T006 [A1] GREEN: add `MovesNeeded`, `MoveRefusalFor`, `MoveBuildUnits` to `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`; add `RePointGroupHomes` to `MoveBuildUnit` (moving it from `SoftwareSystem.Planning.cs` to `SoftwareSystem.cs`, since it's no longer plan only). T002–T005 pass.
- [x] T007 [A1] REFACTOR: share the uniqueness check between `MoveRefusalFor` and `RequireBuildUnitIsUnique` in `SoftwareSystem.cs`; re-run `SoftwareSystemTests` and `SoftwareSystemPlannedCodeTests`.
- [x] T008 [P] [A1] RED (unit): `BuildUnitChangeTests.MoveBuildUnitsChange_WritesNewFilesAndDeletesOldOnes` (build unit file, code file, link files of build units linking to it, package group files) and `MoveBuildUnitsChange_SummaryIsMovedWithNamesAndTarget` in `tests/Core/VizArchitect.Core.Tests/Editing/Changes/BuildUnitChangeTests.cs`. Fail today: `MoveBuildUnitsChange` doesn't exist.
- [x] T009 [A1] GREEN: add `src/Core/VizArchitect.Core/Editing/Changes/MoveBuildUnitsChange.cs` (`ISystemChange`), following `EditBuildUnitChange`'s new-ID files. T008 passes.
- [x] T010 [A1] REFACTOR: pull the files shared with `EditBuildUnitChange`'s ID change into one helper in `Editing/Changes/` if they repeat; re-run `BuildUnitChangeTests`.
- [x] T011 [P] [A1] RED (unit): `OpenSystemApiTests.MoveBuildUnits_WithNoPlan_MovesInTheActualStateAsUnsavedWork` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`. Fails today: `MoveBuildUnits` isn't on `IOpenSystem`.
  *Changed during implementation:* written in `OpenSystemApiPlanTests.cs` beside the plan cases, replacing `MoveBuildUnit_WithNoPlan_ThrowsOpenAPlanFirst`, to reuse that file's helpers.
- [x] T012 [P] [A1] RED (unit): `OpenSystemApiPlanTests.MoveBuildUnits_UnderAPlan_AddsOneEntryPerMovedUnit`, `MoveBuildUnits_AllAlreadyThere_ChangesNothing`, `MoveBuildUnits_OneRefused_ChangesNothing` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`; delete `MoveBuildUnit_WithNoPlan_ThrowsOpenAPlanFirst` and rename `MoveBuildUnit_UnderAPlan_ChangesThePlan` to call `MoveBuildUnits`. Fail today: `MoveBuildUnits` doesn't exist.
- [x] T013 [A1] GREEN: in `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` remove `MoveBuildUnit` and add `MoveBuildUnits(IReadOnlyList<BuildUnitRef>, ItemId)`; implement it in `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs` (no plan → `MoveBuildUnitsChange`; plan → `MoveRefusalFor` on `ShownSystem`, then `SetPlanEntryChange` with one edit per `MovesNeeded`); in `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.Plans.cs` replace the fake's `MoveBuildUnit` with `MoveBuildUnits` (recorded as a write, plan or not); switch the callers to a list of one: `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs:107`, `src/Apps/VizArchitect.App.Cli/Commands/BuildUnitCommands.cs:277`, and their tests (`BuildUnitDialogViewModelTests.cs:177`, `BuildUnitCommandsTests.cs:147`, `SoftwareSystemCodeLookupTests.cs:60` stays on the domain method). T011–T012 pass.
  *Changed during implementation:* also registered `MoveBuildUnitsChange` in `ChangeSummaryCoverageTests` (every change class must set a summary); the fake records moves in `BuildUnitMoves` instead of `PlanWrites`, since a move no longer needs a plan.
- [x] T014 [A1] REFACTOR: remove the now unused `OpenAPlanFirstReason` use for moves and any dead helper; update `IOpenSystem` XML docs; re-run `dotnet test tests/Core/VizArchitect.Core.Tests`.

## Phase 4: A2 — Core gives a verdict per component for a drag (request 5.5, 5.6; D2)

**Goal:** `IOpenSystem.BuildUnitMoveTargetsFor(list)` returns a refused reason or none per
component, from the snapshot. **Test on its own:** Core unit tests.

- [x] T015 [A2] RED (unit): `OpenSystemApiTests.BuildUnitMoveTargetsFor_GivesAReasonOnlyWhereANameIsTaken` and `BuildUnitMoveTargetsFor_UnderAPlan_UsesThePlannedView` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`. Fail today: the method and `BuildUnitMoveTargetsDto` don't exist.
  *Changed during implementation:* written in `OpenSystemApiPlanTests.cs`, beside the move tests, to reuse its helpers.
- [x] T016 [A2] GREEN: add `src/Core/VizArchitect.Core.Api/BuildUnitMoveTargetsDto.cs`, `BuildUnitMoveTargetsFor` on `IOpenSystem.cs`, implemented in `OpenSystemApi.cs` from `snapshot.Shown` with `MovesNeeded` + `MoveRefusalFor` per component; add the fake's `BuildUnitMoveTargetsFor` (settable answer) in `tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.Plans.cs`. T015 passes.
- [x] T017 [A2] REFACTOR: tidy names and docs; re-run `OpenSystemApiTests` and `OpenSystemApiThreadingTests`.

## Phase 5: A3 — Core's Find for components only (request 7.1, 7.2; D3)

**Goal:** `FindRequest.Kinds` limits `Find` to the listed kinds. **Test on its own:** Core unit tests.

- [x] T018 [P] [A3] RED (unit): `ItemFinderTests.Find_WithKinds_KeepsOnlyThoseKinds` in `tests/Core/VizArchitect.Core.Tests/Finding/ItemFinderTests.cs`. Fails today: `ItemFinder.Find` takes no kinds.
- [x] T019 [P] [A3] RED (unit): `OpenSystemApiTests.Find_WithComponentKind_FindsOnlyComponents` in `OpenSystemApiTests.cs`. Fails today: `FindRequest` has no `Kinds`.
  *Changed during implementation:* written in `OpenSystemApiPlanTests.cs` to reuse its helpers.
- [x] T020 [A3] GREEN: add `Kinds` to `src/Core/VizArchitect.Core.Api/FindRequest.cs` (default null); filter in `src/Core/VizArchitect.Core/Finding/ItemFinder.cs`; pass it in `OpenSystemApi.Find`; honor `Kinds` in the fake's `Find` (`tests/Apps/VizArchitect.App.Fakes/FakeOpenSystem.cs:195`). T018–T019 pass.
- [x] T021 [A3] REFACTOR: keep the filter a separate small method in `ItemFinder`; re-run `ItemFinderTests` and `FindDialogViewModelTests` (Find without kinds is unchanged).

## Phase 6: A4 — Command-line move without a plan (request 2.4)

**Goal:** `build-unit move` works with or without `--plan`. **Test on its own:** CLI unit tests.

- [x] T022 [A4] RED (unit): `BuildUnitCommandsTests.Move_WithoutAPlan_MovesAndAnswers` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/BuildUnitCommandsTests.cs`. Fails today if the command or its help still requires a plan; if it passes at once with the A1 change, mark it a **guard test**.
  *Result:* passed as soon as it was written (A1 already removed the plan check), so it's a **guard test**.
- [x] T023 [A4] GREEN: in `src/Apps/VizArchitect.App.Cli/Text/CliText.cs` change `BuildUnitMoveCommand` to drop "in the plan given with --plan" and "Plan only."; make sure `BuildMove` in `BuildUnitCommands.cs` needs no plan. T022 passes.
- [x] T024 [A4] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.

## Phase 7: A5 — Edit dialog's component picker with or without a plan (request 2.5)

**Goal:** Edit build unit always shows the component picker, and OK moves through `MoveBuildUnits`.
**Test on its own:** desktop unit test plus one headless UI test.

- [x] T025 [P] [A5] RED (unit): `BuildUnitDialogViewModelTests.ForEdit_WithNoPlan_ShowsTheComponentPicker` and `Accept_WithNoPlanAndAnotherComponent_MovesIt` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/BuildUnitDialogViewModelTests.cs`. Fail today: `IsComponentShown` needs a plan.
- [x] T026 [P] [A5] RED (headless UI): `BuildUnitTests.EditDialog_WithNoPlan_ShowsComponentPicker` in `tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitTests.cs`. Fails today: the picker is hidden with no plan.
- [x] T027 [A5] GREEN: set `IsComponentShown = editedBuildUnit is not null` in `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs:45`. T025–T026 pass.
- [x] T028 [A5] REFACTOR: drop anything only used by the old plan check; re-run both test classes.

## Phase 8: A6 — Move to Component… and Ctrl+M (request 6, 6.1, 6.2, 7, 7.1, 7.2, 8)

**Goal:** a box-menu and selection-menu item, bound to Ctrl+M, opens a dialog laid out like Find
that lists components; OK moves the selected build units. **Test on its own:** desktop unit tests
plus headless UI tests, against the fake.

- [x] T029 [P] [A6] RED (unit): `MoveToComponentDialogViewModelTests.SearchText_AsksFindForComponentsOnly`, `SearchText_SelectsTheFirstResult`, `Accept_MovesTheBuildUnitsToThePickedComponent`, `Accept_Refused_ShowsTheReasonAndStaysOpen` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MoveToComponentDialogViewModelTests.cs` [NEW]. Fail today: the view model doesn't exist.
- [x] T030 [A6] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/MoveToComponentDialogViewModel.cs` (`RuleCheckedDialogViewModel`; `Find` with `Kinds = [ItemKind.Component]`, entire system; `FoundItemViewModel` rows; `Accept` calls `MoveBuildUnits`) and its text in `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`. T029 passes.
- [x] T031 [A6] REFACTOR: re-run `MoveToComponentDialogViewModelTests`.
- [x] T032 [P] [A6] RED (unit): `ComponentLevelViewModelTests.MoveToComponent_OwnAndVisitingBuildUnitsSelected_OpensTheDialogWithBoth`, `MoveToComponent_SelectionWithAPackage_IsOff`, `MoveToComponent_SelectedLinesAreIgnored`, `MoveToComponent_ReadOnly_IsOff`, `BoxMenu_BuildUnit_HasMoveToComponent` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`. Fail today: no `MoveToComponentCommand`.
- [x] T033 [P] [A6] RED (unit): `CodeLevelViewModelTests.BoxMenu_OtherBuildUnit_HasMoveToComponent` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`. Fails today: no such item.
- [x] T034 [A6] GREEN: in `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs` add `BuildUnitOf(box)` (virtual, null), `SelectedBuildUnits()`, `MoveToComponentCommand` (opens the dialog with `Activity`), `MoveToComponentMenuItem()`, and the item in `SelectionMenuItems`; override `BuildUnitOf` and add the menu item in `ComponentLevelViewModel.cs` (own box by `Id`, visiting by `Node` owner) and `CodeLevelViewModel.cs` (other build units' boxes); add `MapText.MoveToComponent` in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`. T032–T033 pass.
- [x] T035 [A6] REFACTOR: make `ComponentLevelViewModel`'s own-box lookups use `BuildUnitOf` where it reads the same; re-run both level test classes.
- [x] T036 [P] [A6] RED (headless UI): `BuildUnitMenuTests.MoveToComponent_PicksAComponent_MovesTheBuildUnit` and `KeyboardTests.CtrlM_OnASelectedBuildUnit_OpensMoveToComponent` in `tests/Apps/VizArchitect.App.Desktop.UiTests/`. Fail today: no menu item, window or key binding.
  *Changed during implementation:* the keyboard test is `CommandM_OnASelectedBuildUnit_OpensMoveToComponent` (the file names command-key tests that way), and `BuildUnitMenuTests.MoveToComponentDialog_TypeAndPressEnter_MovesTheBuildUnit` was added to cover the real window; the existing right-click menu test now expects Move to Component… before Remove.
- [x] T037 [A6] GREEN: add `src/Apps/VizArchitect.App.Desktop/Views/MoveToComponentDialog.axaml` + `.axaml.cs` (laid out like `FindDialog`, `RuleCheckedDialog`, error under the list, Enter and double-click pick); map it in `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs` `CreateDialogFor`; add `<KeyBinding Gesture="Ctrl+M" Command="{Binding Level.MoveToComponentCommand}" />` in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml` and `UseCommandKey(Key.M)` in `SystemMapView.axaml.cs`; show the shortcut on the menu item. T036 passes.
- [x] T038 [A6] REFACTOR: share the result row template with `FindDialog.axaml` if it's copied whole; re-run the two UI test classes.
  *Result:* nothing to share: Find's row also has open-in-tab menu items and a context line.

## Phase 9: A7 — Drag build units into another component (request 4, 5, 5.1–5.7, 8; D2)

**Goal:** on a component's level, dropping build units on the level's space or another component's
box moves them, with a highlight or not-allowed look while dragging. **Test on its own:** map
helper and view model unit tests, plus one headless UI test, against the fake.

- [x] T039 [P] [A7] RED (unit): `BuildUnitMoveDropTests` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/BuildUnitMoveDropTests.cs` [NEW]: `VisitingBuildUnitOnEmptySpace_TargetsViewedComponent`, `OwnBuildUnitIntoAnotherComponentsBox_TargetsThatComponent`, `NestedComponentBoxes_TargetsTheSmallest`, `OwnBuildUnitOnEmptySpace_IsNull`, `DraggedWithAPackage_IsNull`, `DroppedOnAnotherBuildUnit_IsNull`. Fail today: `BuildUnitMoveDrop` doesn't exist.
- [x] T040 [A7] GREEN: add `src/Apps/VizArchitect.App.Desktop/Map/BuildUnitMoveDrop.cs` (`TargetOf(dragged, point, placements, boxes, viewedComponentId)`). T039 passes.
- [x] T041 [A7] REFACTOR: share the "smallest box under the point" lookup with `CodeMoveDrop` if it repeats; re-run `BuildUnitMoveDropTests` and `CodeMoveDropTests`.
- [x] T042 [P] [A7] RED (unit): `ComponentLevelViewModelTests.StartBuildUnitDrag_ReadsTargets_MoveVerdictForGivesRefusedOrAllowed`, `MoveVerdictFor_BeforeTargetsArrive_IsUnknown`, `DropBuildUnits_MovesThemToTheComponent`, `DropBuildUnits_Refused_ShowsTheError`, `DropBuildUnits_ReadOnly_DoesNothing` in `ComponentLevelViewModelTests.cs`. Fail today: the members don't exist.
- [x] T043 [A7] GREEN: add `BuildUnitMoveVerdict` (enum) in `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitMoveVerdict.cs`; add `MovesBuildUnitsOnDrop` (virtual false in `MapLevelViewModel.cs`, true in `ComponentLevelViewModel.cs`), `StartBuildUnitDrag` (`MapActivity.RunAside` → `BuildUnitMoveTargetsFor`), `MoveVerdictFor`, `DropBuildUnits` (`WriteInBackground` → `MoveBuildUnits`, `ShowError` on refusal) in `ComponentLevelViewModel.cs`. T042 passes.
  *Changed during implementation:* `BuildUnitsOf(boxes)` went on `MapLevelViewModel` (shared with Move to Component…'s selection), `EndBuildUnitDrag` was added for a drag that ends without a move, and `MovesBuildUnitsOnDrop` wasn't needed: the canvas asks whether the level is a component's level.
- [x] T044 [A7] REFACTOR: drop the kept targets on `Changed` and on drag end; re-run `ComponentLevelViewModelTests`.
- [x] T045 [A7] RED (headless UI): `BuildUnitTests.DragVisitingBuildUnitOntoTheLevel_MovesItIntoTheViewedComponent` and `DragOntoARefusingComponent_ShowsNotAllowed` in `tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitTests.cs`. Fail today: a drop only repositions.
- [x] T046 [A7] GREEN: in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Dragging.cs` let build units inside a component's box drag freely (with the grouped packages), call `Level.StartBuildUnitDrag` past the threshold, track the target with `BuildUnitMoveDrop`, and on release call `Level.DropBuildUnits` (placing a drop on empty space with `PlaceNextNewAt`); draw the blue frame, blue outline or not-allowed look in `MapCanvas.cs` / `MapCanvas.Links.cs` using the existing looks. T045 passes.
- [x] T047 [A7] REFACTOR: keep the drop-look drawing in its own method; update the class summary in `MapCanvas.Dragging.cs`; re-run `BuildUnitTests`, `CodeMoveTests` and `PackageGroupTests` (UI).
  *Note:* the full suite shows four failing `TypeScriptLinksTests` in the TypeScript adapter's integration tests; they fail the same way without this change (checked with the change set aside), so they're unrelated.

## Phase 10: A8 — Remove a visiting build unit (request 9, 10, 10.1)

**Goal:** Remove and Delete work on another component's build unit shown on a component's level.
**Test on its own:** desktop unit tests plus one headless UI test. Doesn't depend on A1–A7.

- [x] T048 [P] [A8] RED (unit): `ComponentLevelViewModelTests.RemoveBuildUnit_VisitingBuildUnit_RemovesItFromItsOwnComponent` and `RemoveSelected_SeveralWithAVisitingBuildUnit_RemovesThemAll` in `ComponentLevelViewModelTests.cs`. Fail today: Remove is off for a visiting build unit and `RemoveRefOf` gives null.
- [x] T049 [P] [A8] RED (unit, guard test): `ComponentLevelViewModelTests.EditBuildUnit_VisitingBuildUnit_StaysOff`. Passes today; guards request 10.1.
- [x] T050 [P] [A8] RED (headless UI): `BuildUnitMenuTests.Remove_OnAVisitingBuildUnit_IsEnabledAndRemovesIt` in `tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitMenuTests.cs`. Fails today: Remove is grayed out.
- [x] T051 [A8] GREEN: in `ComponentLevelViewModel.cs` make `RemoveBuildUnit`, `CanRemoveSelected`, `CanRemoveSelectedItem` and `RemoveQuestionFor` use the selected box's `BuildUnitRef` (own or visiting), and `RemoveRefOf` return `PlanItemRef.ForBuildUnit(owner.ComponentId, owner.Id)` for a visiting build unit; keep Edit, Rename, Edit Code and Generate on own build units. T048–T050 pass.
- [x] T052 [A8] REFACTOR: if `BuildUnitOf` from A6 exists, use it here instead of a second lookup; re-run `ComponentLevelViewModelTests` and `BuildUnitMenuTests`.

## Final Phase: Polish

- [x] T053 [P] Update the domain docs from `request.md` → Domain changes: `docs/domain/map/build-unit.md`, `docs/domain/planning/plan-change.md`, `docs/domain/README.md`, `docs/domain/ontology.ttl`; and, for T005a's decision, `docs/domain/integration/integration.md` (hand-drawn links may join build units in different components), with the Integration rule in `docs/architecture/modules/VizArchitect.Core.md` ("two build units in the same component").
- [x] T054 [P] Apply `architecture/doc-changes.md`: `docs/architecture/modules/VizArchitect.Core.Api.md`, `VizArchitect.Core.md`, `docs/architecture/components/vizarchitect-app-desktop/conventions.md` and `components.md`, `docs/architecture/components/vizarchitect-app-cli/components.md`.
- [x] T055 [P] Update `docs/cli/commands.md`, `docs/cli/vizarchitect.1` and `docs/cli/answers-and-failures.md` (drop "Plan only" for `build-unit move`).
  *Result:* `answers-and-failures.md` had no move-only failure to drop; the other two changed.
- [x] T056 Search the repo for `MoveBuildUnit(` callers of `IOpenSystem`, `OpenAPlanFirst` uses left only by moves, and other dead code from the change; delete what's unused.
- [x] T057 Run the full suite: `dotnet test VizArchitect.sln`.
  *Result:* every project passes except four `TypeScriptLinksTests` in the TypeScript adapter's integration tests, which fail the same way with this change set aside (see T047).

## Dependencies (action completion order)

```text
A1 (Core move) ──┬─> A4 (CLI)
                 ├─> A5 (Edit dialog)
                 ├─> A6 (Move to Component…) <── A3 (Find kinds)
                 └─> A7 (Drag) <── A2 (verdicts)
A8 (Remove visiting) — independent; T052 reuses A6's BuildUnitOf if it's done
Polish after all
```

## Parallel examples

- **A1:** T002, T003, T004, T005 together (same test file for T002–T004: write them as one pass, or split by test class); T008 and T011–T012 in parallel with them.
- **A2 / A3:** run in parallel once A1 is green (different files: `OpenSystemApi` move-targets vs `ItemFinder`).
- **A4, A5, A8:** in parallel with each other after A1.
- **A6:** T029 and T032–T033 in parallel; T036 alongside.
- **A7:** T039 and T042 in parallel; T045 after T040 and T043.
- **Polish:** T053, T054, T055 in parallel.

## Implementation strategy

1. **First increment: A1 + A5.** Core moves with or without a plan, and the existing Edit dialog
   exposes it straight away. That alone fixes "moving isn't allowed outside a plan".
2. **A8:** Remove on a visiting build unit. Small and independent.
3. **A3 + A6:** Move to Component… and Ctrl+M, with multi-select.
4. **A2 + A7:** drag-to-move with its looks, the largest UI change.
5. **A4, then Polish.**

## Summary

| | |
|---|---|
| Total tasks | 57 |
| Per action | A1: 13, A2: 3, A3: 4, A4: 3, A5: 4, A6: 10, A7: 9, A8: 5; Setup 1, Polish 5 |
| Test on its own | A1–A3 Core unit tests; A4 CLI unit tests; A5–A8 desktop unit tests + headless UI tests against `FakeOpenSystem` |
| Suites missing **When to use** | None |

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking (planning):

- C2: added `BuildUnitMoveVerdict` (T043), the fake's `Find` kinds filter (T020) and the
  `SystemMapView` key binding (T037), which the design names but no task covered.
- C4: A4's test may pass as soon as A1 lands, so T022 says to mark it a guard test in that case.
- C5: added headless UI tests for the Edit dialog picker (T026) and for Remove on a visiting build
  unit (T050), since both change a dialog or menu item.

Changed while implementing (re-checked against all five checks):

- T005a–T005c added for the user's decision that hand-drawn links may cross components (traces
  to that decision, recorded in `request.md`); test-first, with an integration guard test (T005c)
  for the saved folder.
- T022 turned out to be a guard test.
- T036 gained a test of the real Move to Component window.
