# Tasks: Show the open system in a world view with the external systems it talks to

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
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | New or changed logic in one class: `SoftwareSystem` external system and link rules, the catalog, the new and changed change classes, `OpenSystem`, `SystemMapper`, `OpenSystemApi`, and the view models (`WorldLevelViewModel`, `SystemMapViewModel`, the external system dialogs) |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | `JsonSystemFolderStore` writing and reading external system files and system links (format 4, older formats) |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | One test per user action that changes what the map shows, a menu or a dialog: the World breadcrumb, drilling in, gray boxes, adding, editing and removing external systems, the arrow icon, linking systems, system link lines |

Shared paths used below:

- Core: `src/Core/VizArchitect.Core/`; Api: `src/Core/VizArchitect.Core.Api/`; Common:
  `src/Core/VizArchitect.Domain.Common/`; App: `src/Apps/VizArchitect.App.Desktop/`.
- Core unit tests: `tests/Core/VizArchitect.Core.Tests/`; Core integration tests:
  `tests/Core/VizArchitect.Core.IntegrationTests/`; App unit tests:
  `tests/Apps/VizArchitect.App.Desktop.Tests/`; UI tests: `tests/Apps/VizArchitect.App.Desktop.UiTests/`.

## Phase 1: Setup

- [ ] T001 [P] Add `System` and `ExternalSystem` to `ItemKind` in `src/Core/VizArchitect.Domain.Common/ItemKind.cs`, each with a `<summary>` ("The open system." / "A system the open system talks to.").
- [ ] T002 [P] Add `Arrow` to `IntegrationIcon` in `src/Core/VizArchitect.Domain.Common/IntegrationIcon.cs` ("An arrow: one system calling another.").
- [ ] T003 Run `dotnet test VizArchitect.sln`; every existing test still passes (new enum values change no behavior).

## Phase 2: Foundational

Pure refactors that every action needs. No behavior changes, so no RED tasks; each ends with the
existing suites passing.

- [ ] T004 Replace `BuildUnitRef` with `LinkEnd` in Core: add `src/Core/VizArchitect.Core/Systems/LinkEnd.cs` (`sealed record`, private constructor, `Kind: ItemKind`, `ComponentId: ItemId?`, `Id: ItemId`, factory `ForBuildUnit(componentId, id)`), make `Integration.Source` / `Target` a `LinkEnd` in `Systems/Integration.cs`, and update every user: `Systems/SoftwareSystem.cs`, `Systems/SoftwareSystem.Integrations.cs` (`SourcesLinkingTo(LinkEnd)`, `SourcesLinkingInto`, `Replaced`, `MovedToComponent`, `Reaches`, `ComponentHolding`), `Editing/Changes/LinkFiles.cs`, the build unit and component changes, `Storage/JsonSystemFolderStore.cs`, `ApiAdapters/SystemMapper.cs`, `ApiAdapters/OpenSystemApi.cs`. Delete `Systems/BuildUnitRef.cs`. Update `tests/Core/VizArchitect.Core.Tests/` and `tests/Core/VizArchitect.Core.IntegrationTests/` to build ends with `LinkEnd.ForBuildUnit`.
- [ ] T005 Add `src/Core/VizArchitect.Core.Api/LinkEndRef.cs` (`readonly record struct`: `Kind`, `ComponentId?`, `Id`, static `ForBuildUnit(componentId, id)`), change `IntegrationRef` in `src/Core/VizArchitect.Core.Api/IntegrationRef.cs` to `Source: LinkEndRef, SourcePointId, Target: LinkEndRef, TargetPointId, PatternId`, and `IOpenSystem.LinkTargetsFor` in `IOpenSystem.cs` to `(LinkEndRef source, ItemId sourcePointId)`. Update `ApiAdapters/OpenSystemApi.cs`, `ApiAdapters/SystemMapper.cs`, `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs`, `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs` (`StartLinking`, `Touches`, `LinkFrom`, `LineFor`, `LinesInThisComponent` read `Source.ComponentId` / `Source.Id` / `Target.Id`), and every test that builds an `IntegrationRef`.
- [ ] T006 Move the shared linking code from `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentLevelViewModel.cs` into `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`: `StartLinking`, `FinishLinkingOn`, `FinishLinkingInEmptySpace`, `AddLink`, `RemoveIntegrationCommand` and the link-count lines of the remove question (as `protected LinkCountLines(links)`). The base constructor takes `IDialogService`. Add `protected virtual LinkEndRef LinkEndOf(MapBoxViewModel box)` and `protected virtual Task<ItemId?> AddItemForLink()`; `ComponentLevelViewModel` overrides them (`LinkEndRef.ForBuildUnit(ComponentId, box.Id)`; `BuildUnitDialogViewModel.ForAdd` → `AddedId`). Update `SystemLevelViewModel`'s constructor call.
- [ ] T007 Run `dotnet test VizArchitect.sln`; every existing test still passes.

## Phase 3: A1 — See the world view and move between levels (breakdown 1, 1.1–1.4, 9)

**Goal:** a "World" breadcrumb shows a world level with the open system's box and a box per
external system; the open system's box opens the System level; external boxes can't be opened.
Opening a system still starts on the System level.
**Test on its own:** seed external systems in `FakeOpenSystem` (app) or `SoftwareSystem.Restore`
(Core); click World, double-click each box.

- [ ] T008 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemExternalSystemTests.cs`, new) `Restore_WithExternalSystems_HoldsThemInOrder`. Fails today: there's no `ExternalSystem` and `Restore` takes no external systems.
- [ ] T009 [A1] GREEN: add `src/Core/VizArchitect.Core/Systems/ExternalSystem.cs` (sealed, immutable: `Id`, `Name`, `Description`, `SystemId`) and `src/Core/VizArchitect.Core/Systems/SoftwareSystem.ExternalSystems.cs` (partial: private list, `ExternalSystems`); `SoftwareSystem.Restore` takes `IEnumerable<ExternalSystem>? externalSystems = null` and keeps them.
- [ ] T010 [P] [A1] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemMapperTests.cs`) `ToDto_MapsExternalSystems`. Fails today: `SystemDto` has no `ExternalSystems`.
- [ ] T011 [A1] GREEN: add `src/Core/VizArchitect.Core.Api/ExternalSystemDto.cs` (`sealed record ExternalSystemDto(ItemId Id, string Name, string? Description)`), add `ExternalSystems` to `SystemDto.cs`, map it in `ApiAdapters/SystemMapper.ToDto`, and give `FakeOpenSystem` and every `SystemDto` built in tests an external system list.
- [ ] T012 [A1] REFACTOR: tidy T009–T011 (doc comments, ordering of `SystemDto` parameters); run the Core unit suite.
- [ ] T013 [P] [A1] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/WorldLevelViewModelTests.cs`, new) `Reload_ShowsTheOpenSystemAndEachExternalSystem_MarkingOnlyExternalBoxes`. Fails today: no `WorldLevelViewModel`, no `MapBoxViewModel.IsExternal`.
- [ ] T014 [P] [A1] RED: unit (`WorldLevelViewModelTests.cs`) `OpenBox_OnTheOpenSystem_ShowsTheSystemLevel` and `OpenBox_OnAnExternalSystem_CannotExecute`. Fails today: no world level.
- [ ] T015 [P] [A1] RED: unit (`WorldLevelViewModelTests.cs`) `BoxMenuItems_WithTheOpenSystemSelected_IsOpenOnly` and `RemoveSelected_WithTheOpenSystemSelected_CannotExecute`. Fails today: no world level.
- [ ] T016 [P] [A1] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`) `New_StartsOnTheSystemLevel_WithWorldThenTheSystemInTheBreadcrumbs` and `GoToWorld_ShowsTheWorldLevel`. Fails today: breadcrumbs start with the system's name and there's no `GoToWorldCommand`.
- [ ] T017 [A1] GREEN: add `IsExternal` (constructor parameter, default false) to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs`; add `src/Apps/VizArchitect.App.Desktop/ViewModels/WorldLevelViewModel.cs` (`Depth` 0; boxes for `Current` and `Current.ExternalSystems`; `OpenBoxCommand` runs an `Action` to show the System level, `CanExecute` only for the open system's box; `BoxMenuItems` recomputed in `OnSelectionChanged`: Open for the open system; `RemoveSelectedCommand` disabled for the open system; `EmptyHint`); add `World`, `EmptyWorldHint` to `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`.
- [ ] T018 [A1] GREEN: in `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs` hold a `WorldLevelViewModel`, add `GoToWorldCommand`, keep `Level` starting at the System level, and build breadcrumbs World › system › component. Set `Depth` to 1 in `SystemLevelViewModel.cs` and 2 in `ComponentLevelViewModel.cs`.
- [ ] T019 [A1] REFACTOR: tidy `WorldLevelViewModel` and `SystemMapViewModel` (guard clauses, no magic strings); run the app unit suite.
- [ ] T020 [P] [A1] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/WorldViewTests.cs`, new) `ClickingWorld_ShowsTheOpenSystemAndItsExternalSystems`. Fails today: there's no World breadcrumb.
- [ ] T021 [P] [A1] RED: headless UI (`WorldViewTests.cs`) `DoubleClickingTheOpenSystemBox_ShowsTheSystemLevel`. Fails today: no world view.
- [ ] T022 [P] [A1] RED: headless UI (`WorldViewTests.cs`) `DoubleClickingAnExternalSystem_StaysOnTheWorldView`. Fails today: no world view.
- [ ] T023 [A1] GREEN: make T020–T022 pass; update `tests/Apps/VizArchitect.App.Desktop.UiTests/BreadcrumbTests.cs` and any other UI test that reads the first breadcrumb, since World now comes first.
- [ ] T024 [A1] REFACTOR: tidy the UI tests and any view changes; run the headless UI suite.

## Phase 4: A2 — Show ownership colors (breakdown 8, 8.1–8.4)

**Goal:** external system boxes are gray; every other box stays very light blue; the looks only
change the border.
**Test on its own:** world view with one external system; read each box's fill.

- [ ] T025 [P] [A2] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/OwnershipColorTests.cs`, new) `ExternalSystemBox_IsGray_AndTheOpenSystemBoxIsLightBlue`, reading a new `MapCanvas.FillOf(boxKey)`. Fails today: every box gets the same fill, and there's no `FillOf`.
- [ ] T026 [P] [A2] RED: headless UI (`OwnershipColorTests.cs`) `ComponentAndBuildUnitBoxes_AreLightBlue`. **Guard test**: the fill is already light blue; it fails only until `FillOf` exists.
- [ ] T027 [P] [A2] RED: headless UI (`OwnershipColorTests.cs`) `SelectedExternalBox_StaysGray_WithTheSelectedBorder`. Fails today: no gray fill.
- [ ] T028 [A2] GREEN: in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs` rename `BoxFill` to `OwnedBoxFill`, add a gray `ExternalBoxFill`, fill each box by `IsExternal`, and add `FillOf(string boxKey)` for the UI tests (like `LookOf`).
- [ ] T029 [A2] REFACTOR: tidy the drawing code; run the headless UI suite.

## Phase 5: A3 — Add an external system (breakdown 2, 2.1, 2.2)

**Goal:** right-click empty space in the world view → Add external system → a new gray box; the
ID and name rules hold.
**Test on its own:** Core with `FakeSystemFolderStore`; app with `FakeOpenSystem`.

- [ ] T030 [P] [A3] RED: unit (`SoftwareSystemExternalSystemTests.cs`) `AddExternalSystem_AddsIt`. Fails today: no `AddExternalSystem`.
- [ ] T031 [P] [A3] RED: unit (`SoftwareSystemExternalSystemTests.cs`) `AddExternalSystem_WithABlankName_Throws`, `…_WithAnotherExternalSystemsId_Throws`, `…_WithAnotherExternalSystemsNameInOtherCapitals_Throws`, `…_WithTheOpenSystemsId_Throws`, `…_WithTheOpenSystemsName_Throws`. Fails today: no `AddExternalSystem`.
- [ ] T032 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs`) `EditDetails_WithAnExternalSystemsId_Throws` and `EditDetails_WithAnExternalSystemsName_Throws`. Fails today: `EditDetails` doesn't check external systems.
- [ ] T033 [P] [A3] RED: unit (`SoftwareSystemExternalSystemTests.cs`) `Restore_WithTwoExternalSystemsSharingAnId_Throws`. Fails today: `Restore` keeps external systems without checking them.
- [ ] T034 [A3] GREEN: in `Systems/SoftwareSystem.ExternalSystems.cs` add `AddExternalSystem(id, name, description)` and `RequireExternalSystemIsUnique` (against other external systems and the open system); in `Systems/SoftwareSystem.cs` check external systems in `EditDetails` and add them through `AddExternalSystem` in `Restore`.
- [ ] T035 [A3] REFACTOR: share the uniqueness loop shape with `RequireComponentIsUnique` where it reads cleaner; run the Core unit suite.
- [ ] T036 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/ExternalSystemChangeTests.cs`, new) `AddExternalSystemChange_AddsItAndWritesItsFile`. Fails today: no change class or `ItemRef.ForExternalSystem`.
- [ ] T037 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs`) `Save_AfterAddingAnExternalSystem_WritesItsFile`. Fails today: no external system item file.
- [ ] T038 [A3] GREEN: add `ForExternalSystem(id)` and `IsExternalSystem` to `src/Core/VizArchitect.Core/Storage/ItemRef.cs` (and keep `IsSystem` true only for the system's own file); add `src/Core/VizArchitect.Core/Editing/Changes/AddExternalSystemChange.cs`; handle external systems in `OpenSystem.ExistsNow` (`Editing/OpenSystem.cs`).
- [ ] T039 [P] [A3] RED: unit (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`) `AddExternalSystem_ShowsItInCurrent`. Fails today: no `IOpenSystem.AddExternalSystem`.
- [ ] T040 [A3] GREEN: add `AddExternalSystem` to `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` (with `<exception>`), implement it in `ApiAdapters/OpenSystemApi.cs`, and add it to `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/FakeOpenSystem.cs`.
- [ ] T041 [A3] REFACTOR: tidy T038–T040; run the Core unit suite.
- [ ] T042 [P] [A3] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ExternalSystemDialogViewModelTests.cs`, new) `ForAdd_Confirm_AddsTheExternalSystemAndSetsAddedId` and `ForAdd_WhenARuleIsBroken_ShowsTheMessageAndStaysOpen`. Fails today: no dialog view model.
- [ ] T043 [P] [A3] RED: unit (`WorldLevelViewModelTests.cs`) `MapMenuItems_IsAddExternalSystem` and `AddExternalSystem_OpensTheAddDialog`. Fails today: the world level has no map menu.
- [ ] T044 [A3] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/ExternalSystemDialogViewModel.cs` (derives `ItemDetailsDialogViewModel`, private constructor, `ForAdd`, `AddedId`); add its title to `Text/DialogText.cs` and `AddExternalSystem` to `Text/MapText.cs`; add `AddExternalSystemCommand` and the map menu to `WorldLevelViewModel`.
- [ ] T045 [A3] REFACTOR: tidy; run the app unit suite.
- [ ] T046 [A3] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/ExternalSystemTests.cs`, new) `AddExternalSystem_FromTheWorldMenu_ShowsANewGrayBox`. Fails today: no world menu item.
- [ ] T047 [A3] GREEN: make it pass (`AvaloniaDialogService` already maps `ItemDetailsDialogViewModel` to `ItemDetailsDialog`; fix only if the new type isn't picked up).
- [ ] T048 [A3] REFACTOR: tidy; run the headless UI suite.

## Phase 6: A4 — Systems get the "system dependency" points (breakdown 5, 5.1, 5.2, 6)

**Goal:** "calls out to" is in the built-in catalog; hovering a system's box shows an arrow icon
named "system dependency".
**Test on its own:** catalog unit tests; hover a box in the world view.

- [ ] T049 [P] [A4] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/Integrations/IntegrationCatalogTests.cs`) `SourcePointsOn_SystemAndExternalSystem_IsSystemDependencyWithAnArrow`, `PairsFrom_SystemDependency_IsCallsOutToSystemDependencyTarget`, `CallsOutTo_DoesNotBlockLoops`. Fails today: the catalog has no system points.
- [ ] T050 [A4] GREEN: in `src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs` add `SystemDependencyId` (`system-dependency`), `SystemDependencyTargetId` (`system-dependency-target`), `CallsOutToId` (`calls-out-to`) and their names, on `ItemKind.System` and `ItemKind.ExternalSystem`, automatic, not blocking loops, `IntegrationIcon.Arrow`.
- [ ] T051 [A4] REFACTOR: tidy `MakeBuiltIn` (one block per pattern); run the Core unit suite.
- [ ] T052 [P] [A4] RED: unit (`WorldLevelViewModelTests.cs`) `SourcePointsOf_TheOpenSystem_AsksForKindSystem` and `SourcePointsOf_AnExternalSystem_AsksForKindExternalSystem`. Fails today: the base returns none.
- [ ] T053 [A4] GREEN: override `SourcePointsOf` in `WorldLevelViewModel`.
- [ ] T054 [A4] RED: headless UI (`tests/Apps/VizArchitect.App.Desktop.UiTests/WorldLinkTests.cs`, new) `HoveringASystemBox_ShowsTheSystemDependencyArrowIcon` (reads `MapCanvas.ShownIcons`). Fails today: no points on systems in the world view.
- [ ] T055 [A4] GREEN: add `DrawArrow` to `src/Apps/VizArchitect.App.Desktop/Map/IntegrationIcons.cs` and call it for `IntegrationIcon.Arrow`; make T054 pass.
- [ ] T056 [A4] REFACTOR: tidy; run the app unit and headless UI suites.

## Phase 7: A5 — Link two systems with "calls out to" (breakdown 6.1–6.5)

**Goal:** drag or click from a system's arrow icon to another system (or to empty space, adding an
external system first) makes a "calls out to" link; the rules hold.
**Test on its own:** Core rules with `SoftwareSystem`; app with `FakeOpenSystem`.

- [ ] T057 [P] [A5] RED: unit (`tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemIntegrationTests.cs`) `AddIntegration_FromTheOpenSystemToAnExternalSystem_AddsIt`, `…_FromAnExternalSystemToTheOpenSystem_AddsIt`, `…_BetweenTwoExternalSystems_AddsIt`. Fails today: no `LinkEnd.ForSystem` / `ForExternalSystem`, and the rules only know build units.
- [ ] T058 [P] [A5] RED: unit (`SoftwareSystemIntegrationTests.cs`) `AddIntegration_FromASystemToItself_Throws`, `…_FromABuildUnitToASystem_Throws`, `…_SameSystemsSamePairTwice_ThrowsAlreadyLinked`, `…_EachWayBetweenTwoSystems_AddsBoth`. Fails today: no system ends.
- [ ] T059 [P] [A5] RED: unit (`SoftwareSystemIntegrationTests.cs`) `LinkTargetsFor_FromASystem_GivesAVerdictForEveryOtherSystem`. Fails today: `LinkTargetsFor` only takes build units.
- [ ] T060 [A5] GREEN: add `ForSystem(id)` and `ForExternalSystem(id)` to `Systems/LinkEnd.cs`; in `Systems/SoftwareSystem.Integrations.cs` check rules by end kind (the end exists, the ends differ, both build units in one component or both systems, each point allowed on its end's kind, a new `OtherLevelReason`), and make `LinkTargetsFor` give verdicts for every other system when the source is a system.
- [ ] T061 [A5] REFACTOR: extract "is this point on that end's kind" into one helper and replace `SourcePointOnBuildUnits` / `TargetPointOnBuildUnits` / `IsOnBuildUnits`; run the Core unit suite.
- [ ] T062 [P] [A5] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/IntegrationChangeTests.cs`) `AddIntegrationChange_FromTheOpenSystem_WritesTheSystemFile` and `…_FromAnExternalSystem_WritesItsFile`. Fails today: `LinkFiles` maps every source to a build unit file.
- [ ] T063 [A5] GREEN: map each `LinkEnd` kind to its `ItemRef` in `Editing/Changes/LinkFiles.cs` (`TheSystem`, `ForExternalSystem`, `ForBuildUnit`).
- [ ] T064 [P] [A5] RED: unit (`OpenSystemApiTests.cs`) `AddIntegration_BetweenSystems_ShowsInCurrentWithSystemEnds` and `LinkTargetsFor_FromASystem_KeysTargetsBySystemId`. Fails today: the API can't name system ends.
- [ ] T065 [A5] GREEN: add `ForSystem` / `ForExternalSystem` to `src/Core/VizArchitect.Core.Api/LinkEndRef.cs`; map system ends both ways in `ApiAdapters/SystemMapper.cs` and `ApiAdapters/OpenSystemApi.cs`; let `FakeOpenSystem.LinkTargetsFor` answer for system sources.
- [ ] T066 [A5] REFACTOR: tidy; run the Core unit suite.
- [ ] T067 [P] [A5] RED: unit (`WorldLevelViewModelTests.cs`) `FinishLinkingOn_AnotherSystem_AddsACallsOutToLink`, `FinishLinkingInEmptySpace_AddsAnExternalSystemThenLinksToIt`, `FinishLinkingInEmptySpace_WhenTheDialogIsCancelled_AddsNoLink`. Fails today: the world level doesn't override `LinkEndOf` / `AddItemForLink`.
- [ ] T068 [A5] GREEN: override `LinkEndOf` (`ForSystem` / `ForExternalSystem` by `IsExternal`) and `AddItemForLink` (`ExternalSystemDialogViewModel.ForAdd` → `AddedId`) in `WorldLevelViewModel`.
- [ ] T069 [A5] REFACTOR: tidy; run the app unit suite.
- [ ] T070 [P] [A5] RED: headless UI (`WorldLinkTests.cs`) `DraggingFromTheOpenSystemToAnExternalSystem_LinksThem`. Fails today: the world level can't link.
- [ ] T071 [P] [A5] RED: headless UI (`WorldLinkTests.cs`) `ActivatingOnEmptySpace_AddsAnExternalSystemAndLinksToIt`. Fails today: the world level can't link.
- [ ] T072 [A5] GREEN: make T070–T071 pass (the canvas already drives linking through the level).
- [ ] T073 [A5] REFACTOR: tidy; run the headless UI suite.

## Phase 8: A6 — See and remove "calls out to" links (breakdown 7, 7.1)

**Goal:** each link between systems is a line from caller to called, labeled "calls out to";
selecting it and pressing Delete, or its menu's Remove, removes it without asking.
**Test on its own:** seed system links in `FakeOpenSystem`.

- [ ] T074 [P] [A6] RED: unit (`WorldLevelViewModelTests.cs`) `Reload_DrawsALinePerLinkBetweenSystems_LabeledWithItsPattern` and `Reload_LeavesOutBuildUnitLinks`. Fails today: the world level has no lines.
- [ ] T075 [P] [A6] RED: unit (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`) `Reload_LeavesOutLinksBetweenSystems`. **Guard test**: system ends have no component ID, so they're already filtered out.
- [ ] T076 [P] [A6] RED: unit (`WorldLevelViewModelTests.cs`) `RemoveSelected_WithALineSelected_RemovesTheLinkWithoutAsking`. Fails today: no lines or line menu on the world level.
- [ ] T077 [P] [A6] RED: unit (`SoftwareSystemIntegrationTests.cs`) `RemoveIntegration_BetweenSystems_RemovesIt`. **Guard test**: removal doesn't depend on the end's kind.
- [ ] T078 [A6] GREEN: in `WorldLevelViewModel` build lines from `Current.Integrations` whose source is a system or external system (keys are system IDs), set `LineMenuItems` (Remove, the base's `RemoveIntegrationCommand`), and route `RemoveSelectedCommand` to the line when one is selected.
- [ ] T079 [A6] REFACTOR: tidy; run the app unit suite.
- [ ] T080 [P] [A6] RED: headless UI (`WorldLinkTests.cs`) `ALinkBetweenSystems_IsDrawnFromCallerToCalled_LabeledCallsOutTo`. Fails today: no lines on the world view.
- [ ] T081 [P] [A6] RED: headless UI (`WorldLinkTests.cs`) `RemovingALinkFromItsMenu_RemovesTheLine`. Fails today: no lines on the world view.
- [ ] T082 [A6] GREEN: make T080–T081 pass.
- [ ] T083 [A6] REFACTOR: tidy; run the headless UI suite.

## Phase 9: A7 — Edit or rename an external system (breakdown 3)

**Goal:** an external system's menu offers Edit and Rename; the rules hold; an ID change keeps its
box and its links.
**Test on its own:** Core with `SoftwareSystem` and `FakeSystemFolderStore`; app with
`FakeOpenSystem`.

- [ ] T084 [P] [A7] RED: unit (`SoftwareSystemExternalSystemTests.cs`) `EditExternalSystem_ChangesIt`, `…_WithAnotherExternalSystemsName_Throws`, `…_WithTheOpenSystemsId_Throws`, `…_Unknown_Throws`, `…_WithANewId_RePointsItsLinksBothWays`. Fails today: no `EditExternalSystem`.
- [ ] T085 [A7] GREEN: add `EditExternalSystem(currentId, id, name, description)` to `Systems/SoftwareSystem.ExternalSystems.cs`, re-pointing link ends from the old ID to the new one.
- [ ] T086 [P] [A7] RED: unit (`ExternalSystemChangeTests.cs`) `EditExternalSystemChange_WithANewId_DeletesTheOldFileWritesTheNewOneAndTheFilesOfSourcesLinkingToIt`. Fails today: no change class.
- [ ] T087 [A7] GREEN: add `src/Core/VizArchitect.Core/Editing/Changes/EditExternalSystemChange.cs` (`CurrentId`, `Id` exposed for the ID change event), working out linking sources with `SoftwareSystem.SourcesLinkingTo` and `LinkFiles`.
- [ ] T088 [P] [A7] RED: unit (`OpenSystemApiTests.cs`) `EditExternalSystem_ShowsTheChangeInCurrent`, and (`SystemMapperTests.cs`) `IdChangeOf_EditExternalSystemWithANewId_IsKindExternalSystem`. Fails today: no `IOpenSystem.EditExternalSystem`.
- [ ] T089 [A7] GREEN: add `EditExternalSystem` to `IOpenSystem.cs`, `ApiAdapters/OpenSystemApi.cs`, `FakeOpenSystem.cs`; handle `EditExternalSystemChange` in `SystemMapper.IdChangeOf`; document the new kinds on `ItemIdChange.cs`.
- [ ] T090 [A7] REFACTOR: tidy; run the Core unit suite.
- [ ] T091 [P] [A7] RED: unit (`ExternalSystemDialogViewModelTests.cs`) `ForEdit_Confirm_EditsTheExternalSystem`, and (`tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/RenameExternalSystemDialogViewModelTests.cs`, new) `Confirm_KeepsTheDescription`. Fails today: no `ForEdit`, no rename dialog view model.
- [ ] T092 [P] [A7] RED: unit (`WorldLevelViewModelTests.cs`) `BoxMenuItems_WithAnExternalSystemSelected_AreEditRenameRemove` and `Reload_AfterAnExternalSystemsIdChanges_SetsPreviousKey`. Fails today: the menu only has Open.
- [ ] T093 [A7] GREEN: add `ForEdit` to `ExternalSystemDialogViewModel`; add `src/Apps/VizArchitect.App.Desktop/ViewModels/RenameExternalSystemDialogViewModel.cs` (derives `RenameDialogViewModel`); add Edit, Rename and Remove menu entries (Remove wired in A8) and their `MapText` labels and `DialogText` titles; set `PreviousKey` from an `ItemIdChange` of kind `ExternalSystem`.
- [ ] T094 [A7] REFACTOR: tidy; run the app unit suite.
- [ ] T095 [A7] RED: headless UI (`ExternalSystemTests.cs`) `EditExternalSystem_FromItsMenu_ChangesTheBoxName` and `RenameExternalSystem_KeepsItsLinks`. Fails today: no Edit or Rename on the world view.
- [ ] T096 [A7] GREEN: make T095 pass.
- [ ] T097 [A7] REFACTOR: tidy; run the headless UI suite.

## Phase 10: A8 — Remove an external system (breakdown 4)

**Goal:** Remove (menu, Delete or Backspace) asks first, listing the links by pattern, then
removes the external system and its links both ways. The open system can't be removed.
**Test on its own:** Core with `SoftwareSystem`; app with `FakeOpenSystem` and
`ScriptedDialogService`.

- [ ] T098 [P] [A8] RED: unit (`SoftwareSystemExternalSystemTests.cs`) `RemoveExternalSystem_RemovesItAndItsLinksBothWays` and `RemoveExternalSystem_Unknown_Throws`. Fails today: no `RemoveExternalSystem`.
- [ ] T099 [A8] GREEN: add `RemoveExternalSystem(id)` to `Systems/SoftwareSystem.ExternalSystems.cs`, dropping links touching it.
- [ ] T100 [P] [A8] RED: unit (`ExternalSystemChangeTests.cs`) `RemoveExternalSystemChange_DeletesItsFileAndWritesTheFilesOfSourcesThatLinkedToIt`. Fails today: no change class.
- [ ] T101 [A8] GREEN: add `src/Core/VizArchitect.Core/Editing/Changes/RemoveExternalSystemChange.cs`.
- [ ] T102 [P] [A8] RED: unit (`OpenSystemApiTests.cs`) `RemoveExternalSystem_TakesItOutOfCurrent`. Fails today: no `IOpenSystem.RemoveExternalSystem`.
- [ ] T103 [A8] GREEN: add `RemoveExternalSystem` to `IOpenSystem.cs`, `ApiAdapters/OpenSystemApi.cs`, `FakeOpenSystem.cs`.
- [ ] T104 [A8] REFACTOR: tidy; run the Core unit suite.
- [ ] T105 [P] [A8] RED: unit (`WorldLevelViewModelTests.cs`) `RemoveSelected_OnAnExternalSystemWithLinks_AsksListingLinksByPattern`, `RemoveSelected_WhenConfirmed_RemovesIt`, `RemoveSelected_WhenCancelled_KeepsIt`. Fails today: Remove isn't wired.
- [ ] T106 [A8] GREEN: add `RemoveExternalSystemCommand` to `WorldLevelViewModel`, asking through `IDialogService` with `DialogText.RemoveExternalSystemQuestionFormat` (no links) or the existing with-links format plus `LinkCountLines`.
- [ ] T107 [A8] REFACTOR: tidy; run the app unit suite.
- [ ] T108 [A8] RED: headless UI (`ExternalSystemTests.cs`) `RemoveExternalSystem_AfterConfirming_RemovesItsBoxAndLines`. Fails today: Remove isn't wired.
- [ ] T109 [A8] GREEN: make T108 pass.
- [ ] T110 [A8] REFACTOR: tidy; run the headless UI suite.

## Phase 11: A9 — Change the open system's details with external systems present (breakdown 1.4, OQ2, D1)

**Goal:** a new open system ID re-points its links and rewrites every external system file; its
box keeps its spot. (The name and ID clash checks were added in A3.)
**Test on its own:** Core with `SoftwareSystem` and `FakeSystemFolderStore`; app with
`FakeOpenSystem`. No headless UI test: no menu, dialog or map content changes (the Edit system
dialog is the same), so the unit tests cover it.

- [ ] T111 [P] [A9] RED: unit (`SoftwareSystemTests.cs`) `EditDetails_WithANewId_RePointsLinksToAndFromTheOpenSystem`. Fails today: `EditDetails` doesn't touch links.
- [ ] T112 [A9] GREEN: re-point `LinkEnd.ForSystem(oldId)` ends to the new ID in `SoftwareSystem.EditDetails`, and set each external system's `SystemId`.
- [ ] T113 [P] [A9] RED: unit (`tests/Core/VizArchitect.Core.Tests/Editing/Changes/EditSystemDetailsChangeTests.cs`) `ApplyTo_WithANewId_AlsoWritesEveryExternalSystemFile`. Fails today: only component files are added.
- [ ] T114 [A9] GREEN: add the external system files in `EditSystemDetailsChange.FilesWritten`.
- [ ] T115 [P] [A9] RED: unit (`SystemMapperTests.cs`) `IdChangeOf_EditSystemDetailsWithANewId_IsKindSystem`. Fails today: `IdChangeOf` returns null for it.
- [ ] T116 [A9] GREEN: handle `EditSystemDetailsChange` in `SystemMapper.IdChangeOf` (expose its previous and new ID on the change).
- [ ] T117 [P] [A9] RED: unit (`WorldLevelViewModelTests.cs`) `Reload_AfterTheOpenSystemsIdChanges_SetsPreviousKeyOnItsBox`. Fails today: no ID change of kind `System` is read.
- [ ] T118 [A9] GREEN: set `PreviousKey` on the open system's box from an `ItemIdChange` of kind `System` in `WorldLevelViewModel`.
- [ ] T119 [A9] REFACTOR: tidy; run the Core and app unit suites.

## Phase 12: A10 — Keep external systems and system links in the folder (breakdown 2.3)

**Goal:** File → Save writes `external-systems/<id>.json` and the open system's links in
`system.json` (format 4); Open reads them back; older folders still open.
**Test on its own:** `JsonSystemFolderStore` against a `TempFolder`.

- [ ] T120 [P] [A10] RED: integration (`tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`) `Save_AnExternalSystem_WritesItsFileWithItsOwnerAndOutgoingLinks`. Fails today: the store can't place an external system file.
- [ ] T121 [P] [A10] RED: integration (`JsonSystemFolderStoreTests.cs`) `Save_TheSystemFile_ListsTheOpenSystemsOutgoingLinks_AtFormatVersionFour`. Fails today: `system.json` has no links and is version 3.
- [ ] T122 [P] [A10] RED: integration (`JsonSystemFolderStoreTests.cs`) `Load_AfterSave_RoundTripsExternalSystemsAndLinksBetweenSystems`. Fails today: external systems aren't read.
- [ ] T123 [P] [A10] RED: integration (`JsonSystemFolderStoreTests.cs`) `Load_AVersionThreeFolder_OpensWithNoExternalSystems`. **Guard test**: version 3 folders open today.
- [ ] T124 [P] [A10] RED: integration (`JsonSystemFolderStoreTests.cs`) `Load_AnExternalSystemFileOwnedByAnotherSystem_ThrowsNamingTheFile` and `Load_ALinkToASystemThatIsntThere_ThrowsNamingTheFile`. Fails today: external system files aren't read.
- [ ] T125 [A10] GREEN: add `src/Core/VizArchitect.Core/Storage/ExternalSystemFileDocument.cs` and `SystemLinkFileDocument.cs`; add optional `Integrations` to `SystemFileDocument.cs`; in `JsonSystemFolderStore.cs` set `FormatVersion` to 4, add `ExternalSystemsFolderName`, create the folder on save, place and serialize external system files and the system's links, and on load read external systems, resolve each `TargetSystem` ID to the open system or an external system, and pass both to `SoftwareSystem.Restore`, wrapping problems in `SystemFolderException` naming the file.
- [ ] T126 [A10] REFACTOR: split load and save helpers so no method needs scrolling; run the integration suite.

## Phase 13: Polish

- [ ] T127 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/services.md`, `service-level-diagram.md`, `external-dependencies.md`, `modules/VizArchitect.Core.md`, `modules/VizArchitect.Core.Api.md`, `modules/VizArchitect.Domain.Common.md`, `components/vizarchitect-app-desktop/components.md` and `components/vizarchitect-app-desktop/conventions.md`.
- [ ] T128 [P] Run `/mich-docs-init-domain-concept "External System" Map`, then apply the request's **Domain changes** to `docs/domain/map/system.md`, `map/actual-state.md`, `integration/integration.md`, `integration/integration-pattern.md`, `integration/source-integration-point.md`, `integration/target-integration-point.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl`.
- [ ] T129 Remove anything left unused by the refactors (search the repo for `BuildUnitRef`, the old `IntegrationRef` field names and the three-argument `LinkTargetsFor`), and check the working tree for stray files.
- [ ] T130 Run `dotnet test VizArchitect.sln`; every suite passes.
- [ ] T131 Hand check in the app with the `run` skill: open a system, click World, add two external systems, link the open system to one and that one back, rename one, remove one, save, reopen, and check the gray and light-blue boxes.

## Dependencies

```mermaid
flowchart LR
  S[Setup] --> F[Foundational]
  F --> A1[A1 World view]
  A1 --> A2[A2 Colors]
  A1 --> A3[A3 Add external system]
  A3 --> A4[A4 System points]
  A4 --> A5[A5 Link systems]
  A5 --> A6[A6 See and remove links]
  A5 --> A7[A7 Edit external system]
  A5 --> A8[A8 Remove external system]
  A5 --> A9[A9 Edit open system]
  A3 --> A10[A10 Save and open]
  A5 --> A10
  A6 --> P[Polish]
  A7 --> P
  A8 --> P
  A9 --> P
  A10 --> P
  A2 --> P
```

- A2 needs only A1's `IsExternal`.
- A5's empty-space path uses A3's add dialog.
- A7, A8 and A9 test link re-pointing and removal, so they need A5's system links.
- A10's round-trip test covers links between systems, so it waits for A5. Its external system file
  part could start right after A3.

## Parallel examples

| Action | Can run together |
|---|---|
| Setup | T001, T002 |
| A1 | T008, T010; then T013–T016; then T020–T022 |
| A2 | T025, T026, T027 |
| A3 | T030–T033; T036, T037; T042, T043 |
| A4 | T049, T052 |
| A5 | T057–T059; T062, T064; T067; T070, T071 |
| A6 | T074–T077; T080, T081 |
| A7 | T084, T086, T088; T091, T092 |
| A8 | T098, T100, T102; T105 |
| A9 | T111, T113, T115, T117 |
| A10 | T120–T124 |
| Polish | T127, T128 |

Across actions, A2 can run alongside A3, and A6–A9 alongside each other once A5 is done.

## Implementation strategy

1. **First increment: Setup, Foundational and A1.** The link refactor lands with every existing
   test still green, and the World breadcrumb and world view work against seeded data. This proves
   the new level, navigation and the API shape before any editing.
2. **A3 then A10's external system file part.** Users can add external systems and save them. Until
   A10 is done, saving after adding one fails, so don't ship between A3 and A10.
3. **A4 → A5 → A6.** The main new feature: link systems and see the links.
4. **A2, A7, A8, A9** in any order.
5. **Polish** last: docs, domain docs, the full suite, a hand check in the app.

## Report

- **Total tasks:** 131.
- **Per action:** Setup 3, Foundational 4, A1 17, A2 5, A3 19, A4 8, A5 17, A6 10, A7 14, A8 13,
  A9 9, A10 7, Polish 5.
- **Parallel opportunities:** most RED tasks in each action, listed above; A2 with A3; A6–A9
  together after A5.
- **How each action is tested on its own:** in each phase's "Test on its own" line.
- **Suggested first increment:** Setup + Foundational + A1.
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
- C1: the design has 10 flows (`see-world-view`, `ownership-colors`, `add-external-system`,
  `system-points`, `link-systems`, `see-and-remove-system-links`, `edit-external-system`,
  `remove-external-system`, `edit-open-system`, `save-and-open`); each is an action phase, A1–A10.
- C2: added T129 to remove `BuildUnitRef` and the old `IntegrationRef` fields everywhere, and T089
  for the `ItemIdChange` doc change. D1 (by ID) is T111–T116.
- C4: marked T026, T075, T077 and T123 as guard tests. The Setup and Foundational refactors change
  no behavior, so they end with suite runs (T003, T007) instead of RED tasks.
- C5: A9 has no headless UI test, because its When to use doesn't call for one: no menu, dialog or
  map content changes. Stated in A9's phase. A2's color check is a headless UI test, since what the
  map shows changed.
