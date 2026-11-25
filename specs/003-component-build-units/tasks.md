# Tasks: Add, edit and remove build units in a component

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

| Suite | Project(s) | Used here for |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | `CodePath`, `SoftwareSystem` build unit rules, the build unit change classes, `OpenSystem.CodePathFor`; every new or changed view model |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | `JsonSystemFolderStore` reading and writing `build-units/` and format version 2 |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | One main-path test per user action that changes a menu, a dialog or what the map shows: drill in, breadcrumbs, empty hint, add build unit, build unit menu |

Paths below are short: `Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Core/` =
`src/Core/VizArchitect.Core/`, `DesktopTests/` = `tests/Apps/VizArchitect.App.Desktop.Tests/`,
`UiTests/` = `tests/Apps/VizArchitect.App.Desktop.UiTests/`, `CoreTests/` =
`tests/Core/VizArchitect.Core.Tests/`, `IntTests/` = `tests/Core/VizArchitect.Core.IntegrationTests/`.

Before writing code, invoke the `mich-write-code` skill (AGENTS.md).

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` and record that every existing test passes before any change.

## Phase 2: Foundational

Two parts every action needs: the map split into level view models with one canvas keeping state
per level (D1, D2), and build units in Core's domain (D3). The first part changes no behavior: it
ends with the existing suites passing. The second is test-first.

### 2a. Map levels, no behavior change (D1, D2)

- [x] T002 Rename `Desktop/ViewModels/ComponentBoxViewModel.cs` to `Desktop/ViewModels/MapBoxViewModel.cs` (class `MapBoxViewModel`, property `ComponentId` → `Id`, typed `ItemId`); update every use in `Desktop/Map/MapCanvas.cs`, `Desktop/Map/BoxPlacements.cs`, `Desktop/ViewModels/SystemMapViewModel.cs`, `DesktopTests/Map/BoxPlacementsTests.cs`, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` and the UI tests (`UiTests/MapNavigationTests.cs`, `ComponentTests.cs`, `KeyboardTests.cs`, `ComponentMenuTests.cs`, `MapMenuTests.cs`, `OpenTests.cs`). Run `dotnet test VizArchitect.sln`.
  - *Changed:* `MapBoxViewModel`'s constructor takes an ID and a name instead of a `Component`, so build units can use it too.
- [x] T003 Create `Desktop/ViewModels/MapMenuItemViewModel.cs` (`Header`, `Command`) and the abstract `Desktop/ViewModels/MapLevelViewModel.cs` (`ObservableObject`: `Boxes`, `[ObservableProperty] SelectedBox`, abstract `MapMenuItems`, `BoxMenuItems`, `Depth`, `OpenBoxCommand`, `RemoveSelectedCommand`, abstract `Reload(ISystemChange?)`). Create `Desktop/ViewModels/SystemLevelViewModel.cs` (`Depth` 0) and move into it, unchanged, from `SystemMapViewModel.cs`: `AddComponent`, `EditComponent`, `RenameComponent`, `RemoveComponent` (also exposed as `RemoveSelectedCommand`), `SelectedComponent`, `PreviousKeyOf`, `ReloadBoxes`; build `MapMenuItems` (Add component) and `BoxMenuItems` (Edit, Rename, Remove) from `MapText`. `SystemMapViewModel` gets `Level` (a `SystemLevelViewModel`) and calls `Level.Reload(change)` from `OnOpenSystemChanged`. Move the component command tests from `DesktopTests/ViewModels/SystemMapViewModelTests.cs` to a new `DesktopTests/ViewModels/SystemLevelViewModelTests.cs`.
  - *Changed:* each level subscribes to `OpenSystem.Changed` itself (so it works on its own in tests) instead of `SystemMapViewModel` calling `Reload`; `OpenBoxCommand` is added in T020, where it first does something.
- [x] T004 Create `Desktop/Map/LevelScreenState.cs` (one `BoxPlacements` + one `MapViewport`). In `Desktop/Map/MapCanvas.cs` replace the `Boxes` and `SelectedBox` styled properties with `Level` (`MapLevelViewModel`); read boxes and selection from it (selection written back to `Level.SelectedBox`); keep a `ConditionalWeakTable<MapLevelViewModel, LevelScreenState>` and swap the current state when `Level` changes (a level never seen gets a new state); watch `Level.Boxes` for changes as `Boxes` was watched. `Viewport` returns the current state's viewport. In `Desktop/Views/SystemMapView.axaml` bind `Level="{Binding Level}"`, set `MapMenu` / `BoxMenu` `ItemsSource` to `Level.MapMenuItems` / `Level.BoxMenuItems` (item template: `Header`, `Command`), and bind Delete and Backspace to `Level.RemoveSelectedCommand`. Update the UI tests that read `map.Boxes` / `map.SelectedBox` / commands to go through `map.Level`, and find menu items by header (`MapText`) instead of `x:Name`.
  - *Changed:* menu entries get their header and command from a `ContextMenu > MenuItem` style; the `AddComponentMenuItem` name is replaced by `MapMenu` / `BoxMenu` names, and UI tests read the menus' realized `MenuItem`s.
- [x] T005 Guard test: Headless UI — run `UiTests/MapNavigationTests.cs` `Zoom_StaysWhenTheMapChangesAndResetsForAnotherSystem` (a new system brings a new level object, so a fresh state). Should pass unchanged.
- [x] T006 REFACTOR: Remove anything in `SystemMapViewModel.cs` left unused by T003 (fields, usings, `NotifyCanExecuteChangedFor` attributes); delete `ComponentBoxViewModel` leftovers repo-wide; run `dotnet test VizArchitect.sln`.

### 2b. Build units in Core's domain (D3)

- [x] T007 [P] RED: Unit — `CoreTests/Systems/CodePathTests.cs` `Parse_KeepsARelativePathWithForwardSlashes` (`src\Api\Api.csproj` → `src/Api/Api.csproj`), `Parse_RefusesARootedPath`, `Parse_RefusesAPathThatLeavesTheCodeLocation` (`../x`, `a/../../x`), `Parse_RefusesABlankPath`. Fails today: `CodePath` doesn't exist (compile error).
- [x] T008 GREEN: Create `Core/Systems/CodePath.cs`: sealed record with private constructor, `Value`, `Parse(string relativePath)` throwing `DomainRuleException` with user-facing messages. Makes T007 pass.
- [x] T009 [P] RED: Unit — `CoreTests/Systems/SoftwareSystemTests.cs` `AddBuildUnit_AddsItToItsComponent`, `AddBuildUnit_RefusesAnIdTakenInTheSameComponent`, `AddBuildUnit_RefusesANameTakenInTheSameComponentIgnoringCase`, `AddBuildUnit_AllowsTheSameIdAndNameInAnotherComponent`, `AddBuildUnit_RefusesABlankName`, `AddBuildUnit_RefusesAnUnknownComponent`. Fails today: `AddBuildUnit` and `BuildUnit` don't exist.
- [x] T010 GREEN: Create `Core/Systems/BuildUnit.cs` (immutable: `Id`, `Name`, `Description`, `CodePath?`, `ComponentId`). In `Core/Systems/Component.cs` add `BuildUnits` (read-only list, constructor argument defaulting to empty) and a copy method that returns the component with a new build unit list. In `Core/Systems/SoftwareSystem.cs` add `AddBuildUnit(componentId, id, name, description, codePath)` with a `RequireBuildUnitIsUnique` check like `RequireComponentIsUnique`, scoped to the component. Makes T009 pass.
- [x] T011 RED: Unit — `CoreTests/Systems/SoftwareSystemTests.cs` `EditComponent_KeepsItsBuildUnitsAndTheyFollowANewId` and `EditDetails_KeepsEveryComponentsBuildUnits`. Fails today: `EditComponent` and `MoveComponentsTo` build a new `Component` without its build units.
- [x] T012 GREEN: In `SoftwareSystem.EditComponent` and `MoveComponentsTo` carry each component's build units over, re-pointing their `ComponentId` on an ID change. Makes T011 pass.
- [x] T013 [P] RED: Unit — `CoreTests/Editing/Changes/BuildUnitChangeTests.cs` `AddBuildUnitChange_WritesTheBuildUnitsFile` (`FilesToWrite` is `ItemRef.ForBuildUnit(componentId, id)`), and `CoreTests/Editing/OpenSystemTests.cs` `Apply_AddBuildUnitChange_IsUnsavedWorkAndRaisesChangedWithIt`. Fails today: `AddBuildUnitChange` and `ItemRef.ForBuildUnit` don't exist.
  - *Changed:* the `OpenSystemTests` test is `Save_WritesTheFileOfAnAddedBuildUnit`: applying a change is already covered generically; the new behavior is that a save keeps a build unit's file in its writes.
- [x] T014 GREEN: In `Core/Storage/ItemRef.cs` add `ForBuildUnit(componentId, buildUnitId)`, `BuildUnitId`, `IsBuildUnit` (component refs keep `ComponentId`; a build unit ref has both). Create `Core/Editing/Changes/AddBuildUnitChange.cs`. In `Core/Editing/OpenSystem.cs` make `ExistsNow` find build unit refs in their component. Makes T013 pass.
- [x] T015 REFACTOR: Tidy `SoftwareSystem.cs` (shared "find the component" helper for component and build unit methods); run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - *Changed:* nothing to tidy: `IndexOfComponent` already serves both the component and build unit methods.

## Phase 3: A1 Drill into a component ([flow](architecture/vizarchitect-app-desktop/flows/drill-into-component.md), request 1, 1.1, 1.5, 1.8, 1.9; D1, D2)

**Goal:** double-clicking a component, or picking Open in its menu, shows a level with a box per
build unit. **Test on its own:** add a component and (through the view model) a build unit,
double-click the component, see the build unit's box.

- [x] T016 [P] [A1] RED: Unit — `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `Boxes_AreItsComponentsBuildUnits` and `Boxes_ReloadWhenABuildUnitIsAdded` (apply an `AddBuildUnitChange` through `OpenSystem`). Fails today: `ComponentLevelViewModel` doesn't exist.
- [x] T017 [P] [A1] RED: Unit — `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `OpenBoxCommand_CannotRun` (nothing below build units yet) and `Depth_IsOne`. Fails today: `ComponentLevelViewModel` doesn't exist.
- [x] T018 [P] [A1] RED: Unit — `DesktopTests/ViewModels/SystemLevelViewModelTests.cs` `OpenBoxCommand_OpensThatComponentsLevel` (afterwards `map.Level` is a `ComponentLevelViewModel` for that component) and `BoxMenuItems_AreOpenEditRenameRemove`. Fails today: `OpenBoxCommand` on the System level does nothing and there's no Open item.
- [x] T019 [P] [A1] RED: Unit — `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `OpenComponent_ReusesTheSameLevelWhenOpenedAgain`. Fails today: `OpenComponent` doesn't exist.
- [x] T020 [A1] GREEN: Create `Desktop/ViewModels/ComponentLevelViewModel.cs` (`ComponentId`, `Depth` 1, boxes from the component's `BuildUnits`, `OpenBoxCommand` with `CanExecute` false, `PreviousKeyOf` for an `EditBuildUnitChange` left for A6). In `SystemMapViewModel.cs` add `OpenComponent(ItemId)` with a `Dictionary<ItemId, ComponentLevelViewModel>` cache and set `Level`; reload the current level on `Changed`. Give `SystemLevelViewModel` an open callback from `SystemMapViewModel`, an `OpenBoxCommand` that calls it, and the Open menu item first in `BoxMenuItems`. Add `MapText.Open`. Makes T016–T019 pass.
  - *Changed:* `SystemLevelViewModel` takes the open callback as a constructor argument and has an `OpenSelectedComponent` command for the menu's Open. `ComponentLevelViewModel.RemoveBuildUnit` starts as a no-op so `RemoveSelectedCommand` has something to bind to; T063 fills it in.
- [x] T021 [A1] RED: Headless UI — `UiTests/DrillDownTests.cs` `DoubleClickAComponent_ShowsItsBuildUnits`: add a component and a build unit (through `OpenSystem.Apply`), double-click the component's box; assert the canvas's `Level` is the component level and `LaidOutBoxes` holds the build unit's key, and the title has no new `*`. Fails today: the canvas doesn't handle a double-click.
  - *Changed:* `UiTests/ComponentMenuTests.cs`'s rename test now expects Open first in the component menu.
- [x] T022 [A1] Guard test: Headless UI — `UiTests/DrillDownTests.cs` `RightClickAComponent_Open_ShowsItsLevel`: right-click the box; assert the menu's items are Open, Edit, Rename, Remove; click Open; assert the component level shows. Should pass once T020 is in: the menu is built from `Level.BoxMenuItems` (T004), and T020 adds Open to it.
- [x] T023 [A1] GREEN: In `Desktop/Map/MapCanvas.cs` add a `BoxOpenCommand` styled property (`ICommand`) and run it with the box under the pointer on a double-tap; bind it in `SystemMapView.axaml` to `Level.OpenBoxCommand`. Makes T021 pass.
  - *Changed:* the double-click is read from the press's `ClickCount` in `OnPointerPressed` rather than a separate double-tap event, so all press handling stays in one place.
- [x] T024 [A1] REFACTOR: Share the box-building loop between `SystemLevelViewModel` and `ComponentLevelViewModel` in `MapLevelViewModel` if it's the same shape; run the desktop unit and UI suites.
  - *Changed:* nothing shared: the two loops read different item types and are four lines each.

## Phase 4: A2 Breadcrumbs and going back up ([flow](architecture/vizarchitect-app-desktop/flows/back-to-system-level.md), request 1.3, 1.4, 1.6, 1.7; D2)

**Goal:** breadcrumbs show where you are and take you back; going down starts at the starting
view, going back up restores the view. **Test on its own:** zoom on the System level, drill in,
click the system breadcrumb, see the System level at the same zoom.

- [x] T025 [P] [A2] RED: Unit — `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `Breadcrumbs_OnTheSystemLevel_AreJustTheSystem`, `Breadcrumbs_InAComponent_AreTheSystemThenTheComponent` (last `IsCurrent`), `GoToSystemLevel_ShowsTheSystemLevel`, `Breadcrumbs_FollowASystemRename`. Fails today: `Breadcrumbs` and `GoToSystemLevelCommand` don't exist.
- [x] T026 [A2] GREEN: Create `Desktop/ViewModels/BreadcrumbViewModel.cs` (`Text`, `Command`, `IsCurrent`). In `SystemMapViewModel.cs` add `Breadcrumbs`, rebuilt when `Level` changes and on `Changed`, and `GoToSystemLevelCommand`. Makes T025 pass.
  - *Changed:* the component breadcrumb's command is a plain `RelayCommand` that opens that component; the system breadcrumb uses `GoToSystemLevelCommand`.
- [x] T027 [A2] RED: Headless UI — `UiTests/BreadcrumbTests.cs` `ClickTheSystemBreadcrumb_GoesBackWithTheViewAsItWas`: zoom and pan on the System level, drill in, assert zoom 1; click the system breadcrumb; assert the System level shows with the earlier zoom and pan. Fails today: there's no breadcrumbs row.
- [x] T028 [A2] RED: Headless UI — `UiTests/BreadcrumbTests.cs` `OpenTheSameComponentAgain_StartsAtTheStartingViewAndKeepsItsBoxes`: drill in, drag a build unit box, zoom in, go back, drill in again; assert zoom 1 and the dragged box where it was dropped. Fails today: the canvas restores the component level's saved view.
- [x] T029 [A2] Guard test: Headless UI — `UiTests/BreadcrumbTests.cs` `NewSystemWhileInAComponent_ShowsTheNewSystemsLevel` (File → New system from a component level shows the new system's System level at zoom 1). Should pass once T030 is in: a new system is a new `SystemMapViewModel`.
- [x] T030 [A2] GREEN: In `Desktop/Views/SystemMapView.axaml` add a breadcrumbs row above the map (an `ItemsControl` of buttons bound to `Breadcrumbs`, separated by `›`, the current one not clickable), with a name constant in `SystemMapView.axaml.cs`. In `Desktop/Map/MapCanvas.cs`, when `Level` changes to a level with a greater `Depth` than the previous one, `Reset()` that level's viewport. Makes T027–T029 pass.
  - *Changed:* the separator is shown after each non-current breadcrumb. `UiTests/MapMenuTests.cs` `ButtonRow_HasOnlyEditSystemAndCodeLocation` now skips the buttons inside the breadcrumbs.
- [x] T031 [A2] REFACTOR: Name the breadcrumb separator in `MapText`; run the desktop unit and UI suites.
  - *Changed:* the separator was named in `MapText` as part of T030.

## Phase 5: A3 Empty-map hint ([flow](architecture/vizarchitect-app-desktop/flows/empty-level-hint.md), request 1.2, 1.2.1)

**Goal:** a level with no boxes shows a hint saying how to add one, on both levels. **Test on its
own:** start a new system, see "Right-click to add a component"; drill into a new component, see
"Right-click to add a build unit".

- [x] T032 [P] [A3] RED: Unit — `DesktopTests/ViewModels/SystemLevelViewModelTests.cs` `EmptyHint_IsTheAddComponentHint` and `IsEmpty_IsFalseOnceAComponentIsAdded`; `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `EmptyHint_IsTheAddBuildUnitHint` and `IsEmpty_IsFalseOnceABuildUnitIsAdded`. Fails today: `EmptyHint` and `IsEmpty` don't exist.
- [x] T033 [A3] GREEN: Add `MapText.EmptySystemHint` and `MapText.EmptyComponentHint`; add `EmptyHint` (abstract) and `IsEmpty` (raised after `Reload`) to `MapLevelViewModel` and the two levels. Makes T032 pass.
- [x] T034 [A3] RED: Headless UI — `UiTests/EmptyHintTests.cs` `EmptySystemLevel_ShowsTheHint` and `EmptyComponentLevel_ShowsTheHintAndRightClickStillOpensTheMenu`. Fails today: the view has no hint.
- [x] T035 [A3] GREEN: In `Desktop/Views/SystemMapView.axaml` add a `TextBlock` over the canvas (`Text` = `Level.EmptyHint`, `IsVisible` = `Level.IsEmpty`, `IsHitTestVisible="False"`, centered), with a name constant. Makes T034 pass.
- [x] T036 [A3] REFACTOR: Run the desktop unit and UI suites.

## Phase 6: A4 Add a build unit ([flow](architecture/vizarchitect-app-desktop/flows/add-build-unit.md), request 2, 2.1, 2.2, 3)

**Goal:** right-click empty space on a component level, Add build unit, fill in ID, name,
description and an optional code path (typed or browsed), and the box appears where you
right-clicked. **Test on its own:** set a code location, drill in, add a build unit with a code
path inside it, see the box and the relative code path on the build unit.

- [x] T037 [P] [A4] RED: Unit — `CoreTests/Editing/OpenSystemTests.cs` `CodePathFor_AFullPathInsideTheCodeLocation_IsMadeRelative`, `CodePathFor_ARelativePath_IsKept`, `CodePathFor_APathOutsideTheCodeLocation_IsRefused`, `CodePathFor_WithNoCodeLocation_IsRefused`, `CodePathFor_APathThatDoesNotExist_IsAccepted`. Fails today: `CodePathFor` doesn't exist.
- [x] T038 [A4] GREEN: Add `CodePathFor(string text)` to `Core/Editing/OpenSystem.cs`: no `CodeLocation` → `DomainRuleException`; a rooted path → `Path.GetRelativePath(CodeLocation, text)`; then `CodePath.Parse`. Makes T037 pass.
- [x] T039 [P] [A4] RED: Unit — `DesktopTests/ViewModels/CodePathFieldViewModelTests.cs` `BrowseFile_PutsThePickedPathInTheBox`, `BrowseFolder_PutsThePickedPathInTheBox`, `Browse_StartsInTheCodeLocation`, `Browse_WhenBackedOut_KeepsTheText`, `CanBrowse_IsFalseWithNoCodeLocation`. Fails today: `CodePathFieldViewModel` and `IDialogService.PickCodeFile` don't exist.
- [x] T040 [A4] GREEN: In `Desktop/Dialogs/IDialogService.cs` add `PickCodeFile(string? startFolder)` and give `PickCodeFolder` a `startFolder` argument; update `AvaloniaDialogService.cs` (file picker via `StorageProvider.OpenFilePickerAsync`, both starting in the folder), `CodeLocationDialogViewModel.Browse` (passes null), and `DesktopTests/Fakes/ScriptedDialogService.cs` (queued file picks, recorded start folders). Create `Desktop/ViewModels/CodePathFieldViewModel.cs` (`Text`, `CanBrowse`, `BrowseFileCommand`, `BrowseFolderCommand`). Makes T039 pass.
  - *Changed:* instead of a start folder on `PickCodeFolder` plus `PickCodeFile`, `IDialogService` gets `PickBuildUnitFile(startFolder)` and `PickBuildUnitFolder(startFolder)` with their own titles, since `PickCodeFolder`'s title is about the system's code location. `PickCodeFolder` and the Code location dialog are unchanged. The fake's hooks are `AnswerBuildUnitFile`, `AnswerBuildUnitFolder` and `BuildUnitPickerStartFolders`.
- [x] T041 [P] [A4] RED: Unit — `DesktopTests/ViewModels/BuildUnitDialogViewModelTests.cs` `ForAdd_Accept_AddsTheBuildUnitWithItsRelativeCodePath`, `ForAdd_BlankCodePath_AddsItWithoutOne`, `ForAdd_CodePathOutsideTheCodeLocation_StaysOpenWithTheReason`, `ForAdd_TakenId_StaysOpenWithTheReason`, `ForAdd_Title_IsAddBuildUnit`. Fails today: `BuildUnitDialogViewModel` doesn't exist.
- [x] T042 [A4] GREEN: Create `Desktop/ViewModels/BuildUnitDialogViewModel.cs` (derives `ItemDetailsDialogViewModel`; `ForAdd(openSystem, componentId, dialogs)`; holds a `CodePathFieldViewModel`; `Accept` parses the ID, turns a non-blank code path into a `CodePath` with `OpenSystem.CodePathFor`, applies `AddBuildUnitChange`). Add `DialogText.AddBuildUnitTitle`, `CodePathLabel`, `BrowseFile`, `BrowseFolder`. Makes T041 pass.
  - *Changed:* the blank-or-code-path conversion is an `internal static CodePathOf` on `BuildUnitDialogViewModel`, for reuse by `CodePathDialogViewModel`.
- [x] T043 [P] [A4] RED: Unit — `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `MapMenuItems_AreOnlyAddBuildUnit` and `AddBuildUnitCommand_ShowsTheAddBuildUnitDialog` (scripted dialog answers; afterwards the component has the build unit). Fails today: the component level has no menu items or add command.
- [x] T044 [A4] GREEN: Add `AddBuildUnit` and `MapMenuItems` to `ComponentLevelViewModel.cs`; add `MapText.AddBuildUnit`. Makes T043 pass.
- [x] T045 [A4] RED: Headless UI — `UiTests/BuildUnitTests.cs` `RightClickEmptySpace_AddBuildUnit_PutsTheBoxWhereYouClicked`: set a code location, drill into a component, right-click empty space; assert one item, Add build unit; click it; fill the `BuildUnitDialog`'s ID, name and code path boxes and click OK; assert the new box's top-left is the right-click map point and the build unit's code path is relative. Fails today: there's no `BuildUnitDialog`, and `AvaloniaDialogService` throws for `BuildUnitDialogViewModel`.
  - *Changed:* split in two: `RightClickEmptySpace_AddBuildUnit_PutsTheBoxWhereYouClicked` drives the map with a scripted dialog answer (it passes once T044 is in), and `BuildUnitDialog_TypeTheDetailsAndOk_AddsTheBuildUnit` shows the real window through `AvaloniaDialogService`, types into it and clicks OK. The second failed for the stated reason (no `BuildUnitDialog`).
- [x] T046 [A4] GREEN: Create `Desktop/Views/CodePathField.axaml(.cs)` (user control: text box, Browse file…, Browse folder…, enabled by `CanBrowse`) and `Desktop/Views/BuildUnitDialog.axaml(.cs)` (inherits `RuleCheckedDialog`; ID, name, description, `CodePathField`; name constants); map `BuildUnitDialogViewModel` → `BuildUnitDialog` in `AvaloniaDialogService.CreateDialogFor`. Makes T045 pass.
  - *Changed:* `AvaloniaDialogService` checks `BuildUnitDialogViewModel` before `ItemDetailsDialogViewModel`, which it derives from.
- [x] T047 [A4] REFACTOR: Run the Core unit suite and the desktop unit and UI suites.
  - *Changed:* the UI test finds the dialog's text boxes by their name constants.

## Phase 7: A5 Save and open build units ([flow](architecture/vizarchitect-app-desktop/flows/save-and-open-build-units.md), request 6; D4)

**Goal:** File → Save writes each build unit to `build-units/<component-id>.<build-unit-id>.json`
in format version 2, and opening the folder brings them back. **Test on its own:** save a system
with a build unit to a temporary folder, open it again, find the build unit in its component.

- [x] T048 [P] [A5] RED: Unit — `CoreTests/Systems/SoftwareSystemTests.cs` `Restore_PutsBuildUnitsInTheirComponents` and `Restore_RefusesBuildUnitsThatBreakARule` (two with one ID in one component). Fails today: `Restore` ignores build units (components are re-added without them).
- [x] T049 [A5] GREEN: In `SoftwareSystem.Restore` add each component's build units through `AddBuildUnit` after the component. Makes T048 pass.
- [x] T050 [P] [A5] RED: Integration — `IntTests/Storage/JsonSystemFolderStoreTests.cs` `Save_WritesEachBuildUnitToItsOwnFile` (`build-units/billing.api.json` holds `id`, `name`, `description`, `codePath`, `componentId`), `Save_WritesFormatVersion2`, `Load_ReadsBuildUnitsBackIntoTheirComponents`, `Load_OpensAVersion1FolderWithNoBuildUnits`. Fails today: the store doesn't know build units and throws on a build unit `ItemRef`.
  - *Changed:* `Load_OpensAVersion1FolderWithNoBuildUnits` passed before T052 (version 1 was current); it's a guard for the version bump.
- [x] T051 [P] [A5] RED: Integration — `IntTests/Storage/JsonSystemFolderStoreTests.cs` `Load_RefusesABuildUnitFileWhoseNameDoesNotMatchItsData`, `Load_RefusesABuildUnitWhoseComponentIsMissing`, `Load_RefusesABuildUnitWithABadCodePath`, each a `SystemFolderException` naming the file. Fails today: build unit files aren't read.
  - *Changed:* the three refusals are one theory, `Load_RefusesABadBuildUnitFile_NamingIt`, with a case each for a name that doesn't match the data, a missing component, and a code path that leaves the code location.
- [x] T052 [A5] GREEN: Create `Core/Storage/BuildUnitFileDocument.cs`. In `Core/Storage/JsonSystemFolderStore.cs` set `FormatVersion = 2`, add `BuildUnitsFolderName`, create the folder on save, name build unit files `<component-id>.<build-unit-id>.json` in `FilePathOf`, serialize a build unit in `SerializeItem`, and load `build-units/*.json` after components (check the name against the data, the component exists, parse IDs and code path through the existing error wrapping). Makes T050–T051 pass.
  - *Changed:* the existing `Save_WritesSystemJsonWith…` test now checks `formatVersion` against `JsonSystemFolderStore.FormatVersion` instead of a literal 1.
- [x] T053 [A5] REFACTOR: Split `JsonSystemFolderStore.Load` so each item kind loads in its own method; run the Core unit and integration suites.
  - *Changed:* nothing to split: components and build units already load in their own methods (`LoadComponents`, `AddBuildUnits`).

## Phase 8: A6 Right-click a build unit: Edit, Rename, Edit Code, Remove ([flow](architecture/vizarchitect-app-desktop/flows/build-unit-right-click-menu.md), request 4)

**Goal:** a build unit's menu edits all its details, renames it, changes only its code path, or
removes it after asking. **Test on its own:** right-click a build unit, use each item, see the
change on the map and as unsaved work.

- [x] T054 [P] [A6] RED: Unit — `CoreTests/Systems/SoftwareSystemTests.cs` `EditBuildUnit_ChangesItsDetails`, `EditBuildUnit_RefusesAnIdOrNameTakenInTheSameComponent`, `RemoveBuildUnit_RemovesIt`, `RemoveBuildUnit_RefusesAnUnknownBuildUnit`. Fails today: the methods don't exist.
- [x] T055 [A6] GREEN: Add `EditBuildUnit` and `RemoveBuildUnit` to `Core/Systems/SoftwareSystem.cs`. Makes T054 pass.
- [x] T056 [P] [A6] RED: Unit — `CoreTests/Editing/Changes/BuildUnitChangeTests.cs` `EditBuildUnitChange_WithANewId_WritesTheNewFileAndDeletesTheOld`, `EditBuildUnitChange_ExposesComponentIdCurrentIdAndId`, `RemoveBuildUnitChange_DeletesItsFile`. Fails today: the classes don't exist.
- [x] T057 [A6] GREEN: Create `Core/Editing/Changes/EditBuildUnitChange.cs` and `RemoveBuildUnitChange.cs`. Makes T056 pass.
- [x] T058 [A6] REFACTOR: Run `dotnet test tests/Core/VizArchitect.Core.Tests`.
- [x] T059 [P] [A6] RED: Unit — `DesktopTests/ViewModels/BuildUnitDialogViewModelTests.cs` `ForEdit_IsFilledInAndAppliesEveryDetail` (title Edit build unit, code path shown). Fails today: `ForEdit` doesn't exist.
- [x] T060 [P] [A6] RED: Unit — `DesktopTests/ViewModels/RenameBuildUnitDialogViewModelTests.cs` `Accept_ChangesIdAndNameAndKeepsDescriptionAndCodePath`. Fails today: the class doesn't exist.
- [x] T061 [P] [A6] RED: Unit — `DesktopTests/ViewModels/CodePathDialogViewModelTests.cs` `Accept_ChangesOnlyTheCodePath`, `Accept_BlankClearsTheCodePath`, `Accept_OutsideTheCodeLocation_StaysOpenWithTheReason`. Fails today: the class doesn't exist.
- [x] T062 [P] [A6] RED: Unit — `DesktopTests/ViewModels/ComponentLevelViewModelTests.cs` `BoxMenuItems_AreEditRenameEditCodeRemove`, `RemoveBuildUnit_AsksFirstThenRemovesIt`, `RemoveBuildUnit_Cancelled_KeepsIt`, `Reload_GivesARenamedBuildUnitItsPreviousKey`. Fails today: the component level has no box menu or build unit commands.
- [x] T063 [A6] GREEN: Create `Desktop/ViewModels/RenameDialogViewModel.cs` (abstract base with `Title`, `IdText`, `Name`) and make `RenameComponentDialogViewModel` derive it; create `RenameBuildUnitDialogViewModel.cs` and `CodePathDialogViewModel.cs` (derives `RuleCheckedDialogViewModel`, holds a `CodePathFieldViewModel`); add `BuildUnitDialogViewModel.ForEdit` applying `EditBuildUnitChange`; in `ComponentLevelViewModel.cs` add `EditBuildUnit`, `RenameBuildUnit`, `EditCode`, `RemoveBuildUnit` (also `RemoveSelectedCommand`), `BoxMenuItems`, and `PreviousKeyOf` reading `EditBuildUnitChange`. Add `MapText.EditCode` and `DialogText.EditBuildUnitTitle`, `RenameBuildUnitTitle`, `EditCodeTitle`, `RemoveBuildUnitTitle`, `RemoveBuildUnitQuestionFormat`. Makes T059–T062 pass.
  - *Changed:* the build unit menu's text is its own `MapText` constants (`EditBuildUnit`, `RenameBuildUnit`, `EditCode`, `RemoveBuildUnit`) rather than reusing the component ones. `CodePathDialogViewModel` reuses `BuildUnitDialogViewModel.CodePathOf`.
- [x] T064 [A6] RED: Headless UI — `UiTests/BuildUnitMenuTests.cs` `RightClickABuildUnit_ShowsEditRenameEditCodeRemove`, `EditCode_ChangesTheCodePath` (through the `CodePathDialog` window), `Rename_UsesTheRenameDialog`, `Remove_AsksThenRemovesTheBox`. Fails today: there's no `CodePathDialog`, and `RenameDialog` is typed to `RenameComponentDialogViewModel`, so `AvaloniaDialogService` can't show the new view models.
  - *Changed:* the menu-items and remove tests drive the map with scripted answers and pass once T063 is in; the Edit Code and Rename tests show the real windows through `AvaloniaDialogService` and failed for the stated reason.
- [x] T065 [A6] GREEN: Create `Desktop/Views/CodePathDialog.axaml(.cs)` (inherits `RuleCheckedDialog`, holds a `CodePathField`); change `RenameDialog.axaml`'s `x:DataType` to `RenameDialogViewModel`; map `CodePathDialogViewModel` → `CodePathDialog` and `RenameDialogViewModel` → `RenameDialog` in `AvaloniaDialogService.CreateDialogFor`. Makes T064 pass.
- [x] T066 [A6] REFACTOR: Run the desktop unit and UI suites, including the existing `UiTests/ComponentMenuTests.cs` rename tests.

## Phase 9: A7 Remove the selected build unit with Delete or Backspace ([flow](architecture/vizarchitect-app-desktop/flows/keyboard-remove-build-unit.md), request 5)

**Goal:** Delete or Backspace on a selected build unit asks, then removes it. **Test on its own:**
click a build unit, press Delete, confirm.

- [x] T067 [A7] Guard test: Headless UI — `UiTests/KeyboardTests.cs` `DeleteOnASelectedBuildUnit_AsksThenRemovesIt` and `BackspaceWithNothingSelectedInAComponent_DoesNothing`. Should pass once A6 is in: the keys are bound to `Level.RemoveSelectedCommand` (T004), which the component level runs as `RemoveBuildUnit` (T063).
  - *Changed:* the first test is a theory, `RemoveKey_OnASelectedBuildUnit_AsksThenRemovesIt`, covering Delete and Backspace like the component test. Both passed as expected.

## Phase 10: A8 A component's build units follow it ([flow](architecture/vizarchitect-app-desktop/flows/component-changes-cascade.md), request 7; D3)

**Goal:** removing a component removes its build units (and their files at the next save); a
component ID change keeps them, renames their files, and keeps their level's box positions.
**Test on its own:** remove a component with build units, save, check the `build-units/` files are
gone.

- [x] T068 [A8] Guard test: Unit — `CoreTests/Systems/SoftwareSystemTests.cs` `RemoveComponent_RemovesItsBuildUnits`. Should pass: the build units are on the removed component (D3).
  - *Changed:* the test re-adds a component with the same ID after removing it, to show the build units didn't come back.
- [x] T069 [P] [A8] RED: Unit — `CoreTests/Editing/Changes/ComponentChangeTests.cs` `RemoveComponentChange_DeletesItsBuildUnitsFiles` and `EditComponentChange_WithANewId_WritesItsBuildUnitsUnderTheNewIdAndDeletesTheOld`. Fails today: both changes only name the component's own file.
- [x] T070 [A8] GREEN: In `Core/Editing/Changes/RemoveComponentChange.cs` and `EditComponentChange.cs` work out the build unit files in `ApplyTo` from the system's state (as `EditSystemDetailsChange` does). Makes T069 pass.
- [x] T071 [P] [A8] RED: Unit — `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `RemovingAComponent_DropsItsLevel` (opening a re-added component of that ID gives a new level) and `ChangingAComponentsId_KeepsItsLevelUnderTheNewId` (same level object, `ComponentId` updated). Fails today: the cache isn't touched on `Changed`.
- [x] T072 [A8] GREEN: In `SystemMapViewModel.OnOpenSystemChanged` drop cached levels whose component is gone and re-key on an `EditComponentChange` with a new ID, calling a new `ComponentLevelViewModel.FollowIdChange(newId)`. Makes T071 pass.
  - *Changed:* if the level being shown belongs to a removed component, the map goes back to the System level (removing is only offered on the System level today, so this is a safeguard).
- [x] T073 [A8] REFACTOR: Run the Core unit suite and the desktop unit suite.

## Phase 11: A9 The Component level works like the System level ([flow](architecture/vizarchitect-app-desktop/flows/component-level-pattern.md), request 2.3, 8)

**Goal:** pan, zoom, dragging, File shortcuts and the system buttons work while in a component.
**Test on its own:** in a component, pan, zoom, drag a box, press Ctrl+S, open Code location.

- [x] T074 [A9] Guard test: Headless UI — `UiTests/MapNavigationTests.cs` `InAComponent_PanZoomAndDragWork` and `UiTests/BuildUnitTests.cs` `InAComponent_EditSystemAndCodeLocationButtonsWork` (setting a code location from a component level, then Add build unit has Browse enabled). Should pass: the canvas and buttons don't depend on the level.
  - *Changed:* the buttons test also renames the system from the Component level and checks the breadcrumbs follow. Both passed as expected.

## Phase 12: Polish

- [x] T075 [P] Run `/mich-docs-init-domain-concept "Build Unit" Map`, then apply the request's **Domain changes** to `docs/domain/map/component.md`, `docs/domain/storage/code-location.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl`, filling **In code** from what was built.
  - *Changed:* no Confluence space (confirmed by the user). The ontology gets `:BuildUnit`, `:hasBuildUnits` (Component → Build Unit) and `:hasCodeInCodeLocation` (Build Unit → Code Location), and Component's comment now matches the README.
- [x] T076 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/` (services, external dependencies, the desktop component docs, the Core module doc), matching names to what was built.
  - *Changed:* applied with the built names: `IDialogService.PickBuildUnitFile` / `PickBuildUnitFolder` (not a start folder on `PickCodeFolder`), the double-click from `ClickCount`, levels subscribing to `Changed` themselves, and `RenameDialogViewModel` as the rename base.
- [x] T077 [P] Search the repo for references to removed names (`ComponentBoxViewModel`, `SystemMapViewModel.AddComponentCommand` and the other moved commands, `MapCanvas.Boxes`, `AddComponentMenuItem`) and remove what's dead.
  - *Changed:* one stale `ComponentBoxViewModel.PreviousKey` in the desktop conventions doc was renamed to `MapBoxViewModel.PreviousKey`.
- [x] T078 Run `dotnet test VizArchitect.sln`; all pass.
- [x] T079 Run the app (`dotnet run --project src/Apps/VizArchitect.App.Desktop`): new system, add a component, drill in, set a code location, add a build unit by browsing, edit its code, save, reopen; confirm the hints, breadcrumbs and view restore behave as the request says.
  - *Changed:* the app was launched with `dotnet run` and ran without errors until stopped after 20 seconds. The hands-on click-through (drill in, add with Browse, edit code, save, reopen) couldn't be done from this session; the same flows are covered by the headless UI and integration tests, and a manual pass is left to the user.

## Dependencies

```text
Setup → Foundational (2a map levels, 2b Core domain; 2a and 2b are independent)
  → A1 Drill in → A2 Breadcrumbs → A3 Empty hint
              ↘ A4 Add build unit → A5 Save/open → A6 Build unit menu → A7 Keyboard (guard)
A1 + 2b → A8 Cascade (Core part only needs 2b)
A2 + A4 → A9 Pattern (guards) → Polish
```

- A1 before everything on the Component level: it creates `ComponentLevelViewModel`.
- A4 before A5: a saved build unit needs a way in. A5 before A6, so Edit and Remove are saved
  correctly the first time they're shipped.
- A8's Core tasks (T068–T070) can start any time after 2b.

## Parallel examples

- **Foundational:** 2a (T002–T006) and 2b (T007–T015) side by side; T007, T009, T013 together.
- **A1:** T016–T019 together (separate test classes).
- **A4:** T037 (Core), T039 and T041 (desktop view models) together; T038 alongside T040.
- **A5:** T048 (unit) with T050–T051 (integration).
- **A6:** T054 and T056 (Core) with T059–T062 (desktop view models).
- **A8:** T069 (Core) with T071 (desktop).
- **Polish:** T075, T076, T077 together.

## Implementation strategy

1. **Smallest useful increment:** Setup, Foundational, A1, A2, A3. You can drill into a component
   and come back, with hints on both levels. Nothing new is saved yet, so it's safe to ship on its
   own (there's no way to add a build unit, so every component level shows the hint).
2. Then A4 and A5 together: build units can be added and are saved. Don't ship A4 without A5, or
   saving a build unit would fail.
3. Then A6 and A7: edit, rename, edit code and remove.
4. Then A8: removing or re-IDing a component keeps the folder tidy. Ship with A6 at the latest.
5. Then A9 and Polish.

## Summary

| Action | Tasks |
|---|---|
| Setup | 1 |
| Foundational | 14 |
| A1 Drill in | 9 |
| A2 Breadcrumbs | 7 |
| A3 Empty hint | 5 |
| A4 Add build unit | 11 |
| A5 Save/open | 6 |
| A6 Build unit menu | 13 |
| A7 Keyboard remove | 1 |
| A8 Cascade | 6 |
| A9 Pattern | 1 |
| Polish | 5 |
| **Total** | **79** |

No test suite's **When to use** is missing or `TBD`.

## Completion checks

Re-run after implementation, against the task list as built.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking (planning):**
- C2: `LevelScreenState`, `MapMenuItemViewModel` and the dialog service's start folder had no task;
  added to T003, T004 and T040. `ItemRef.IsBuildUnit` and `OpenSystem.ExistsNow` added to T014.
- C4: Foundational 2a is a pure refactor (no RED); it ends with the full suite (T006) and a guard
  test (T005). A7, A9, T022 and T068 are guard tests.
- C5: `SoftwareSystem.Restore` (T048) is a unit test and the store's file reading is integration
  (T050–T051). A5 and A8 change no screen, so they have no UI test.

**Changed during implementation (still passing C1–C5):**
- C2: the design's `IDialogService.PickCodeFile` and start folder on `PickCodeFolder` were built as
  `PickBuildUnitFile` / `PickBuildUnitFolder` with their own titles (T040), so the Code location
  dialog is unchanged. `RenameDialogViewModel` (design) is built as planned; `MapBoxViewModel`
  takes an ID and name (T002).
- C4: T045 was split into a map-flow test (passes after T044) and a real-window test that failed
  for its stated reason. In T064 the menu and remove tests pass after T063; the Edit Code and
  Rename window tests failed for their stated reason. T050's version-1 test is a guard.
- C4: T079 (manual run) only confirmed the app starts; the hands-on walk-through is left to the
  user, with the same flows covered by headless UI and integration tests.
