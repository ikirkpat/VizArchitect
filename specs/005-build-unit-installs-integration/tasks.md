# Tasks: Connect two build units with a "package reference" integration

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

| Suite | Project(s) | Used here for (from its When to use) |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | New or changed logic in one class: the catalog, `SoftwareSystem` link rules, link changes, `SystemMapper`, `OpenSystemApi`, the level view models, `LinkingViewModel`, and the `Map/` classes `LinkGeometry` and `LinkGesture` |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | `JsonSystemFolderStore` writing and reading links (format 3, old formats) |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | One test per user action that changes what the map shows or a dialog: lines, hover icons, target looks, linking, cancelling, removing a link, the remove question |

Shared paths used below:

- Core: `src/Core/VizArchitect.Core/`; Api: `src/Core/VizArchitect.Core.Api/`; Common:
  `src/Core/VizArchitect.Domain.Common/`; App: `src/Apps/VizArchitect.App.Desktop/`.
- Core unit tests: `tests/Core/VizArchitect.Core.Tests/`; Core integration tests:
  `tests/Core/VizArchitect.Core.IntegrationTests/`; App unit tests:
  `tests/Apps/VizArchitect.App.Desktop.Tests/`; UI tests: `tests/Apps/VizArchitect.App.Desktop.UiTests/`.

Before writing code, invoke `mich-write-code` (AGENTS.md).

## Phase 1: Setup

- [ ] T001 Move `ItemKind` from `src/Core/VizArchitect.Core.Api/ItemKind.cs` to `src/Core/VizArchitect.Domain.Common/ItemKind.cs` (namespace `VizArchitect.Domain.Common`, same members and docs); fix `using`s in Core.Api (`ItemIdChange.cs`), Core (`ApiAdapters/SystemMapper.cs`), the app (`ViewModels/SystemLevelViewModel.cs`, `ViewModels/ComponentLevelViewModel.cs`, `ViewModels/SystemMapViewModel.cs`) and every test file that names it (system architecture: "`ItemKind` moves to Domain.Common")
- [ ] T002 Add `src/Core/VizArchitect.Domain.Common/IntegrationIcon.cs`: enum `IntegrationIcon { Package }`, documented ("which icon an integration point shows; the app draws it")
- [ ] T003 Run `dotnet test VizArchitect.sln`; every existing test passes (T001–T002 change no behavior)

## Phase 2: Foundational

None. Every shared piece is built in the first action that needs it (A1, A2).

## Phase 3: A1 — Built-in patterns and points, on every build unit (breakdown 1, 2)

**Goal:** Core has the fixed catalog, and `IOpenSystem.SourcePointsOn(ItemKind.BuildUnit)` returns
"package manager" and "source reference" with the package icon.
**Test on its own:** Core unit tests on the catalog and on `OpenSystemApi.SourcePointsOn`.

- [ ] T004 [P] [A1] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Systems/Integrations/IntegrationCatalogTests.cs` → `BuiltIn_SourcePointsOnBuildUnits_ArePackageManagerAndSourceReference` (IDs `package-manager`, `source-reference`; names; `IntegrationIcon.Package`; automatic; block loops). Fails today: `IntegrationCatalog` doesn't exist.
- [ ] T005 [P] [A1] RED: unit suite, same file → `BuiltIn_PackageReference_PairsPackageManagerToPackageAndSourceReferenceToSourceCode` (pattern `package-reference`, name "package reference", blocks loops; target points `package`, `source-code`, on build units, automatic). Fails today: no catalog.
- [ ] T006 [P] [A1] RED: unit suite, same file → `SourcePointsOn_Component_IsEmpty`. Fails today: no catalog.
- [ ] T007 [A1] GREEN: add `src/Core/VizArchitect.Core/Systems/Integrations/` with `SourceIntegrationPoint.cs` (Id, Name, Icon, ItemKinds, IsAutomatic, DoesBlockLoops), `TargetIntegrationPoint.cs` (Id, Name, Icon, ItemKinds, IsAutomatic), `IntegrationPair.cs` (SourcePointId, TargetPointId), `IntegrationPattern.cs` (Id, Name, Pairs, DoesBlockLoops), and `IntegrationCatalog.cs` with `BuiltIn`, `SourcePointsOn(ItemKind)`, `SourcePoint(id)`, `TargetPoint(id)`, `Pattern(id)`, `PairsFrom(sourcePointId)` (returns pattern + pair); IDs as named constants; immutable, sealed, named factories per the Core module doc
- [ ] T008 [A1] REFACTOR: tidy `Systems/Integrations/` (docs on public members, no magic strings); re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T009 [A1] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs` → `SourcePointsOn_BuildUnit_ReturnsTheBuiltInSourcePointsAsDtos`. Fails today: `IOpenSystem.SourcePointsOn` doesn't exist.
- [ ] T010 [A1] GREEN: add `src/Core/VizArchitect.Core.Api/SourcePointDto.cs` (`readonly record struct` Id, Name, Icon); add `SourcePointsOn(ItemKind kind)` to `IOpenSystem.cs` (documented); implement in `ApiAdapters/OpenSystemApi.cs` through a new `SystemMapper.ToDto(SourceIntegrationPoint)`; add `SourcePointsOn` to `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs` returning the two built-in points (settable list)
- [ ] T011 [A1] REFACTOR: re-run `dotnet test VizArchitect.sln`

## Phase 4: A2 — See links (breakdown 8)

**Goal:** links in the open system appear as labeled arrow lines between boxes on a component's
level, following dragged boxes.
**Test on its own:** a fake `SystemDto` with integrations; view model and UI tests show lines.

- [ ] T012 [P] [A2] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs` → `Restore_WithIntegrations_KeepsThemInIntegrations` (two build units, one `package-manager → package` link through `package-reference`). Fails today: `Integration`, `BuildUnitRef` and `SoftwareSystem.Integrations` don't exist.
- [ ] T013 [A2] GREEN: add `src/Core/VizArchitect.Core/Systems/BuildUnitRef.cs` and `Systems/Integration.cs` (immutable: Source, SourcePointId, Target, TargetPointId, PatternId); add `Integrations` and an internal add-without-rules path used only until A5 to `SoftwareSystem.cs`; add an `integrations` parameter to `SoftwareSystem.Restore` (existing callers pass an empty list)
- [ ] T014 [P] [A2] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs` → `ToDto_MapsIntegrationsWithTheirPatternName`. Fails today: `SystemDto.Integrations` doesn't exist.
- [ ] T015 [A2] GREEN: add `src/Core/VizArchitect.Core.Api/IntegrationRef.cs` (`readonly record struct`, seven IDs) and `IntegrationDto.cs` (`sealed record` Link, PatternName); add `Integrations` to `SystemDto.cs`; map them in `ApiAdapters/SystemMapper.ToDto` with the pattern name from `IntegrationCatalog.BuiltIn`; update `FakeOpenSystem` and every `new SystemDto(...)` in app tests
- [ ] T016 [A2] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [ ] T017 [P] [A2] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs` → `Reload_MakesALinePerLinkInTheComponent` (key, source key, target key, label "package reference"; links of other components left out). Fails today: `MapLevelViewModel.Lines` doesn't exist.
- [ ] T018 [P] [A2] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGeometryTests.cs` → `LineEnds_StartAndEndOnTheBoxEdgesFacingEachOther`, `ArrowHead_PointsAtTheEnd`, `LineEnds_TwoLinksBetweenTheSameBoxes_AreOffsetSideways`, `LabelSpot_IsTheMiddleOfTheLine`. Fails today: `LinkGeometry` doesn't exist.
- [ ] T019 [A2] GREEN: add `ViewModels/MapLineViewModel.cs` (Link, SourceKey, TargetKey, Label, Key); add `Lines` to `ViewModels/MapLevelViewModel.cs` (rebuilt in `ReplaceBoxes`' callers); build lines in `ComponentLevelViewModel.Reload` from `Current.Integrations` where the source component is `ComponentId`
- [ ] T020 [A2] GREEN: add `Map/LinkGeometry.cs` (static: `LineEnds`, `ArrowHead`, `LabelSpot`, with an index for side-by-side offsets)
- [ ] T021 [A2] GREEN: in `Map/MapCanvas.cs`, watch `Level.Lines`; draw each line under the boxes with `LinkGeometry`, an arrowhead and its label; expose `DrawnLines` (key → line ends, map units) for UI tests
- [ ] T022 [A2] REFACTOR: keep `MapCanvas.Render` short (extract `DrawLines`, `DrawLine`); re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T023 [A2] RED: headless UI suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/LinkTests.cs` → `ComponentLevel_WithALink_DrawsALineFromSourceToTargetThatFollowsADraggedBox`. Fails today: no lines are drawn (`DrawnLines` is empty).
- [ ] T024 [A2] GREEN: fix whatever the UI test shows is missing in `MapCanvas` or `SystemMapView.axaml`
- [ ] T025 [A2] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 5: A3 — Start a link from a hover icon (breakdown 3)

**Goal:** hovering a build unit shows its two source point icons with name tooltips; pressing one
selects the build unit and starts an arrow in drag or click mode; scrolling still zooms.
**Test on its own:** `LinkTargetsFor` returns the pairs and a valid verdict for every other build
unit (refusals come in A4); view model, gesture and UI tests.

- [ ] T026 [P] [A3] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_PackageManager_GivesThePackagePairForEveryOtherBuildUnitInTheComponent` (source left out; other components left out). Fails today: `LinkTargetsFor` doesn't exist.
- [ ] T027 [P] [A3] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_UnknownBuildUnitOrPoint_Throws`. Fails today: no method.
- [ ] T028 [A3] GREEN: add `Systems/LinkTargets.cs` (Pairs, Verdicts by build unit ID: pair or reason) and `SoftwareSystem.LinkTargetsFor(BuildUnitRef, ItemId sourcePointId)` using `IntegrationCatalog.BuiltIn.PairsFrom`
- [ ] T029 [A3] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T030 [A3] RED: unit suite, `OpenSystemApiTests.cs` → `LinkTargetsFor_ReturnsPairsAndATargetPerBuildUnit`. Fails today: `IOpenSystem.LinkTargetsFor` doesn't exist.
- [ ] T031 [A3] GREEN: add `Api/LinkPairDto.cs`, `LinkTargetDto.cs`, `LinkTargetsDto.cs` (per `architecture/vizarchitect-app-desktop/api-contract.md`); add `LinkTargetsFor` to `IOpenSystem.cs` (documented, with exceptions); implement in `OpenSystemApi` with `SystemMapper.ToDto(LinkTargets)`; add a scriptable `LinkTargetsFor` to `FakeOpenSystem`
- [ ] T032 [A3] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [ ] T033 [P] [A3] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGestureTests.cs` → `PressOnIconThenMovePastThreshold_IsDragMode_ReleaseActivates`, `PressOnIconThenReleaseWithoutMoving_IsClickMode_NextPressAndReleaseActivates`, `ClickMode_PressOnEmptyThenDragPastThreshold_Pans`. Fails today: `LinkGesture` doesn't exist.
- [ ] T034 [P] [A3] RED: unit suite, `LinkGeometryTests.cs` → `IconSpots_SitSideBySideBesideTheBox`, `IconAt_FindsTheIconUnderThePoint`. Fails today: no such methods.
- [ ] T035 [P] [A3] RED: unit suite, `ComponentLevelViewModelTests.cs` → `SourcePointsOf_ABuildUnit_IsTheBuiltInSourcePoints` and `StartLinking_SelectsTheSourceAndHoldsItsLinkTargets`. Fails today: no linking members.
- [ ] T036 [A3] GREEN: add `Map/LinkGesture.cs` (press/move/release → None, Activate, Pan; Drag or Click mode; uses `MapCanvas`'s drag threshold, moved to a shared constant)
- [ ] T037 [A3] GREEN: add `LinkGeometry.IconSpots(box, count)` and `IconAt(...)`
- [ ] T038 [A3] GREEN: add `ViewModels/LinkingViewModel.cs` (Source, SourcePoint, Targets, `VerdictFor(box)`); add `Linking`, virtual `SourcePointsOf`, virtual `StartLinking`, `CancelLinking` to `MapLevelViewModel.cs` (System level keeps the empty defaults); override in `ComponentLevelViewModel.cs` with `IOpenSystem.SourcePointsOn(ItemKind.BuildUnit)` and `LinkTargetsFor`
- [ ] T039 [A3] GREEN: add `Map/IntegrationIcons.cs` (draws `IntegrationIcon.Package`); in `MapCanvas.cs` track the hovered box (kept while the pointer is on its icons), draw its icons, set `ToolTip.Tip` to the hovered icon's name, start linking on an icon press through `LinkGesture`, draw the arrow from the source to the pointer, and keep wheel zoom; expose `ShownIcons`, `IsLinking` and `ArrowEnd` for UI tests
- [ ] T040 [A3] REFACTOR: split `MapCanvas` pointer handling into small methods per gesture result; re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T041 [A3] RED: headless UI suite, `LinkTests.cs` → `HoverBuildUnit_ShowsTwoIconsWithNames_PressingOneSelectsItAndStartsAnArrow`. Fails today: no icons are shown.
- [ ] T042 [A3] GREEN: fix what the UI test shows is missing
- [ ] T043 [A3] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 6: A4 — Find a target (breakdown 4)

**Goal:** while linking, a valid build unit shows the target look and its paired target point
icon; a refused one shows the not-allowed look and Core's reason; the source shows nothing.
**Test on its own:** `LinkTargetsFor` refusals in Core; canvas looks from a scripted fake.

- [ ] T044 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetAlreadyLinkedByThisPair_IsRefusedAsAlreadyLinked`. Fails today: every other build unit gets a pair.
- [ ] T045 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetLinkedByTheOtherPair_IsStillATarget`. **Guard test** after T044's GREEN; written now it passes, since A3 allows everything.
- [ ] T046 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetThatLeadsBackToTheSourceThroughThePattern_IsRefusedAsALoop` (A→B; checking B→A, and A→B→C; checking C→A, mixing both pairs). Fails today: no loop check.
- [ ] T047 [A4] GREEN: in `SoftwareSystem`, add the private checks `IsLinkedByPair` and `WouldMakeALoop` (follow links of the same pattern from the target; applies when the source point or the pattern blocks loops) and use them in `LinkTargetsFor`; messages as constants `AlreadyLinkedReason` ("Already linked.") and `LoopReason` ("This would make a loop.")
- [ ] T048 [A4] REFACTOR: keep the walk in one small method; re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T049 [P] [A4] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/LinkingViewModelTests.cs` → `VerdictFor_ReturnsThePairOrTheReason_AndNullForTheSource`. Fails today: `VerdictFor` returns nothing useful (stub from T038) or doesn't handle the source.
- [ ] T050 [A4] GREEN: finish `LinkingViewModel.VerdictFor`
- [ ] T051 [A4] GREEN: in `MapCanvas`, while linking, draw the box under the pointer with the target look (new brush, distinct from the selection orange) plus the pair's target point icon where the arrow lands, or the not-allowed look (another brush) plus the reason text near the pointer; expose `LookOf(boxKey)` for UI tests
- [ ] T052 [A4] REFACTOR: brushes as named constants beside `SelectedBorder`; re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T053 [A4] RED: headless UI suite, `LinkTests.cs` → `WhileLinking_ValidBuildUnitShowsTargetLook_RefusedOneShowsNotAllowedWithReason`. Fails today: no looks are drawn.
- [ ] T054 [A4] GREEN: fix what the UI test shows is missing
- [ ] T055 [A4] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 7: A5 — Make a link to an existing build unit (breakdown 5)

**Goal:** activating over a valid target makes the link (unsaved work); over a refused target
cancels; over the source does nothing.
**Test on its own:** Core rules and change; view model with the fake; one UI test.

- [ ] T056 [P] [A5] RED: unit suite, `SoftwareSystemTests.cs` → `AddIntegration_ValidLink_IsAdded`. Fails today: `AddIntegration` doesn't exist.
- [ ] T057 [P] [A5] RED: unit suite, `SoftwareSystemTests.cs` → `AddIntegration_BreaksARule_ThrowsAndChangesNothing` (theory: missing build unit, same build unit, different components, pair not in pattern, point not on build units, already linked, loop). Fails today: no method.
- [ ] T058 [A5] GREEN: add `SoftwareSystem.AddIntegration(Integration)` running the same checks as `LinkTargetsFor` (shared private methods); make `Restore` add links through it and remove the T013 add-without-rules path
- [ ] T059 [A5] REFACTOR: one `RequireLinkIsAllowed` used by both; re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T060 [P] [A5] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/Changes/IntegrationChangeTests.cs` → `AddIntegrationChange_AddsTheLinkAndWritesTheSourceBuildUnitFile`. Fails today: no change class.
- [ ] T061 [P] [A5] RED: unit suite, `OpenSystemApiTests.cs` → `AddIntegration_AppliesAPendingChangeAndRaisesChanged`. Fails today: `IOpenSystem.AddIntegration` doesn't exist.
- [ ] T062 [A5] GREEN: add `Editing/Changes/AddIntegrationChange.cs` (`FilesToWrite` = `ItemRef.ForBuildUnit(source)`); add `AddIntegration(IntegrationRef)` to `IOpenSystem.cs` (documented exceptions) and `OpenSystemApi` (`SystemMapper.ToDomain(IntegrationRef)`); add a recording `AddIntegration` to `FakeOpenSystem` that adds to `Current.Integrations`
- [ ] T063 [A5] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [ ] T064 [P] [A5] RED: unit suite, `ComponentLevelViewModelTests.cs` → `FinishLinkingOn_ValidTarget_AddsTheLinkAndEndsLinking`, `FinishLinkingOn_RefusedTarget_CancelsWithoutAdding`, `FinishLinkingOn_TheSource_KeepsLinking`, `FinishLinkingOn_CoreRefuses_ShowsTheErrorAndEndsLinking`. Fails today: no `FinishLinkingOn`.
- [ ] T065 [A5] GREEN: add virtual `FinishLinkingOn(box)` to `MapLevelViewModel` and override in `ComponentLevelViewModel` (catch `DomainRuleException` → `IDialogService.ShowError`); in `MapCanvas`, on a `LinkGesture` activation over a box call it
- [ ] T066 [A5] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T067 [A5] RED: headless UI suite, `LinkTests.cs` → `DragFromIconToAnotherBuildUnit_DrawsTheLinkAndMarksUnsavedWork` and `ClickIconThenClickAnotherBuildUnit_DrawsTheLink`. Fails today: activation doesn't reach the view model from the window.
- [ ] T068 [A5] GREEN: fix what the UI tests show is missing
- [ ] T069 [A5] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 8: A6 — Make a link to a new build unit (breakdown 6)

**Goal:** activating over empty space opens "Add build unit" with the box at that spot; OK adds the
build unit and the link; Cancel makes neither.
**Test on its own:** view model with a scripted dialog; one UI test.

- [ ] T070 [P] [A6] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/BuildUnitDialogViewModelTests.cs` → `Confirm_ForAdd_SetsAddedId`. Fails today: `AddedId` doesn't exist.
- [ ] T071 [P] [A6] RED: unit suite, `ComponentLevelViewModelTests.cs` → `FinishLinkingInEmptySpace_Ok_AddsTheBuildUnitAndLinksItThroughTheFirstPair` and `FinishLinkingInEmptySpace_Cancel_AddsNothingAndEndsLinking`. Fails today: no method.
- [ ] T072 [A6] GREEN: add `AddedId` to `ViewModels/BuildUnitDialogViewModel.cs` (set in `Accept` on add); add virtual `FinishLinkingInEmptySpace()` to `MapLevelViewModel` and override in `ComponentLevelViewModel` (end linking state, show the dialog, then `AddIntegration` with `Linking.Targets.Pairs[0]`); in `MapCanvas`, on an activation over empty space call `Placements.PlaceNextNewAt(point)` then it
- [ ] T073 [A6] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T074 [A6] RED: headless UI suite, `LinkTests.cs` → `DragFromIconToEmptySpace_AddBuildUnitOk_AddsTheBoxThereAndLinksIt` and `..._Cancel_AddsNothing`. Fails today: activation over empty space isn't wired to the window.
- [ ] T075 [A6] GREEN: fix what the UI tests show is missing
- [ ] T076 [A6] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 9: A7 — Cancel linking (breakdown 7)

**Goal:** Escape, right-click, losing focus, window deactivation and any `Changed` end linking with
nothing made; the source stays selected; Delete and Backspace do nothing while linking.
**Test on its own:** view model and UI tests.

- [ ] T077 [P] [A7] RED: unit suite, `ComponentLevelViewModelTests.cs` → `CancelLinking_EndsLinkingAndKeepsTheSourceSelected`, `OpenSystemChanged_WhileLinking_EndsLinking`, `RemoveSelected_WhileLinking_CannotExecute`. Fails today: `Reload` doesn't end linking and `RemoveSelectedCommand` ignores it.
- [ ] T078 [A7] GREEN: in `MapLevelViewModel`, end linking on `Changed` before `Reload`, and add `Linking is null` to the remove command's `CanExecute` (notify on change); in `MapCanvas`, call `Level.CancelLinking` on Escape (`OnKeyDown`), on a right-click while linking (no menu), on `LostFocus`, and on the top level's `Deactivated`
- [ ] T079 [A7] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T080 [A7] RED: headless UI suite, `LinkTests.cs` → `WhileLinking_EscapeOrRightClick_RemovesTheArrowAndMakesNothing`. Fails today: Escape and right-click aren't handled while linking.
- [ ] T081 [A7] GREEN: fix what the UI test shows is missing
- [ ] T082 [A7] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 10: A8 — Select and remove a link (breakdown 9)

**Goal:** clicking near a line selects it (clearing the box); Delete, Backspace or the line menu's
Remove takes it away with no question.
**Test on its own:** Core change; view model; one UI test.

- [ ] T083 [P] [A8] RED: unit suite, `SoftwareSystemTests.cs` → `RemoveIntegration_RemovesIt` and `RemoveIntegration_NoSuchLink_Throws`. Fails today: no method.
- [ ] T084 [P] [A8] RED: unit suite, `IntegrationChangeTests.cs` → `RemoveIntegrationChange_RemovesTheLinkAndWritesTheSourceBuildUnitFile`. Fails today: no change class.
- [ ] T085 [P] [A8] RED: unit suite, `OpenSystemApiTests.cs` → `RemoveIntegration_AppliesAPendingChange`. Fails today: no Api member.
- [ ] T086 [A8] GREEN: add `SoftwareSystem.RemoveIntegration`, `Editing/Changes/RemoveIntegrationChange.cs`, `IOpenSystem.RemoveIntegration` (documented), `OpenSystemApi.RemoveIntegration`, and a recording `RemoveIntegration` in `FakeOpenSystem`
- [ ] T087 [A8] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [ ] T088 [P] [A8] RED: unit suite, `ComponentLevelViewModelTests.cs` → `SelectedLine_ClearsSelectedBox_AndTheOtherWayRound`, `RemoveSelected_WithALineSelected_RemovesItWithoutAsking`, `LineMenu_Remove_RemovesTheLine`. Fails today: no `SelectedLine` or line menu.
- [ ] T089 [P] [A8] RED: unit suite, `LinkGeometryTests.cs` → `IsNearLine_WithinTolerance_IsTrue_FartherIsFalse`. Fails today: no method.
- [ ] T090 [A8] GREEN: add `SelectedLine` and `LineMenuItems` to `MapLevelViewModel` (mutually exclusive with `SelectedBox`); add `RemoveIntegrationCommand` and route `RemoveSelectedCommand` to it for a line in `ComponentLevelViewModel`; add `MapText.RemoveIntegration` ("Remove")
- [ ] T091 [A8] GREEN: add `LinkGeometry.IsNearLine`; in `MapCanvas`, select a line on a click near it, draw a selected line with the selection look, and open a new `LineMenu` property on a right-click near it; in `Views/SystemMapView.axaml` add `<ContextMenu x:Name="LineMenu">` bound to `Level.LineMenuItems`, and `LineMenuName` in `SystemMapView.axaml.cs`
- [ ] T092 [A8] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T093 [A8] RED: headless UI suite, `LinkTests.cs` → `ClickALineThenDelete_RemovesItWithoutAQuestion` and `RightClickALine_Remove_RemovesIt`. Fails today: lines can't be selected from the window.
- [ ] T094 [A8] GREEN: fix what the UI tests show is missing
- [ ] T095 [A8] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 11: A9 — Links when build units change (breakdown 11)

**Goal:** removing a build unit or component removes its links (and the question lists them by
pattern); an ID change keeps them; the right files are rewritten.
**Test on its own:** Core rules and changes; view model; one UI test.

- [ ] T096 [P] [A9] RED: unit suite, `SoftwareSystemTests.cs` → `RemoveBuildUnit_RemovesLinksBothWays`, `RemoveComponent_RemovesItsLinks`, `EditBuildUnit_NewId_RePointsLinks`, `EditComponent_NewId_RePointsLinks`. Fails today: links are left pointing at missing or old IDs.
- [ ] T097 [A9] GREEN: update `SoftwareSystem.RemoveBuildUnit`, `RemoveComponent`, `EditBuildUnit`, `EditComponent` to drop or re-point links; add `SourcesLinkingTo(BuildUnitRef)`
- [ ] T098 [A9] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T099 [P] [A9] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/Changes/BuildUnitChangeTests.cs` → `RemoveBuildUnitChange_WritesTheFilesOfBuildUnitsThatLinkedToIt` and `EditBuildUnitChange_NewId_WritesTheFilesOfBuildUnitsThatLinkedToIt`; `ComponentChangeTests.cs` → `RemoveComponentChange_WritesOutsideSourcesThatLinkedIn` (a guard test while links can't cross components: written as a guard, it passes with no outside sources). Fails today (first two): only the build unit's own files are listed.
- [ ] T100 [A9] GREEN: in `RemoveBuildUnitChange`, `EditBuildUnitChange`, `RemoveComponentChange`, `EditComponentChange`, add `SourcesLinkingTo` files to `FilesToWrite` in `ApplyTo` (worked out before the domain change)
- [ ] T101 [A9] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T102 [P] [A9] RED: unit suite, `ComponentLevelViewModelTests.cs` → `RemoveBuildUnit_WithLinks_AsksWithTheLinksListedByPattern` and `RemoveBuildUnit_WithoutLinks_AsksTheUsualQuestion` (guard test). Fails today (first): the question doesn't mention links.
- [ ] T103 [A9] GREEN: add `DialogText.RemoveBuildUnitWithLinksQuestionFormat` (`Remove "{0}"? Its integrations will be removed too.`) and `LinkCountLineFormat` (`{0}: {1}`); build the question in `ComponentLevelViewModel.RemoveBuildUnit` from `Current.Integrations` touching it, grouped by `PatternName`
- [ ] T104 [A9] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [ ] T105 [A9] RED: headless UI suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitMenuTests.cs` → `Remove_BuildUnitWithLinks_QuestionListsThemByPattern_ConfirmRemovesTheLines`. Fails today: the question has no link lines.
- [ ] T106 [A9] GREEN: fix what the UI test shows is missing
- [ ] T107 [A9] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 12: A10 — Save and open links (breakdown 10, 12)

**Goal:** links are written into their source build unit's file at save and come back on open;
format 3; versions 1 and 2 still open; bad link data is refused with a clear message.
**Test on its own:** integration tests against real temp folders. No UI test: saving and opening
don't change what the map shows beyond the A2 lines (headless UI When to use).

- [ ] T108 [P] [A10] RED: integration suite, `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` → `SaveThenLoad_KeepsLinksInTheSourceBuildUnitFile` (also checks the JSON has `integrations` with `sourcePoint`, `targetComponentId`, `targetBuildUnitId`, `targetPoint`, `pattern`, and `system.json` has `formatVersion` 3). Fails today: links aren't written.
- [ ] T109 [P] [A10] RED: integration suite, same file → `Load_Version2FolderWithNoIntegrations_Opens` (guard test: passes today) and `Load_LinkWithBadId_ThrowsNamingTheFile`, `Load_LinkToAnUnknownPoint_ThrowsSystemFolderException`. Fails today (last two): links aren't read.
- [ ] T110 [A10] GREEN: add `Storage/IntegrationFileDocument.cs`; add `Integrations` (nullable) to `BuildUnitFileDocument.cs`; in `JsonSystemFolderStore.cs` set `FormatVersion = 3`, write each build unit's outgoing links in `SerializeBuildUnit` (from `system.Integrations`), read them in `LoadBuildUnit` (IDs through `ParseId`), and pass all links to `SoftwareSystem.Restore`
- [ ] T111 [A10] REFACTOR: keep `Load` short (extract `LoadIntegrations`); re-run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`
- [ ] T112 [A10] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs` → `Save_AfterAddIntegration_WritesOnlyTheSourceBuildUnitFile`. **Guard test**: passes after A5's change and `OpenSystem.Save`'s existing merge.
- [ ] T113 [A10] REFACTOR: re-run `dotnet test VizArchitect.sln`

## Phase 13: Polish

- [ ] T114 Apply every change in `architecture/doc-changes.md` to `docs/architecture/` (`services.md`, `external-dependencies.md`, the three module docs, the desktop `conventions.md` and `components.md`)
- [ ] T115 Apply the domain changes in `request.md` (**Domain changes**): run `/mich-docs-init-domain-concept` for Integration Pattern, Source Integration Point, Target Integration Point and Integration (area `Integration`), then update `docs/domain/map/build-unit.md`, `docs/domain/map/actual-state.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl` as listed
- [ ] T116 Review the change set against `docs/conventions/` (no magic strings, every user text in `MapText` / `DialogText`, docs on public members, no dead code); remove anything unused
- [ ] T117 Run `dotnet test VizArchitect.sln`; every test passes
- [ ] T118 Run the app (`/run`) and check by hand: hover icons and tooltips, drag and click linking, target and not-allowed looks, linking to a new build unit, Escape, pan and zoom while linking, removing a line, the remove question, then save, reopen and see the links

## Dependencies

```text
Setup (T001–T003)
  └─ A1 Catalog
       └─ A2 See links (Integration, SystemDto.Integrations, lines)
            └─ A3 Start linking (LinkTargetsFor, icons, gesture)
                 └─ A4 Find a target (refusals, looks)
                      └─ A5 Link existing (AddIntegration)
                           ├─ A6 Link new build unit
                           ├─ A7 Cancel linking
                           ├─ A8 Remove a link
                           ├─ A9 Build unit changes
                           └─ A10 Save and open
                                └─ Polish
```

A6–A10 depend only on A5 and can be done in any order (A10 is last because T112 guards A5's
change through save).

## Parallel examples

| Action | Can run together |
|---|---|
| A1 | T004, T005, T006 |
| A2 | T012 and T014 (Core); T017 and T018 (app) |
| A3 | T026, T027; then T033, T034, T035 |
| A4 | T044, T045, T046; T049 |
| A5 | T056, T057; T060, T061; T064 |
| A6 | T070, T071 |
| A7 | T077 |
| A8 | T083, T084, T085; T088, T089 |
| A9 | T096; T099; T102 |
| A10 | T108, T109 |

## Implementation strategy

1. **First increment: A1 + A2.** Core knows the built-in catalog, and links in `Current` show as
   lines. That proves the domain, Api and drawing ends with no interaction yet.
2. **A3 to A5:** the main path, start a link, see the targets, make the link. After A5 the feature
   is usable end to end, but unsaved.
3. **A10 next if you want it on disk early,** then A6, A7, A8 and A9 in any order.
4. **Polish** last: docs, domain docs, full suite, a hand check in the app.

## Report

- **Total tasks:** 118.
- **Per action:** Setup 3, A1 8, A2 14, A3 18, A4 12, A5 14, A6 7, A7 6, A8 13, A9 12, A10 6, Polish 5.
- **Parallel opportunities:** most RED tasks in each action, listed above; A6–A10 after A5.
- **How each action is tested on its own:** in each phase's "Test on its own" line.
- **Suggested first increment:** A1 + A2.
- **Suites with a missing or `TBD` When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**
- C2: added T002 (`IntegrationIcon`), T039 (`IntegrationIcons`), and T091 (`LineMenu` in
  `SystemMapView`), which were in the class diagram but had no task.
- C4: marked T045, T099's component guard, T102's no-links case, T109's version-2 case and T112 as
  guard tests, since they pass when written.
- C5: added the A9 UI test (T105), since the remove question is a dialog change, and noted why A10
  has no UI test.
