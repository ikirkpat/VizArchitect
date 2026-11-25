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

- [x] T001 Move `ItemKind` from `src/Core/VizArchitect.Core.Api/ItemKind.cs` to `src/Core/VizArchitect.Domain.Common/ItemKind.cs` (namespace `VizArchitect.Domain.Common`, same members and docs); fix `using`s in Core.Api (`ItemIdChange.cs`), Core (`ApiAdapters/SystemMapper.cs`), the app (`ViewModels/SystemLevelViewModel.cs`, `ViewModels/ComponentLevelViewModel.cs`, `ViewModels/SystemMapViewModel.cs`) and every test file that names it (system architecture: "`ItemKind` moves to Domain.Common")
- [x] T002 Add `src/Core/VizArchitect.Domain.Common/IntegrationIcon.cs`: enum `IntegrationIcon { Package }`, documented ("which icon an integration point shows; the app draws it")
- [x] T003 Run `dotnet test VizArchitect.sln`; every existing test passes (T001–T002 change no behavior)

## Phase 2: Foundational

None. Every shared piece is built in the first action that needs it (A1, A2).

## Phase 3: A1 — Built-in patterns and points, on every build unit (breakdown 1, 2)

**Goal:** Core has the fixed catalog, and `IOpenSystem.SourcePointsOn(ItemKind.BuildUnit)` returns
"package manager" and "source reference" with the package icon.
**Test on its own:** Core unit tests on the catalog and on `OpenSystemApi.SourcePointsOn`.

- [x] T004 [P] [A1] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Systems/Integrations/IntegrationCatalogTests.cs` → `BuiltIn_SourcePointsOnBuildUnits_ArePackageManagerAndSourceReference` (IDs `package-manager`, `source-reference`; names; `IntegrationIcon.Package`; automatic; block loops). Fails today: `IntegrationCatalog` doesn't exist.
- [x] T005 [P] [A1] RED: unit suite, same file → `BuiltIn_PackageReference_PairsPackageManagerToPackageAndSourceReferenceToSourceCode` (pattern `package-reference`, name "package reference", blocks loops; target points `package`, `source-code`, on build units, automatic). Fails today: no catalog.
- [x] T006 [P] [A1] RED: unit suite, same file → `SourcePointsOn_Component_IsEmpty`. Fails today: no catalog.
- [x] T007 [A1] GREEN: add `src/Core/VizArchitect.Core/Systems/Integrations/` with `SourceIntegrationPoint.cs` (Id, Name, Icon, ItemKinds, IsAutomatic, DoesBlockLoops), `TargetIntegrationPoint.cs` (Id, Name, Icon, ItemKinds, IsAutomatic), `IntegrationPair.cs` (SourcePointId, TargetPointId), `IntegrationPattern.cs` (Id, Name, Pairs, DoesBlockLoops), and `IntegrationCatalog.cs` with `BuiltIn`, `SourcePointsOn(ItemKind)`, `SourcePoint(id)`, `TargetPoint(id)`, `Pattern(id)`, `PairsFrom(sourcePointId)` (returns pattern + pair); IDs as named constants; immutable, sealed, named factories per the Core module doc
- [x] T008 [A1] REFACTOR: tidy `Systems/Integrations/` (docs on public members, no magic strings); re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T009 [A1] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs` → `SourcePointsOn_BuildUnit_ReturnsTheBuiltInSourcePointsAsDtos`. Fails today: `IOpenSystem.SourcePointsOn` doesn't exist.
- [x] T010 [A1] GREEN: add `src/Core/VizArchitect.Core.Api/SourcePointDto.cs` (`readonly record struct` Id, Name, Icon); add `SourcePointsOn(ItemKind kind)` to `IOpenSystem.cs` (documented); implement in `ApiAdapters/OpenSystemApi.cs` through a new `SystemMapper.ToDto(SourceIntegrationPoint)`; add `SourcePointsOn` to `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs` returning the two built-in points (settable list)
- [x] T011 [A1] REFACTOR: re-run `dotnet test VizArchitect.sln`

## Phase 4: A2 — See links (breakdown 8)

**Goal:** links in the open system appear as labeled arrow lines between boxes on a component's
level, following dragged boxes.
**Test on its own:** a fake `SystemDto` with integrations; view model and UI tests show lines.

- [x] T012 [P] [A2] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs` → `Restore_WithIntegrations_KeepsThemInIntegrations` (two build units, one `package-manager → package` link through `package-reference`). Fails today: `Integration`, `BuildUnitRef` and `SoftwareSystem.Integrations` don't exist.
  - *Changed while building:* link tests on `SoftwareSystem` go in a new
    `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemIntegrationTests.cs`, since
    `SoftwareSystemTests.cs` is already long. This applies to every later `SoftwareSystemTests.cs`
    link test (T026, T027, T044–T046, T056, T057, T083, T096).
- [x] T013 [A2] GREEN: add `src/Core/VizArchitect.Core/Systems/BuildUnitRef.cs` and `Systems/Integration.cs` (immutable: Source, SourcePointId, Target, TargetPointId, PatternId); add `Integrations` and an internal add-without-rules path used only until A5 to `SoftwareSystem.cs`; add an `integrations` parameter to `SoftwareSystem.Restore` (existing callers pass an empty list)
  - *Changed while building:* no separate add-without-rules path. `Restore` takes an optional
    `integrations` argument and keeps them as given; T058 sends them through `AddIntegration`.
- [x] T014 [P] [A2] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs` → `ToDto_MapsIntegrationsWithTheirPatternName`. Fails today: `SystemDto.Integrations` doesn't exist.
- [x] T015 [A2] GREEN: add `src/Core/VizArchitect.Core.Api/IntegrationRef.cs` (`readonly record struct`, seven IDs) and `IntegrationDto.cs` (`sealed record` Link, PatternName); add `Integrations` to `SystemDto.cs`; map them in `ApiAdapters/SystemMapper.ToDto` with the pattern name from `IntegrationCatalog.BuiltIn`; update `FakeOpenSystem` and every `new SystemDto(...)` in app tests
- [x] T016 [A2] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [x] T017 [P] [A2] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs` → `Reload_MakesALinePerLinkInTheComponent` (key, source key, target key, label "package reference"; links of other components left out). Fails today: `MapLevelViewModel.Lines` doesn't exist.
- [x] T018 [P] [A2] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGeometryTests.cs` → `LineEnds_StartAndEndOnTheBoxEdgesFacingEachOther`, `ArrowHead_PointsAtTheEnd`, `LineEnds_TwoLinksBetweenTheSameBoxes_AreOffsetSideways`, `LabelSpot_IsTheMiddleOfTheLine`. Fails today: `LinkGeometry` doesn't exist.
- [x] T019 [A2] GREEN: add `ViewModels/MapLineViewModel.cs` (Link, SourceKey, TargetKey, Label, Key); add `Lines` to `ViewModels/MapLevelViewModel.cs` (rebuilt in `ReplaceBoxes`' callers); build lines in `ComponentLevelViewModel.Reload` from `Current.Integrations` where the source component is `ComponentId`
- [x] T020 [A2] GREEN: add `Map/LinkGeometry.cs` (static: `LineEnds`, `ArrowHead`, `LabelSpot`, with an index for side-by-side offsets)
- [x] T021 [A2] GREEN: in `Map/MapCanvas.cs`, watch `Level.Lines`; draw each line under the boxes with `LinkGeometry`, an arrowhead and its label; expose `DrawnLines` (key → line ends, map units) for UI tests
- [x] T022 [A2] REFACTOR: keep `MapCanvas.Render` short (extract `DrawLines`, `DrawLine`); re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T023 [A2] RED: headless UI suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/LinkTests.cs` → `ComponentLevel_WithALink_DrawsALineFromSourceToTargetThatFollowsADraggedBox`. Fails today: no lines are drawn (`DrawnLines` is empty).
  - *Changed while building:* written after T019–T021 (the list's order), so it passed at once.
    Checked it isn't hollow by emptying `DrawnLines` (it failed), then restoring. Later phases
    write the UI test before the canvas work. Also added `FakeOpenSystem.StartWithIntegrations`
    for tests that start with links.
- [x] T024 [A2] GREEN: fix whatever the UI test shows is missing in `MapCanvas` or `SystemMapView.axaml`
- [x] T025 [A2] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 5: A3 — Start a link from a hover icon (breakdown 3)

**Goal:** hovering a build unit shows its two source point icons with name tooltips; pressing one
selects the build unit and starts an arrow in drag or click mode; scrolling still zooms.
**Test on its own:** `LinkTargetsFor` returns the pairs and a valid verdict for every other build
unit (refusals come in A4); view model, gesture and UI tests.

- [x] T026 [P] [A3] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_PackageManager_GivesThePackagePairForEveryOtherBuildUnitInTheComponent` (source left out; other components left out). Fails today: `LinkTargetsFor` doesn't exist.
- [x] T027 [P] [A3] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_UnknownBuildUnitOrPoint_Throws`. Fails today: no method.
- [x] T028 [A3] GREEN: add `Systems/LinkTargets.cs` (Pairs, Verdicts by build unit ID: pair or reason) and `SoftwareSystem.LinkTargetsFor(BuildUnitRef, ItemId sourcePointId)` using `IntegrationCatalog.BuiltIn.PairsFrom`
- [x] T029 [A3] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T030 [A3] RED: unit suite, `OpenSystemApiTests.cs` → `LinkTargetsFor_ReturnsPairsAndATargetPerBuildUnit`. Fails today: `IOpenSystem.LinkTargetsFor` doesn't exist.
- [x] T031 [A3] GREEN: add `Api/LinkPairDto.cs`, `LinkTargetDto.cs`, `LinkTargetsDto.cs` (per `architecture/vizarchitect-app-desktop/api-contract.md`); add `LinkTargetsFor` to `IOpenSystem.cs` (documented, with exceptions); implement in `OpenSystemApi` with `SystemMapper.ToDto(LinkTargets)`; add a scriptable `LinkTargetsFor` to `FakeOpenSystem`
- [x] T032 [A3] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [x] T033 [P] [A3] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGestureTests.cs` → `PressOnIconThenMovePastThreshold_IsDragMode_ReleaseActivates`, `PressOnIconThenReleaseWithoutMoving_IsClickMode_NextPressAndReleaseActivates`, `ClickMode_PressOnEmptyThenDragPastThreshold_Pans`. Fails today: `LinkGesture` doesn't exist.
- [x] T034 [P] [A3] RED: unit suite, `LinkGeometryTests.cs` → `IconSpots_SitSideBySideBesideTheBox`, `IconAt_FindsTheIconUnderThePoint`. Fails today: no such methods.
- [x] T035 [P] [A3] RED: unit suite, `ComponentLevelViewModelTests.cs` → `SourcePointsOf_ABuildUnit_IsTheBuiltInSourcePoints` and `StartLinking_SelectsTheSourceAndHoldsItsLinkTargets`. Fails today: no linking members.
- [x] T036 [A3] GREEN: add `Map/LinkGesture.cs` (press/move/release → None, Activate, Pan; Drag or Click mode; uses `MapCanvas`'s drag threshold, moved to a shared constant)
- [x] T037 [A3] GREEN: add `LinkGeometry.IconSpots(box, count)` and `IconAt(...)`
- [x] T038 [A3] GREEN: add `ViewModels/LinkingViewModel.cs` (Source, SourcePoint, Targets, `VerdictFor(box)`); add `Linking`, virtual `SourcePointsOf`, virtual `StartLinking`, `CancelLinking` to `MapLevelViewModel.cs` (System level keeps the empty defaults); override in `ComponentLevelViewModel.cs` with `IOpenSystem.SourcePointsOn(ItemKind.BuildUnit)` and `LinkTargetsFor`
- [x] T039 [A3] GREEN: add `Map/IntegrationIcons.cs` (draws `IntegrationIcon.Package`); in `MapCanvas.cs` track the hovered box (kept while the pointer is on its icons), draw its icons, set `ToolTip.Tip` to the hovered icon's name, start linking on an icon press through `LinkGesture`, draw the arrow from the source to the pointer, and keep wheel zoom; expose `ShownIcons`, `IsLinking` and `ArrowEnd` for UI tests
  - *Changed while building:* the link drawing and input live in a partial file,
    `Map/MapCanvas.Links.cs`, to keep `MapCanvas.cs` short. T041 was written before this task so
    it failed first.
- [x] T040 [A3] REFACTOR: split `MapCanvas` pointer handling into small methods per gesture result; re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T041 [A3] RED: headless UI suite, `LinkTests.cs` → `HoverBuildUnit_ShowsTwoIconsWithNames_PressingOneSelectsItAndStartsAnArrow`. Fails today: no icons are shown.
- [x] T042 [A3] GREEN: fix what the UI test shows is missing
- [x] T043 [A3] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 6: A4 — Find a target (breakdown 4)

**Goal:** while linking, a valid build unit shows the target look and its paired target point
icon; a refused one shows the not-allowed look and Core's reason; the source shows nothing.
**Test on its own:** `LinkTargetsFor` refusals in Core; canvas looks from a scripted fake.

- [x] T044 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetAlreadyLinkedByThisPair_IsRefusedAsAlreadyLinked`. Fails today: every other build unit gets a pair.
- [x] T045 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetLinkedByTheOtherPair_IsStillATarget`. **Guard test** after T044's GREEN; written now it passes, since A3 allows everything.
- [x] T046 [P] [A4] RED: unit suite, `SoftwareSystemTests.cs` → `LinkTargetsFor_TargetThatLeadsBackToTheSourceThroughThePattern_IsRefusedAsALoop` (A→B; checking B→A, and A→B→C; checking C→A, mixing both pairs). Fails today: no loop check.
- [x] T047 [A4] GREEN: in `SoftwareSystem`, add the private checks `IsLinkedByPair` and `WouldMakeALoop` (follow links of the same pattern from the target; applies when the source point or the pattern blocks loops) and use them in `LinkTargetsFor`; messages as constants `AlreadyLinkedReason` ("Already linked.") and `LoopReason` ("This would make a loop.")
- [x] T048 [A4] REFACTOR: keep the walk in one small method; re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T049 [P] [A4] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/LinkingViewModelTests.cs` → `VerdictFor_ReturnsThePairOrTheReason_AndNullForTheSource`. Fails today: `VerdictFor` returns nothing useful (stub from T038) or doesn't handle the source.
  - *Changed while building:* T038 already built `VerdictFor` in full, so this passed when written
    and serves as a **guard test**; T050 had nothing left to do. The A4 loop test (T046) became
    two plain tests instead of one theory. T053 was written before T051.
- [x] T050 [A4] GREEN: finish `LinkingViewModel.VerdictFor`
- [x] T051 [A4] GREEN: in `MapCanvas`, while linking, draw the box under the pointer with the target look (new brush, distinct from the selection orange) plus the pair's target point icon where the arrow lands, or the not-allowed look (another brush) plus the reason text near the pointer; expose `LookOf(boxKey)` for UI tests
- [x] T052 [A4] REFACTOR: brushes as named constants beside `SelectedBorder`; re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T053 [A4] RED: headless UI suite, `LinkTests.cs` → `WhileLinking_ValidBuildUnitShowsTargetLook_RefusedOneShowsNotAllowedWithReason`. Fails today: no looks are drawn.
- [x] T054 [A4] GREEN: fix what the UI test shows is missing
- [x] T055 [A4] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 7: A5 — Make a link to an existing build unit (breakdown 5)

**Goal:** activating over a valid target makes the link (unsaved work); over a refused target
cancels; over the source does nothing.
**Test on its own:** Core rules and change; view model with the fake; one UI test.

- [x] T056 [P] [A5] RED: unit suite, `SoftwareSystemTests.cs` → `AddIntegration_ValidLink_IsAdded`. Fails today: `AddIntegration` doesn't exist.
- [x] T057 [P] [A5] RED: unit suite, `SoftwareSystemTests.cs` → `AddIntegration_BreaksARule_ThrowsAndChangesNothing` (theory: missing build unit, same build unit, different components, pair not in pattern, point not on build units, already linked, loop). Fails today: no method.
- [x] T058 [A5] GREEN: add `SoftwareSystem.AddIntegration(Integration)` running the same checks as `LinkTargetsFor` (shared private methods); make `Restore` add links through it and remove the T013 add-without-rules path
- [x] T059 [A5] REFACTOR: one `RequireLinkIsAllowed` used by both; re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
  - *Changed while building:* also moved every link member of `SoftwareSystem` into a partial file,
    `Systems/SoftwareSystem.Integrations.cs`, since the class passed 500 lines.
- [x] T060 [P] [A5] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/Changes/IntegrationChangeTests.cs` → `AddIntegrationChange_AddsTheLinkAndWritesTheSourceBuildUnitFile`. Fails today: no change class.
- [x] T061 [P] [A5] RED: unit suite, `OpenSystemApiTests.cs` → `AddIntegration_AppliesAPendingChangeAndRaisesChanged`. Fails today: `IOpenSystem.AddIntegration` doesn't exist.
- [x] T062 [A5] GREEN: add `Editing/Changes/AddIntegrationChange.cs` (`FilesToWrite` = `ItemRef.ForBuildUnit(source)`); add `AddIntegration(IntegrationRef)` to `IOpenSystem.cs` (documented exceptions) and `OpenSystemApi` (`SystemMapper.ToDomain(IntegrationRef)`); add a recording `AddIntegration` to `FakeOpenSystem` that adds to `Current.Integrations`
- [x] T063 [A5] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [x] T064 [P] [A5] RED: unit suite, `ComponentLevelViewModelTests.cs` → `FinishLinkingOn_ValidTarget_AddsTheLinkAndEndsLinking`, `FinishLinkingOn_RefusedTarget_CancelsWithoutAdding`, `FinishLinkingOn_TheSource_KeepsLinking`, `FinishLinkingOn_CoreRefuses_ShowsTheErrorAndEndsLinking`. Fails today: no `FinishLinkingOn`.
- [x] T065 [A5] GREEN: add virtual `FinishLinkingOn(box)` to `MapLevelViewModel` and override in `ComponentLevelViewModel` (catch `DomainRuleException` → `IDialogService.ShowError`); in `MapCanvas`, on a `LinkGesture` activation over a box call it
- [x] T066 [A5] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T067 [A5] RED: headless UI suite, `LinkTests.cs` → `DragFromIconToAnotherBuildUnit_DrawsTheLinkAndMarksUnsavedWork` and `ClickIconThenClickAnotherBuildUnit_DrawsTheLink`. Fails today: activation doesn't reach the view model from the window.
- [x] T068 [A5] GREEN: fix what the UI tests show is missing
- [x] T069 [A5] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 8: A6 — Make a link to a new build unit (breakdown 6)

**Goal:** activating over empty space opens "Add build unit" with the box at that spot; OK adds the
build unit and the link; Cancel makes neither.
**Test on its own:** view model with a scripted dialog; one UI test.

- [x] T070 [P] [A6] RED: unit suite, `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/BuildUnitDialogViewModelTests.cs` → `Confirm_ForAdd_SetsAddedId`. Fails today: `AddedId` doesn't exist.
- [x] T071 [P] [A6] RED: unit suite, `ComponentLevelViewModelTests.cs` → `FinishLinkingInEmptySpace_Ok_AddsTheBuildUnitAndLinksItThroughTheFirstPair` and `FinishLinkingInEmptySpace_Cancel_AddsNothingAndEndsLinking`. Fails today: no method.
- [x] T072 [A6] GREEN: add `AddedId` to `ViewModels/BuildUnitDialogViewModel.cs` (set in `Accept` on add); add virtual `FinishLinkingInEmptySpace()` to `MapLevelViewModel` and override in `ComponentLevelViewModel` (end linking state, show the dialog, then `AddIntegration` with `Linking.Targets.Pairs[0]`); in `MapCanvas`, on an activation over empty space call `Placements.PlaceNextNewAt(point)` then it
- [x] T073 [A6] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T074 [A6] RED: headless UI suite, `LinkTests.cs` → `DragFromIconToEmptySpace_AddBuildUnitOk_AddsTheBoxThereAndLinksIt` and `..._Cancel_AddsNothing`. Fails today: activation over empty space isn't wired to the window.
- [x] T075 [A6] GREEN: fix what the UI tests show is missing
- [x] T076 [A6] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 9: A7 — Cancel linking (breakdown 7)

**Goal:** Escape, right-click, losing focus, window deactivation and any `Changed` end linking with
nothing made; the source stays selected; Delete and Backspace do nothing while linking.
**Test on its own:** view model and UI tests.

- [x] T077 [P] [A7] RED: unit suite, `ComponentLevelViewModelTests.cs` → `CancelLinking_EndsLinkingAndKeepsTheSourceSelected`, `OpenSystemChanged_WhileLinking_EndsLinking`, `RemoveSelected_WhileLinking_CannotExecute`. Fails today: `Reload` doesn't end linking and `RemoveSelectedCommand` ignores it.
  - *Changed while building:* `CancelLinking_EndsLinkingAndKeepsTheSourceSelected` passed when
    written (T038 built `CancelLinking`), so it's a **guard test**; the other two failed as stated.
- [x] T078 [A7] GREEN: in `MapLevelViewModel`, end linking on `Changed` before `Reload`, and add `Linking is null` to the remove command's `CanExecute` (notify on change); in `MapCanvas`, call `Level.CancelLinking` on Escape (`OnKeyDown`), on a right-click while linking (no menu), on `LostFocus`, and on the top level's `Deactivated`
- [x] T079 [A7] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T080 [A7] RED: headless UI suite, `LinkTests.cs` → `WhileLinking_EscapeOrRightClick_RemovesTheArrowAndMakesNothing`. Fails today: Escape and right-click aren't handled while linking.
- [x] T081 [A7] GREEN: fix what the UI test shows is missing
- [x] T082 [A7] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 10: A8 — Select and remove a link (breakdown 9)

**Goal:** clicking near a line selects it (clearing the box); Delete, Backspace or the line menu's
Remove takes it away with no question.
**Test on its own:** Core change; view model; one UI test.

- [x] T083 [P] [A8] RED: unit suite, `SoftwareSystemTests.cs` → `RemoveIntegration_RemovesIt` and `RemoveIntegration_NoSuchLink_Throws`. Fails today: no method.
- [x] T084 [P] [A8] RED: unit suite, `IntegrationChangeTests.cs` → `RemoveIntegrationChange_RemovesTheLinkAndWritesTheSourceBuildUnitFile`. Fails today: no change class.
- [x] T085 [P] [A8] RED: unit suite, `OpenSystemApiTests.cs` → `RemoveIntegration_AppliesAPendingChange`. Fails today: no Api member.
- [x] T086 [A8] GREEN: add `SoftwareSystem.RemoveIntegration`, `Editing/Changes/RemoveIntegrationChange.cs`, `IOpenSystem.RemoveIntegration` (documented), `OpenSystemApi.RemoveIntegration`, and a recording `RemoveIntegration` in `FakeOpenSystem`
- [x] T087 [A8] REFACTOR: re-run `dotnet test VizArchitect.sln`
- [x] T088 [P] [A8] RED: unit suite, `ComponentLevelViewModelTests.cs` → `SelectedLine_ClearsSelectedBox_AndTheOtherWayRound`, `RemoveSelected_WithALineSelected_RemovesItWithoutAsking`, `LineMenu_Remove_RemovesTheLine`. Fails today: no `SelectedLine` or line menu.
- [x] T089 [P] [A8] RED: unit suite, `LinkGeometryTests.cs` → `IsNearLine_WithinTolerance_IsTrue_FartherIsFalse`. Fails today: no method.
- [x] T090 [A8] GREEN: add `SelectedLine` and `LineMenuItems` to `MapLevelViewModel` (mutually exclusive with `SelectedBox`); add `RemoveIntegrationCommand` and route `RemoveSelectedCommand` to it for a line in `ComponentLevelViewModel`; add `MapText.RemoveIntegration` ("Remove")
- [x] T091 [A8] GREEN: add `LinkGeometry.IsNearLine`; in `MapCanvas`, select a line on a click near it, draw a selected line with the selection look, and open a new `LineMenu` property on a right-click near it; in `Views/SystemMapView.axaml` add `<ContextMenu x:Name="LineMenu">` bound to `Level.LineMenuItems`, and `LineMenuName` in `SystemMapView.axaml.cs`
- [x] T092 [A8] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T093 [A8] RED: headless UI suite, `LinkTests.cs` → `ClickALineThenDelete_RemovesItWithoutAQuestion` and `RightClickALine_Remove_RemovesIt`. Fails today: lines can't be selected from the window.
- [x] T094 [A8] GREEN: fix what the UI tests show is missing
- [x] T095 [A8] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 11: A9 — Links when build units change (breakdown 11)

**Goal:** removing a build unit or component removes its links (and the question lists them by
pattern); an ID change keeps them; the right files are rewritten.
**Test on its own:** Core rules and changes; view model; one UI test.

- [x] T096 [P] [A9] RED: unit suite, `SoftwareSystemTests.cs` → `RemoveBuildUnit_RemovesLinksBothWays`, `RemoveComponent_RemovesItsLinks`, `EditBuildUnit_NewId_RePointsLinks`, `EditComponent_NewId_RePointsLinks`. Fails today: links are left pointing at missing or old IDs.
- [x] T097 [A9] GREEN: update `SoftwareSystem.RemoveBuildUnit`, `RemoveComponent`, `EditBuildUnit`, `EditComponent` to drop or re-point links; add `SourcesLinkingTo(BuildUnitRef)`
- [x] T098 [A9] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T099 [P] [A9] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/Changes/BuildUnitChangeTests.cs` → `RemoveBuildUnitChange_WritesTheFilesOfBuildUnitsThatLinkedToIt` and `EditBuildUnitChange_NewId_WritesTheFilesOfBuildUnitsThatLinkedToIt`; `ComponentChangeTests.cs` → `RemoveComponentChange_WritesOutsideSourcesThatLinkedIn` (a guard test while links can't cross components: written as a guard, it passes with no outside sources). Fails today (first two): only the build unit's own files are listed.
- [x] T100 [A9] GREEN: in `RemoveBuildUnitChange`, `EditBuildUnitChange`, `RemoveComponentChange`, `EditComponentChange`, add `SourcesLinkingTo` files to `FilesToWrite` in `ApplyTo` (worked out before the domain change)
- [x] T101 [A9] REFACTOR: re-run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T102 [P] [A9] RED: unit suite, `ComponentLevelViewModelTests.cs` → `RemoveBuildUnit_WithLinks_AsksWithTheLinksListedByPattern` and `RemoveBuildUnit_WithoutLinks_AsksTheUsualQuestion` (guard test). Fails today (first): the question doesn't mention links.
- [x] T103 [A9] GREEN: add `DialogText.RemoveBuildUnitWithLinksQuestionFormat` (`Remove "{0}"? Its integrations will be removed too.`) and `LinkCountLineFormat` (`{0}: {1}`); build the question in `ComponentLevelViewModel.RemoveBuildUnit` from `Current.Integrations` touching it, grouped by `PatternName`
- [x] T104 [A9] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- [x] T105 [A9] RED: headless UI suite, `tests/Apps/VizArchitect.App.Desktop.UiTests/BuildUnitMenuTests.cs` → `Remove_BuildUnitWithLinks_QuestionListsThemByPattern_ConfirmRemovesTheLines`. Fails today: the question has no link lines.
  - *Changed while building:* the test went in `LinkTests.cs`, which already starts a system with
    links. `FakeOpenSystem.RemoveBuildUnit` now drops the build unit's links, as Core does. The
    T099 component test is a weak guard: links can't cross components yet, so nothing is written.
- [x] T106 [A9] GREEN: fix what the UI test shows is missing
- [x] T107 [A9] REFACTOR: re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

## Phase 12: A10 — Save and open links (breakdown 10, 12)

**Goal:** links are written into their source build unit's file at save and come back on open;
format 3; versions 1 and 2 still open; bad link data is refused with a clear message.
**Test on its own:** integration tests against real temp folders. No UI test: saving and opening
don't change what the map shows beyond the A2 lines (headless UI When to use).

- [x] T108 [P] [A10] RED: integration suite, `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` → `SaveThenLoad_KeepsLinksInTheSourceBuildUnitFile` (also checks the JSON has `integrations` with `sourcePoint`, `targetComponentId`, `targetBuildUnitId`, `targetPoint`, `pattern`, and `system.json` has `formatVersion` 3). Fails today: links aren't written.
- [x] T109 [P] [A10] RED: integration suite, same file → `Load_Version2FolderWithNoIntegrations_Opens` (guard test: passes today) and `Load_LinkWithBadId_ThrowsNamingTheFile`, `Load_LinkToAnUnknownPoint_ThrowsSystemFolderException`. Fails today (last two): links aren't read.
  - *Changed while building:* the unknown-point test passed at first for the wrong reason (a
    format-3 folder was refused as "too new"); it now also checks the message names the point.
    The existing `Save_WritesFormatVersion2` test became `Save_WritesFormatVersion3`.
- [x] T110 [A10] GREEN: add `Storage/IntegrationFileDocument.cs`; add `Integrations` (nullable) to `BuildUnitFileDocument.cs`; in `JsonSystemFolderStore.cs` set `FormatVersion = 3`, write each build unit's outgoing links in `SerializeBuildUnit` (from `system.Integrations`), read them in `LoadBuildUnit` (IDs through `ParseId`), and pass all links to `SoftwareSystem.Restore`
- [x] T111 [A10] REFACTOR: keep `Load` short (extract `LoadIntegrations`); re-run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`
- [x] T112 [A10] RED: unit suite, `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs` → `Save_AfterAddIntegration_WritesOnlyTheSourceBuildUnitFile`. **Guard test**: passes after A5's change and `OpenSystem.Save`'s existing merge.
- [x] T113 [A10] REFACTOR: re-run `dotnet test VizArchitect.sln`

## Phase 13: Polish

- [x] T114 Apply every change in `architecture/doc-changes.md` to `docs/architecture/` (`services.md`, `external-dependencies.md`, the three module docs, the desktop `conventions.md` and `components.md`)
- [x] T115 Apply the domain changes in `request.md` (**Domain changes**): run `/mich-docs-init-domain-concept` for Integration Pattern, Source Integration Point, Target Integration Point and Integration (area `Integration`), then update `docs/domain/map/build-unit.md`, `docs/domain/map/actual-state.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl` as listed
- [x] T116 Review the change set against `docs/conventions/` (no magic strings, every user text in `MapText` / `DialogText`, docs on public members, no dead code); remove anything unused
- [x] T117 Run `dotnet test VizArchitect.sln`; every test passes
- [x] T118 Run the app (`/run`) and check by hand: hover icons and tooltips, drag and click linking, target and not-allowed looks, linking to a new build unit, Escape, pan and zoom while linking, removing a line, the remove question, then save, reopen and see the links
  - *Changed while building:* this session can't click in a real window, so the check used a
    throwaway program that renders the real app with Skia (headless, test fakes in place of Core)
    and drives it with scripted pointer input: lines, hover icons, target look, not-allowed look
    with its reason. It found that line labels were hidden under boxes on short lines; labels are
    now drawn on top, on a light background, a little above their line. Saving and reopening is
    covered by the integration tests, not seen in the app. A hand check in the real app is still
    worth doing.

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

**Fixed while checking (planning):**
- C2: added T002 (`IntegrationIcon`), T039 (`IntegrationIcons`), and T091 (`LineMenu` in
  `SystemMapView`), which were in the class diagram but had no task.
- C4: marked T045, T099's component guard, T102's no-links case, T109's version-2 case and T112 as
  guard tests, since they pass when written.
- C5: added the A9 UI test (T105), since the remove question is a dialog change, and noted why A10
  has no UI test.

**Fixed while checking (after building, 2026-11-25):** the checks were rerun against the list as
built. Tasks changed along the way are noted under each one (T012, T013, T023, T039, T049, T059,
T077, T105, T109, T118). Also recorded as guard tests: T049 (`VerdictFor`, built in T038) and
T077's `CancelLinking` case. New pieces added while building, each covered by the tests of the task
that added it: `LinkVerdict` and `LinkTargets` (T028), `PatternPair` (T007), `LinkFiles` (T100),
`SourcesLinkingInto` (T097), the `BoxLook` / `ShownIcon` / `DrawnLine` / `LineEnds` / `ArrowHead`
value types (A2–A4), and the label drawing fix found by T118. No check failed.
