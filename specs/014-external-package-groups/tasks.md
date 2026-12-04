# Tasks: package groups, multi-selection and change toasts

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (decisions D1–D5).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <project> --filter "FullyQualifiedName~<Class>.<Test>"` |
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Core integration tests | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests` |
| Desktop view model tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Desktop headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| CLI tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Performance (Release, on demand) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites, from each suite's **When to use**: **unit** (Core/Domain.Common class logic, desktop view
models, CLI commands and output), **integration** (Core `Storage/`), **UI** (each user action that
adds or changes a menu item, dialog or what the map shows), **performance** (operations that could
slow large systems). Test names follow `Method_WhatHappens` with `// Given / // When / // Then`.

Paths: `src/Core/VizArchitect.Core/` = **Core**, `src/Core/VizArchitect.Core.Api/` = **Api**,
`src/Core/VizArchitect.Domain.Common/` = **Common**, `src/Apps/VizArchitect.App.Desktop/` =
**Desktop**, `src/Apps/VizArchitect.App.Cli/` = **Cli**, `tests/Core/VizArchitect.Core.Tests/` =
**CoreTests**, `tests/Core/VizArchitect.Core.IntegrationTests/` = **CoreIT**,
`tests/Apps/VizArchitect.App.Desktop.Tests/` = **DeskTests**, `tests/Apps/VizArchitect.App.Desktop.UiTests/`
= **UiTests**, `tests/Apps/VizArchitect.App.Cli.Tests/` = **CliTests**, `tests/Apps/VizArchitect.App.Fakes/` = **Fakes**.

---

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` on `main` and note any test already failing, so later RED tasks aren't confused with old failures.
- [x] T002 [P] Add `ItemKind.PackageGroup` and `ItemKind.PackageGroupMember` with XML docs in `Common/ItemKind.cs`; add `Common/ChangeAction.cs` (`Added, Edited, Renamed, Removed, Moved, Linked, Unlinked, Grouped, Ungrouped, JoinedGroup, LeftGroup, Reverted, Generated, Refreshed, PlanStarted, PlanEdited, PlanDeleted, CodeLocationSet, GroupingSet, Saved`, each documented). New enum values only; no behavior.
- [x] T003 Fix every `switch` on `ItemKind` the build or analyzers flag (e.g. `PlanEntry.For` throws its existing "can't hold" error for the new kinds until A4/A6), then run `dotnet build VizArchitect.sln` and `dotnet test VizArchitect.sln` to confirm nothing changed.

## Phase 2: Foundational

Every action below reads or changes package groups through the domain model, so the group itself
and its rules come first.

- [x] T004 [P] RED (unit): `SoftwareSystemPackageGroupTests.AddPackageGroup_WithIdNameAndPackages_HoldsTheGroup` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails today: `SoftwareSystem` has no `PackageGroups` or `AddPackageGroup`.
- [x] T005 [P] RED (unit): `AddPackageGroup_WithATakenIdOrNameIgnoringCase_Throws` in the same file. Fails: no method.
- [x] T006 [P] RED (unit): `AddPackageGroup_WithABadIdOrBlankNameOrNoPackages_Throws` in the same file. Fails: no method.
- [x] T007 [P] RED (unit): `AddPackageGroup_WithANameAlreadyInAnotherGroup_MovesItAndKeepsTheOldGroupEvenIfEmpty` in the same file. Fails: no method.
- [x] T008 GREEN: Add `Core/Systems/PackageGroup.cs` (ID, name, description, package names, `GroupHome`), `Core/Systems/GroupHome.cs` (component ID, `CodeOwner`, `CodeKey`, all optional), and `Core/Systems/SoftwareSystem.PackageGroups.cs` with `PackageGroups`, `AddPackageGroup(id, name, description, names, home)`, `GroupOfPackage(name)` and the rules (`ItemId`, `ItemName`, unique ID/name, at least one package, steal names from other groups), messages as constants. Makes T004–T007 pass.
- [x] T009 REFACTOR: Share the unique-ID/name checks with the component and external system checks if they repeat; keep names in domain words. Re-run `CoreTests`.
- [x] T010 [P] RED (unit): `SoftwareSystemCopyTests.Copy_KeepsPackageGroups` in `CoreTests/Systems/SoftwareSystemCopyTests.cs`. Fails: `Copy` doesn't copy groups (the planned view needs them).
- [x] T011 [P] RED (unit): `SoftwareSystemTests.Restore_WithPackageGroups_GoesThroughTheSameRules` in `CoreTests/Systems/SoftwareSystemTests.cs` (a duplicate group ID throws). Fails: `Restore` takes no groups.
- [x] T012 GREEN: Copy groups in `SoftwareSystem.Copy`; add a `packageGroups` parameter to `SoftwareSystem.Restore` in `Core/Systems/SoftwareSystem.cs` that calls `AddPackageGroup` (allowing names with no package, so hand-edited folders load).
- [x] T013 REFACTOR: Tidy `Restore`'s parameter list (one blank line per step). Re-run `CoreTests`.
- [x] T014 [P] RED (unit): `CodeOwnerTests.ForPackageGroup_IsAPackageGroupAndNothingElse` in `CoreTests/Systems/CodeOwnerTests.cs` [NEW file]. Fails: no `ForPackageGroup`.
- [x] T015 GREEN: Add `PackageGroupId`, `ForPackageGroup(id)` and `IsPackageGroup` to `Core/Systems/CodeOwner.cs`; make `IsComponent` false for a group.
- [x] T016 REFACTOR: Check every `CodeOwner` switch/if chain (`CodeMapBuilder.KindOf`, `PlanItemOf`, `OwnerNameOf`) still reads clearly. Re-run `CoreTests`.
- [x] T017 [P] Add Api types with XML docs, no behavior yet: `Api/PackageGroupDto.cs`; `PackageGroups` on `Api/SystemDto.cs`; `GroupId` on `Api/ExternalPackageDto.cs`; `PackageGroupId` + `ForPackageGroup` on `Api/CodeOwnerRef.cs`; `PackageName` + `ForPackageGroup` + `ForPackageMembership` on `Api/PlanItemRef.cs`. Update `Fakes/FakeOpenSystem.cs`'s `SystemDto` call (empty groups). Run `dotnet build VizArchitect.sln` and the full suite.

## Phase 3: A1 — Select items on the map (request 1.1–1.7, D1)

**Goal:** one `MapSelection` per level replaces `SelectedBox`/`SelectedLine`; click, CTRL+click,
CTRL+drag and CTRL+SHIFT+drag work on every level. **Test on its own:** view model tests on
`MapSelection` and the levels, a `BoxPlacements` test for the rectangle, and UI tests that drag a
selection box and CTRL+click on the map.

- [x] T018 [P] [A1] RED (unit): `MapSelectionTests.Replace_ThenToggle_AddsAndTakesOutItems` in `DeskTests/ViewModels/MapSelectionTests.cs` [NEW]. Fails: no `MapSelection`.
- [x] T019 [P] [A1] RED (unit): `MapSelectionTests.Add_KeepsWhatWasSelected` (CTRL+SHIFT+drag) in the same file. Fails: no class.
- [x] T020 [P] [A1] RED (unit): `MapSelectionTests.SingleBox_IsNullWithSeveralOrALineSelected` in the same file. Fails: no class.
- [x] T021 [P] [A1] RED (unit): `MapSelectionTests.ShownBoxes_LeavesOutHiddenKeysButKeepsThemSelected` in the same file. Fails: no class.
- [x] T022 [A1] GREEN: Add `Desktop/ViewModels/MapSelection.cs` (box keys, lines, `Replace`, `Add`, `Toggle`, `Clear`, `Contains`, `SingleBox`, `SingleLine`, `ShownBoxes`, `ShownLines`, `Changed`), documented.
- [x] T023 [A1] REFACTOR: Keep `MapSelection` free of Avalonia types and single-purpose methods. Re-run `DeskTests`.
- [x] T024 [P] [A1] RED (unit): `BoxPlacementsTests.BoxesInside_GivesOnlyFullyEnclosedShownBoxesAtEveryOpenDepth` in `DeskTests/Map/BoxPlacementsTests.cs`. Fails: no `BoxesInside`.
- [x] T025 [P] [A1] RED (unit): `BoxPlacementsTests.BoxesInside_LeavesOutChildrenOfAClosedBox` in the same file. Fails: no method.
- [x] T026 [A1] GREEN: Add `BoxesInside(Rect)` to `Desktop/Map/BoxPlacements.cs` using `allSpots`.
- [x] T027 [A1] REFACTOR: Share the rect-containment helper with `BoxAt` if it repeats. Re-run `DeskTests`.
- [x] T028 [A1] RED (unit): `MapLevelViewModelTests.Selection_ReplacesSelectedBoxAndLine_MenusFollowIt` in `DeskTests/ViewModels/MapLevelViewModelTests.cs` (selecting via `Selection.Replace` re-raises `BoxMenuItems`). Fails: the level has no `Selection`.
- [x] T029 [A1] RED (unit): `MapLevelViewModelTests.Reload_KeepsSelectedKeysEvenWhenTheirBoxesAreHidden` in the same file. Fails: no `Selection`.
- [x] T030 [A1] GREEN: In `Desktop/ViewModels/MapLevelViewModel.cs` add `Selection`, remove `SelectedBox`/`SelectedLine` (D1 amended), run `NotifySelectionChanged` on `Selection.Changed`, and move every reader and writer (`StartLinking`, `SelectAndCenter`, `ReplaceBoxes`/`ReplaceLines`, `Hide`, `IsConnectedToSelectedBox`) and the four levels, `CodeLevelViewModel.cs:160`, `SystemMapViewModel.cs:412,429-431` and the details panel to `Selection.SingleBox`/`SingleLine`.
- [x] T031 [A1] REFACTOR: Delete the old `OnSelectedBoxChanged`/`OnSelectedLineChanged` and any now-unused code; search the repo for `SelectedBox`/`SelectedLine` and fix the existing tests that used them. Re-run `DeskTests` and `UiTests`.
- [x] T032 [P] [A1] RED (UI): `SelectionTests.CtrlDragOnEmptySpace_SelectsEveryFullyEnclosedBoxAndNoLines` in `UiTests/SelectionTests.cs` [NEW]. Fails: CTRL+drag pans today.
- [x] T033 [P] [A1] RED (UI): `SelectionTests.CtrlShiftDrag_AddsToTheSelection` in the same file. Fails: modifiers aren't read.
- [x] T034 [P] [A1] RED (UI): `SelectionTests.CtrlClick_TogglesABoxAndALine` in the same file. Fails: a click replaces.
- [x] T035 [P] [A1] RED (UI): `SelectionTests.PlainDragOnEmptySpace_StillPans` in the same file. **Guard test** (passes today; must keep passing).
- [x] T036 [A1] GREEN: In `Desktop/Map/MapCanvas.cs` and `MapCanvas.Links.cs` read `KeyModifiers`; add `PointerDrag.SelectingArea` (CTRL on empty space), draw the selection rectangle, and on release call `Selection.Replace` or `Add` (SHIFT) with `BoxPlacements.BoxesInside`; CTRL+click calls `Selection.Toggle`; CTRL+drag on a box still moves; `LookOf`/`LineLookOf` use `Selection.Contains`.
- [x] T037 [A1] REFACTOR: Keep `OnPointerPressed` short by pulling the modifier choice into one method; no new magic numbers (rectangle look in a named constant). Re-run `UiTests` and `DeskTests`.

## Phase 4: A2 — Right-click menu for a selection (request 2)

**Goal:** right-click acts on the whole selection; empty menus never open. **Test on its own:**
level view model tests for `SelectionMenuItems`/`HasMenuItems`, and UI tests that right-click.

- [x] T038 [P] [A2] RED (unit): `MapLevelViewModelTests.RightClickOnUnselectedBox_ReplacesTheSelection` in `DeskTests/ViewModels/MapLevelViewModelTests.cs`. **Guard test** (right-click already selects the pressed box; keep it through the D1 change).
- [x] T039 [P] [A2] RED (unit): `MapLevelViewModelTests.BoxMenuItems_WithSeveralSelected_GivesSelectionMenuItems` in the same file. Fails: menus are built for one box only.
- [x] T040 [P] [A2] RED (unit): `CodeLevelViewModelTests.HasMenuItems_IsFalseForTheEmptyMapMenu` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails: no `HasMenuItems`.
- [x] T041 [A2] GREEN: Add `SelectionMenuItems` (empty for now; A4 and A9 add items) and `HasMenuItems(menu)` to `Desktop/ViewModels/MapLevelViewModel.cs`; `BoxMenuItems` returns `SelectionMenuItems` when more than one shown item is selected.
- [x] T042 [A2] REFACTOR: Keep each level's own menu building untouched. Re-run `DeskTests`.
- [x] T043 [P] [A2] RED (UI): `MapMenuTests.RightClickOnACodeLevelsEmptySpace_OpensNoMenu` in `UiTests/MapMenuTests.cs`. Fails: an empty menu opens today.
- [x] T044 [P] [A2] RED (UI): `MapMenuTests.RightClickOnASelectedBox_KeepsTheSelection` in the same file. Fails: right-click replaces the selection.
- [x] T045 [A2] GREEN: In `Desktop/Map/MapCanvas.cs` `OnPointerPressed`/`OpenMenu`: right-click on a selected box keeps the selection; `OpenMenu` (and the line menu at `MapCanvas.Links.cs:603`) opens nothing when `HasMenuItems` is false.
- [x] T046 [A2] REFACTOR: One helper for "open this menu if it has items". Re-run `UiTests`.

## Phase 5: A3 — Describe changes and confirm them with toasts (request 9, D5)

**Goal:** every change sets a summary; the desktop shows one toast per change, naming the plan;
another app's save shows a reload toast. **Test on its own:** Core change and Api tests on the
summary, `ToastWording` view model tests, and a UI test that adds a component and sees a toast.

- [x] T047 [P] [A3] RED (unit): `ComponentChangeTests.AddComponentChange_SetsAnAddedSummaryWithTheName` in `CoreTests/Editing/Changes/ComponentChangeTests.cs`. Fails: `ISystemChange` has no `Summary`.
- [x] T048 [A3] GREEN: Add `Core/Editing/ChangeSummary.cs` (action, item kind, item names, count, target name, refused count) and `ChangeSummary? Summary` to `Core/Editing/ISystemChange.cs`; set it in `AddComponentChange.ApplyTo`.
- [x] T049 [P] [A3] RED (unit): `ChangeSummaryCoverageTests.EveryChangeClass_SetsASummaryWhenApplied` in `CoreTests/Editing/Changes/ChangeSummaryCoverageTests.cs` [NEW] (applies a sample of each `ISystemChange` type found by reflection to a sample system and checks `Summary` isn't null). Fails: only `AddComponentChange` sets one.
- [x] T050 [A3] GREEN: Set `Summary` in every class in `Core/Editing/Changes/` (component, build unit, external system, integration, system details, code location, grouping, generate (build units read, including added ones), create system, start/edit/delete plan, `SetPlanEntryChange` (the inner edit's summary), `RevertPlanItemChange`).
- [x] T051 [A3] REFACTOR: Pull repeated "one item added/edited/removed" summaries into small static factories on `ChangeSummary`. Re-run `CoreTests`.
- [x] T052 [P] [A3] RED (unit): `OpenSystemApiTests.Changed_CarriesTheChangesSummary` in `CoreTests/ApiAdapters/OpenSystemApiTests.cs`. Fails: `OpenSystemChangedEventArgs` has no `Summary`.
- [x] T053 [P] [A3] RED (unit): `OpenSystemApiPlanTests.Changed_UnderAPlan_NamesThePlanIdAndTitle` in `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs`. Fails: no summary.
- [x] T054 [P] [A3] RED (unit): `OpenSystemApiTests.Save_RaisesASavedSummary` in `CoreTests/ApiAdapters/OpenSystemApiTests.cs`. Fails: no summary.
- [x] T055 [A3] GREEN: Add `Api/ChangeSummaryDto.cs` and `Summary` to `Api/OpenSystemChangedEventArgs.cs`; in `Core/ApiAdapters/OpenSystemApi.cs` (`:611`) map the applied change's summary and add the open plan's ID and title; `Save` raises a `Saved` summary. Update `Fakes/FakeOpenSystem.cs` so tests can raise `Changed` with a summary.
- [x] T056 [A3] REFACTOR: Keep the mapping in `SystemMapper` (or a small `ChangeSummaryMapper` beside it). Re-run `CoreTests`.
- [x] T057 [P] [A3] RED (unit): `ToastWordingTests.TextOf_OneItem_NamesItAndTheAction` in `DeskTests/ViewModels/ToastWordingTests.cs` [NEW]. Fails: no `ToastWording`.
- [x] T058 [P] [A3] RED (unit): `ToastWordingTests.TextOf_UnderAPlan_EndsWithInPlanTitle` in the same file. Fails: no class.
- [x] T059 [P] [A3] RED (unit): `ToastWordingTests.TextOf_SeveralItems_SumsThemUp` ("3 items removed") in the same file. Fails: no class.
- [x] T060 [A3] GREEN: Add `Desktop/Text/ToastText.cs` (documented `const` formats per `ChangeAction`, count and plan forms, reload text) and `Desktop/ViewModels/ToastWording.cs` (`TextOf(summary)`, `ReloadedText`).
- [x] T061 [A3] REFACTOR: One format per action, no string building scattered outside `ToastWording`. Re-run `DeskTests`.
- [x] T062 [P] [A3] RED (unit): `MainWindowViewModelTests.Changed_WithASummary_ShowsOneToast` in `DeskTests/ViewModels/MainWindowViewModelTests.cs`, using a new `DeskTests/Fakes/ScriptedToastService.cs`. Fails: no `IToastService`.
- [x] T063 [P] [A3] RED (unit): `MainWindowViewModelTests.FolderChanged_ShowsTheReloadToast` in the same file. Fails: no toast.
- [x] T064 [A3] GREEN: Add `Desktop/Dialogs/IToastService.cs` and `Desktop/Dialogs/AvaloniaToastService.cs` (over `WindowNotificationManager`: stacked, a few seconds, closable), register it like `AvaloniaDialogService`; in `Desktop/ViewModels/MainWindowViewModel.cs` show `ToastWording.TextOf` on `Changed` with a summary and `ReloadedText` on `FolderChanged`.
- [x] T065 [A3] REFACTOR: Keep the toast duration and position as named constants. Re-run `DeskTests`.
- [x] T066 [A3] RED (UI): `ToastTests.AddComponent_ShowsAToastNamingIt` in `UiTests/ToastTests.cs` [NEW] (checks the toast appears, not that it fades). Fails until T064 is wired into the window; if T064 is done first, it is a guard test.
- [x] T067 [A3] GREEN: Host the notification manager in the main window (`Desktop/Views/MainWindow.axaml(.cs)`), with a named control and its `public const string` for tests.
- [x] T068 [A3] REFACTOR: Re-run `UiTests`.

## Phase 6: A4 — Make a package group (request 3; Group Packages; CLI `add`)

**Goal:** Group Packages and `package-group add` make a closed group, saved to
`package-groups/<id>.json` or into the plan. **Test on its own:** Core change/Api/plan tests, store
integration tests, desktop view model and UI tests on Group Packages, CLI command tests.

- [x] T069 [P] [A4] RED (unit): `PackageGroupChangeTests.AddPackageGroupChange_AddsTheGroupAndWritesItsFileAndTheOldGroupsFiles` in `CoreTests/Editing/Changes/PackageGroupChangeTests.cs` [NEW]. Fails: no change class.
- [x] T070 [A4] GREEN: Add `Core/Editing/Changes/AddPackageGroupChange.cs` (`ApplyTo` calls `AddPackageGroup`, works out `FilesToWrite` with `ItemRef.ForPackageGroup` for the new group and groups that lost names, sets a `Grouped` summary with names and group name); add `ItemRef.ForPackageGroup` in `Core/Storage/ItemRef.cs`.
- [x] T071 [A4] REFACTOR: Re-run `CoreTests` (includes T049's coverage test).
- [x] T072 [P] [A4] RED (integration): `JsonSystemFolderStoreTests.Save_ThenLoad_KeepsPackageGroupsWithTheirPackagesAndHome` in `CoreIT/Storage/JsonSystemFolderStoreTests.cs`. Fails: no `package-groups/` files.
- [x] T073 [P] [A4] RED (integration): `JsonSystemFolderStoreTests.Load_AFormat6Folder_OpensWithNoGroups` in the same file. **Guard test** for old folders.
- [x] T074 [P] [A4] RED (integration): `JsonSystemFolderStoreTests.Load_AGroupFileWhoseNameDoesNotMatchItsId_ThrowsNamingTheFile` in the same file. Fails: groups aren't read.
- [x] T075 [A4] GREEN: Add `Core/Storage/PackageGroupFileDocument.cs` (id, name, description, packages, home), `PackageGroupsFolderName`, writing/deleting through `SafeFileWriter`, reading into `SoftwareSystem.Restore`, and `FormatVersion` 7 in `Core/Storage/JsonSystemFolderStore.cs`.
- [x] T076 [A4] REFACTOR: Mirror the external package file code's shape; wrap read errors as `SystemFolderException` naming the file. Re-run `CoreIT`.
- [x] T077 [P] [A4] RED (unit): `OpenSystemApiTests.AddPackageGroup_AppliesTheChangeAndCurrentListsTheGroup` in `CoreTests/ApiAdapters/OpenSystemApiTests.cs`. Fails: no `IOpenSystem.AddPackageGroup`.
- [x] T078 [P] [A4] RED (unit): `SystemMapperTests.Map_GivesPackageGroupsAndEachPackagesGroupId` in `CoreTests/ApiAdapters/SystemMapperTests.cs`. Fails: groups aren't mapped.
- [x] T079 [A4] GREEN: Add `AddPackageGroup` to `Api/IOpenSystem.cs` and `Core/ApiAdapters/OpenSystemApi.cs` (home from `CodeScopeRef` → `GroupHome`); map `PackageGroups` and `ExternalPackageDto.GroupId` in `Core/ApiAdapters/SystemMapper.cs`; add it to `Fakes/FakeOpenSystem.cs` (recording the call).
- [x] T080 [A4] REFACTOR: Re-run `CoreTests`.
- [x] T081 [P] [A4] RED (unit): `PlanEditorTests.Fold_AddPackageGroup_GivesAGroupEntryAndOneMembershipEntryPerName` in `CoreTests/Planning/PlanEditorTests.cs`. Fails: `PlanEntry.For` can't hold a package group.
- [x] T082 [P] [A4] RED (unit): `OverlayMergeTests.Build_WithAnAddedGroupAndMemberships_ShowsTheGroupWithItsPackages` in `CoreTests/Planning/OverlayMergeTests.cs`. Fails: no entry classes.
- [x] T083 [P] [A4] RED (unit): `PlannedSystemTests.StatusOf_AnAddedGroup_IsNew` in `CoreTests/Planning/PlannedSystemTests.cs`. Fails: no group item.
- [x] T084 [A4] GREEN: Add `Core/Planning/Entries/PackageGroupEntry.cs` (id, name, description) and `Core/Planning/Entries/PackageMembershipEntry.cs` (field `groupId`, ranked after groups; calls `MovePackagesToGroup`); `PlanItemRef.ForPackageGroup`/`ForPackageMembership` in `Core/Planning/PlanItemRef.cs`; `PlanFields.GroupId`; `PlanEntry.For` cases; in `OpenSystemApi.AddPackageGroup` under a plan, one `PlanEdit` for the group and one per name (D2); `PlannedSystem.StatusOf` counts membership entries as inside their group.
- [x] T085 [A4] REFACTOR: Keep entry classes the same shape as `ExternalPackageEntry`. Re-run `CoreTests`.
- [x] T086 [P] [A4] RED (integration): `JsonSystemFolderStorePlanTests.SaveAndLoad_KeepsGroupAndMembershipEntries` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs`. Fails: the plan item file shape can't name a membership.
- [x] T087 [A4] GREEN: Let `PlanItemFileDocument` (in `Core/Storage/`) carry `packageName`, and map both new kinds.
- [x] T088 [A4] REFACTOR: Re-run `CoreIT`.
- [x] T089 [P] [A4] RED (unit): `PackageGroupDialogViewModelTests.ForAdd_Accept_CallsAddPackageGroupWithTheNamesAndHome` in `DeskTests/ViewModels/PackageGroupDialogViewModelTests.cs` [NEW]. Fails: no dialog view model.
- [x] T090 [P] [A4] RED (unit): `PackageGroupDialogViewModelTests.Accept_WhenARuleBreaks_KeepsTheDialogOpenWithTheMessage` in the same file. Fails: no class.
- [x] T091 [A4] GREEN: Add `Desktop/ViewModels/PackageGroupDialogViewModel.cs` (`ItemDetailsDialogViewModel`, private constructor, `ForAdd(names, home)`), its branch in `Desktop/Dialogs/AvaloniaDialogService.cs` (reusing `ItemDetailsDialog`), and `DialogText.AddPackageGroupTitle`.
- [x] T092 [A4] REFACTOR: Re-run `DeskTests`.
- [x] T093 [P] [A4] RED (unit): `CodeLevelViewModelTests.SelectionMenuItems_AllPackages_OffersGroupPackages` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails: no Group Packages item.
- [x] T094 [P] [A4] RED (unit): `ComponentLevelViewModelTests.SelectionMenuItems_PackagesAndABuildUnit_OffersNoGroupPackages` in `DeskTests/ViewModels/ComponentLevelViewModelTests.cs`. Fails: no item at all (passes only once the item exists and the rule is right).
- [x] T095 [P] [A4] RED (unit): `CodeLevelViewModelTests.BoxMenuItems_OnePackage_OffersGroupPackages` in the same file. Fails: no item.
- [x] T096 [A4] GREEN: Add `Desktop/ViewModels/PackageGroupMenu.cs` (`GroupPackagesItem(selection)`: every shown selected box a package, lines ignored; opens the dialog with names and the level's scope as home) and use it in `CodeLevelViewModel` and `ComponentLevelViewModel` for one or several packages; `MapText.GroupPackages`; off in read-only mode.
- [x] T097 [A4] REFACTOR: Re-run `DeskTests`.
- [x] T098 [A4] RED (UI): `PackageGroupTests.GroupPackages_FromTwoSelectedPackages_OpensTheDialogAndMakesTheGroup` in `UiTests/PackageGroupTests.cs` [NEW] (checks the menu item, the dialog, and the `AddPackageGroup` call on the fake). Fails: no item.
- [x] T099 [A4] GREEN: Wire anything the UI test still needs (menu binding, dialog branch).
- [x] T100 [A4] REFACTOR: Re-run `UiTests`.
- [x] T101 [P] [A4] RED (unit): `PackageGroupCommandsTests.Add_WithNameAndPackages_MakesTheGroupAndPrintsIt` in `CliTests/Commands/PackageGroupCommandsTests.cs` [NEW]. Fails: no `package-group` group.
- [x] T102 [P] [A4] RED (unit): `PackageGroupCommandsTests.Add_UnderAPlan_PrintsPlanIdAndNewStatus` in the same file. Fails: no group.
- [x] T103 [P] [A4] RED (unit): `PackageGroupCommandsTests.Add_WithATakenId_FailsWithRule` in the same file. Fails: no group.
- [x] T104 [A4] GREEN: Add `Cli/Commands/PackageGroupCommands.cs` with `add` (`<id>`, `--name`, `--description`, `--package` repeatable, `--session`), registered in `Cli/Commands/CommandTree.cs`; `Cli/Output/PackageGroupOutput.cs`, `SinglePackageGroupOutput.cs`; `OutputMapper.PackageGroupOf`; result fields in `ResultFields.cs`; texts in `Cli/Text/CliText.cs` named `PackageGroupsGroup…` (the name `PackageGroup` is taken).
- [x] T105 [A4] REFACTOR: Read every value first, one runner call, IDs parsed inside the lambdas. Re-run `CliTests`.

## Phase 7: A5 — Show groups and roll lines up to them (request 6, 7; CLI reads)

**Goal:** groups appear as gray boxes wrapping their shown packages, closed by default; lines into
a closed group's packages roll up to it. **Test on its own:** `CodeMapBuilder` tests, desktop box
and UI tests, CLI `list`/`show`/`map show` tests, and a performance test.

- [x] T106 [P] [A5] RED (unit): `IntegrationCatalogTests.RollUpFor_CallsFromATypeIntoAPackageGroup_GivesReferences` and `…_FromABuildUnit_GivesPackageReference` in `CoreTests/Systems/Integrations/IntegrationCatalogTests.cs`. Fails: no point is allowed on `PackageGroup`.
- [x] T107 [A5] GREEN: Allow "referrer", "referenced" and "package" on `ItemKind.PackageGroup` in `Core/Systems/Integrations/IntegrationCatalog.cs`.
- [x] T108 [A5] REFACTOR: Re-run `CoreTests`.
- [x] T109 [P] [A5] RED (unit): `CodeMapBuilderTests.Build_GroupedPackages_AreInsideAClosedGroupBox` in `CoreTests/CodeMaps/CodeMapBuilderTests.cs`. Fails: packages stay apart.
- [x] T110 [P] [A5] RED (unit): `CodeMapBuilderTests.Build_ExpandedGroup_HoldsOnlyItsShownPackages` in the same file. Fails: no group box.
- [x] T111 [P] [A5] RED (unit): `CodeMapBuilderTests.Build_LinksIntoAClosedGroupsPackages_RollUpToOneLinePerPattern` in the same file (build unit → "package reference" without the missing-reference mark; type → "references"). Fails: lines end at packages.
- [x] T112 [P] [A5] RED (unit): `CodeMapBuilderTests.Build_GroupOfOnlyHiddenPlatformLibraries_IsNotShown` in the same file. Fails: no group handling.
- [x] T113 [P] [A5] RED (unit): `CodeMapBuilderTests.Build_EmptyGroup_ShowsOnlyOnItsHomeScope` in the same file. Fails: no group handling.
- [x] T114 [P] [A5] RED (unit): `CodeMapBuilderPlanTests.Build_UnderAPlan_GivesTheGroupBoxItsPlanStatus` in `CoreTests/CodeMaps/CodeMapBuilderPlanTests.cs`. Fails: `PlanItemOf` treats a group as a package.
- [x] T115 [A5] GREEN: In `Core/CodeMaps/CodeMapBuilder.cs` add `InPackageGroupBoxes` (wrap the "rest" packages in group boxes `«package group»`, `External`, closed unless in `Expanded`; empty group only on its home scope; none when no package is shown), `InClosedGroup` beside `InContext` for line ends, `KindOf` → `PackageGroup`, `PlanItemOf` → `ForPackageGroup`, and the same on the component level; `PackageGroupKindLabel` constant. Map group refs in `Core/ApiAdapters/CodeMapMapper.cs`.
- [x] T116 [A5] REFACTOR: Keep `CodeMapBuilder` methods short; put group wrapping in its own small methods. Re-run `CoreTests`.
- [x] T117 [A5] RED (performance): `MapActionTimingTests.CodeMapFor_WithTwentyPackageGroups_StaysUnderTheTarget` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs` (groups MiRead's packages into 20 groups, then times a component level and a busy build unit level). Fails today: there's no group to make; after T115, it guards the timing.
- [x] T118 [A5] GREEN: Fix any slowdown T117 shows (for example, a name-to-group lookup built once per `CodeMapBuilder`).
- [x] T119 [A5] REFACTOR: Re-run the performance test in Release.
- [x] T120 [P] [A5] RED (unit): `MapBoxViewModelTests.ForCode_APackageGroupBox_HasAGroupKeyAndExternalOwnership` in `DeskTests/ViewModels/MapBoxViewModelTests.cs`. Fails: the owner isn't recognized.
- [x] T121 [A5] GREEN: Recognize `CodeOwnerRef.PackageGroupId` in `Desktop/ViewModels/MapBoxViewModel.cs` (key `package-group:<id>`, `IsPackageGroup`, `PackageGroupId`; packages get `PackageName`).
- [x] T122 [A5] REFACTOR: Re-run `DeskTests`.
- [x] T123 [A5] RED (UI): `PackageGroupTests.ACodeLevel_ShowsAClosedGrayGroupWithOneRolledUpLine` in `UiTests/PackageGroupTests.cs`. Fails until the map draws group boxes (guard once T115/T121 are in).
- [x] T124 [A5] GREEN: Draw the group box gray like packages in `Desktop/Map/MapCanvas.cs` (and `BoxLook`), with plan colors on its border.
- [x] T125 [A5] REFACTOR: Re-run `UiTests`.
- [x] T126 [P] [A5] RED (unit): `PackageGroupCommandsTests.List_PrintsEveryGroupWithItsPackages` and `Show_AnUnknownId_FailsWithRule` in `CliTests/Commands/PackageGroupCommandsTests.cs`. Fails: no `list`/`show`.
- [x] T127 [P] [A5] RED (unit): `MapCommandsTests.MapShow_PrintsAGroupBoxWithAPackageGroupRef` in `CliTests/Commands/MapCommandsTests.cs`. Fails: the ref isn't formatted.
- [x] T128 [P] [A5] RED (unit): `PackageCommandsTests.Add_PrintsThePackagesGroup` in `CliTests/Commands/PackageCommandsTests.cs`. Fails: `PackageOutput` has no `group`.
- [x] T129 [A5] GREEN: Add `list` and `show` to `Cli/Commands/PackageGroupCommands.cs` with `Cli/Output/PackageGroupListOutput.cs`; `group` on `Cli/Output/PackageOutput.cs`; `package-group:<id>` in `Cli/Running/ScopeText.cs` box formatting.
- [x] T130 [A5] REFACTOR: Re-run `CliTests`.

## Phase 8: A6 — Move packages in and out of groups (request 4.1–4.3, 9.3; drag; CLI `join`/`leave`)

**Goal:** dragging packages onto a group adds them (opening it), dragging them out takes them out,
mixed drags just move; `join`/`leave` do the same in the CLI. **Test on its own:** Core change and
plan tests, `PackageDrop` and level tests, UI drag tests, CLI tests.

- [x] T131 [P] [A6] RED (unit): `SoftwareSystemPackageGroupTests.MovePackagesToGroup_IntoAGroup_TakesThemOutOfTheirOldGroup` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails: no method.
- [x] T132 [P] [A6] RED (unit): `MovePackagesToGroup_ToNoGroup_LeavesAnEmptyGroupInPlaceAndSetsItsHome` in the same file. Fails: no method.
- [x] T133 [A6] GREEN: Add `MovePackagesToGroup(names, groupId?, home?)` to `Core/Systems/SoftwareSystem.PackageGroups.cs`.
- [x] T134 [A6] REFACTOR: Make `AddPackageGroup` reuse it for stealing names. Re-run `CoreTests`.
- [x] T135 [P] [A6] RED (unit): `PackageGroupChangeTests.MovePackagesToGroupChange_WritesEveryTouchedGroupsFileAndSetsJoinedOrLeftSummary` in `CoreTests/Editing/Changes/PackageGroupChangeTests.cs`. Fails: no change class.
- [x] T136 [A6] GREEN: Add `Core/Editing/Changes/MovePackagesToGroupChange.cs`; `MovePackagesToGroup` on `Api/IOpenSystem.cs`, `Core/ApiAdapters/OpenSystemApi.cs` (one membership `PlanEdit` per name under a plan) and `Fakes/FakeOpenSystem.cs`.
- [x] T137 [A6] REFACTOR: Re-run `CoreTests`.
- [x] T138 [P] [A6] RED (unit): `OverlayMergeTests.Build_AMembershipEntryForAGroupThatIsGone_IsFlagged` in `CoreTests/Planning/OverlayMergeTests.cs`. Fails until `PackageMembershipEntry` refuses a missing group; guard after.
- [x] T139 [P] [A6] RED (unit): `PlanChangeTreeTests.Tree_ListsMembershipChangesUnderTheirGroup` in `CoreTests/Planning/PlanChangeTreeTests.cs` [NEW]. Fails: the tree doesn't know memberships.
- [x] T140 [A6] GREEN: Flag gone groups in `PackageMembershipEntry`; list groups after packages and memberships under their group (or the group they left) in `Core/Planning/PlanChangeTree.cs`; map them in `PlanMapper`.
- [x] T141 [A6] REFACTOR: Re-run `CoreTests`.
- [x] T142 [P] [A6] RED (unit): `PackageDropTests.TargetOf_OnlyPackagesDroppedOnAGroup_GivesThatGroup` in `DeskTests/Map/PackageDropTests.cs` [NEW]. Fails: no `PackageDrop`.
- [x] T143 [P] [A6] RED (unit): `PackageDropTests.TargetOf_PackagesDroppedOutsideTheirGroup_GivesNoGroup` in the same file. Fails: no class.
- [x] T144 [P] [A6] RED (unit): `PackageDropTests.TargetOf_AMixedDrag_GivesNothingToChange` in the same file. Fails: no class.
- [x] T145 [A6] GREEN: Add `Desktop/Map/PackageDrop.cs` (`TargetOf(dragged, releasePoint, placements)`).
- [x] T146 [A6] REFACTOR: Re-run `DeskTests`.
- [x] T147 [P] [A6] RED (unit): `BoxPlacementsTests.MoveAll_MovesEverySelectedBox` and `DragFree_LetsAPackageLeaveItsGroupsBox` in `DeskTests/Map/BoxPlacementsTests.cs`. Fails: no methods.
- [x] T148 [A6] GREEN: Add `MoveAll(keys, delta)` and `DragFree(keys, delta)` to `Desktop/Map/BoxPlacements.cs`.
- [x] T149 [A6] REFACTOR: Re-run `DeskTests`.
- [x] T150 [P] [A6] RED (unit): `CodeLevelViewModelTests.DropPackages_OntoAClosedGroup_MovesThemAndOpensIt` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails: no `DropPackages`.
- [x] T151 [P] [A6] RED (unit): `CodeLevelViewModelTests.DropPackages_OutOfTheirGroup_CallsMoveWithNoGroupAndTheLevelsScope` in the same file. Fails: no method.
- [x] T152 [A6] GREEN: Add `DropPackages(packageKeys, targetGroupKey?)` to `Desktop/ViewModels/MapLevelViewModel.cs` (names, home = level scope, opens a closed target; `ShowError` on a rule error; off in read-only mode).
- [x] T153 [A6] REFACTOR: Re-run `DeskTests`.
- [x] T154 [P] [A6] RED (UI): `PackageGroupTests.DragAPackageOutOfItsGroup_TakesItOutAndShowsAToast` in `UiTests/PackageGroupTests.cs`. Fails: the drag only moves the box.
- [x] T155 [P] [A6] RED (UI): `SelectionTests.DragOneOfSeveralSelectedBoxes_MovesThemAll` in `UiTests/SelectionTests.cs`. Fails: only the pressed box moves.
- [x] T156 [A6] GREEN: In `Desktop/Map/MapCanvas.cs` move every shown selected box (`MoveAll`, `DragFree` for grouped packages) and on release ask `PackageDrop.TargetOf`, then call `Level.DropPackages`.
- [x] T157 [A6] REFACTOR: Keep `OnPointerReleased` short. Re-run `UiTests`.
- [x] T158 [P] [A6] RED (unit): `PackageGroupCommandsTests.Join_MovesThePackagesIntoTheGroup` and `Leave_TakesThemOutOfAnyGroup` in `CliTests/Commands/PackageGroupCommandsTests.cs`. Fails: no verbs.
- [x] T159 [P] [A6] RED (unit): `DescribeCommandTests` verb list includes `package-group join` and `leave` in `CliTests/Commands/DescribeCommandTests.cs`. Fails: not registered.
- [x] T160 [A6] GREEN: Add `CommandNames.Join`/`Leave` and `BuildJoin`/`BuildLeave` in `Cli/Commands/PackageGroupCommands.cs` (D4).
- [x] T161 [A6] REFACTOR: Re-run `CliTests`.

## Phase 9: A7 — Edit and rename a group (request 4.4)

**Goal:** Edit and Rename in the group's menu, and `package-group edit` (with `--new-id`).
**Test on its own:** Core change tests, dialog and menu tests, a UI test, CLI tests.

- [x] T162 [P] [A7] RED (unit): `SoftwareSystemPackageGroupTests.EditPackageGroup_ChangesIdNameAndDescriptionWithTheSameRules` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails: no method.
- [x] T163 [P] [A7] RED (unit): `PackageGroupChangeTests.EditPackageGroupChange_WithANewId_WritesTheNewFileDeletesTheOldAndGivesAnIdChange` in `CoreTests/Editing/Changes/PackageGroupChangeTests.cs`. Fails: no change class.
- [x] T164 [A7] GREEN: Add `EditPackageGroup`; `Core/Editing/Changes/EditPackageGroupChange.cs` (summary `Edited`/`Renamed`); `EditPackageGroup` on `Api/IOpenSystem.cs`, `OpenSystemApi` (plan: `PackageGroupEntry` changed) with an `ItemIdChange` of kind `PackageGroup`, and `Fakes/FakeOpenSystem.cs`.
- [x] T165 [A7] REFACTOR: Re-run `CoreTests`.
- [x] T166 [P] [A7] RED (unit): `PackageGroupDialogViewModelTests.ForEdit_Accept_CallsEditPackageGroup` in `DeskTests/ViewModels/PackageGroupDialogViewModelTests.cs`. Fails: no `ForEdit`.
- [x] T167 [P] [A7] RED (unit): `RenamePackageGroupDialogViewModelTests.Accept_KeepsTheDescription` in `DeskTests/ViewModels/RenamePackageGroupDialogViewModelTests.cs` [NEW]. Fails: no class.
- [x] T168 [P] [A7] RED (unit): `CodeLevelViewModelTests.BoxMenuItems_OnAGroup_OffersEditRenameAndUngroup` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails: no group menu.
- [x] T169 [A7] GREEN: Add `ForEdit`; `Desktop/ViewModels/RenamePackageGroupDialogViewModel.cs` (`RenameDialogViewModel`) with its dialog branch; `PackageGroupMenu.GroupItems` (Edit, Rename, Ungroup placeholder wired in A8) in the code and component levels; `DialogText.EditPackageGroupTitle`, `RenamePackageGroupTitle`; keep the box's spot on an ID change.
- [x] T170 [A7] REFACTOR: Re-run `DeskTests`.
- [x] T171 [A7] RED (UI): `PackageGroupTests.RenameAGroup_FromItsMenu_ShowsTheNewName` in `UiTests/PackageGroupTests.cs`. Fails: no Rename item.
- [x] T172 [A7] GREEN: Wire anything the UI test still needs.
- [x] T173 [A7] REFACTOR: Re-run `UiTests`.
- [x] T174 [P] [A7] RED (unit): `PackageGroupCommandsTests.Edit_WithNewIdAndOmittedFields_KeepsTheRest` in `CliTests/Commands/PackageGroupCommandsTests.cs`. Fails: no `edit`.
- [x] T175 [A7] GREEN: Add `BuildEdit` (`--new-id`, `--name`, `--description`, empty clears) to `Cli/Commands/PackageGroupCommands.cs`.
- [x] T176 [A7] REFACTOR: Re-run `CliTests`.

## Phase 10: A8 — Ungroup and revert (request 5)

**Goal:** Ungroup (menu, no question) and `package-group remove` keep the packages; under a plan
the group is drawn removed; Revert Change and `package-group revert` work for a group and one
membership. **Test on its own:** Core change/plan tests, menu and UI tests, CLI tests.

- [x] T177 [P] [A8] RED (unit): `SoftwareSystemPackageGroupTests.RemovePackageGroup_KeepsItsPackages` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails: no method.
- [x] T178 [P] [A8] RED (unit): `PackageGroupChangeTests.RemovePackageGroupChange_DeletesTheGroupsFileWithAnUngroupedSummary` in `CoreTests/Editing/Changes/PackageGroupChangeTests.cs`. Fails: no class.
- [x] T179 [P] [A8] RED (unit): `OverlayMergeTests.Build_ARemovedGroup_StaysDrawnRemovedWithItsPackages` in `CoreTests/Planning/OverlayMergeTests.cs`. Fails: no removal path.
- [x] T180 [P] [A8] RED (unit): `OpenSystemApiPlanTests.RevertPlanItem_AGroup_DropsItsEntryAndItsMemberships` and `…_AMembership_DropsOnlyIt` in `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs`. Fails: revert doesn't know the new refs.
- [x] T181 [A8] GREEN: Add `RemovePackageGroup`; `Core/Editing/Changes/RemovePackageGroupChange.cs`; `RemovePackageGroup` on `Api/IOpenSystem.cs`, `OpenSystemApi` (plan: entry removed), `Fakes/FakeOpenSystem.cs`; `RemovedFrom`/marking in `SoftwareSystem` for the planned view; `RevertPlanItemChange` handles both refs.
- [x] T182 [A8] REFACTOR: Re-run `CoreTests`.
- [x] T183 [P] [A8] RED (unit): `CodeLevelViewModelTests.Ungroup_CallsRemovePackageGroupWithoutAsking` in `DeskTests/ViewModels/CodeLevelViewModelTests.cs`. Fails: the item does nothing yet.
- [x] T184 [P] [A8] RED (unit): `PlanChangeItemViewModelTests.AMembershipChange_RevertsWithItsOwnRef` in `DeskTests/ViewModels/PlanChangeItemViewModelTests.cs`. Fails: no membership change items.
- [x] T185 [A8] GREEN: Wire Ungroup in `PackageGroupMenu` (`MapText.Ungroup`); Revert Change on groups and membership entries in the change list (`PlanChangeItemViewModel`, `PlanReverter`).
- [x] T186 [A8] REFACTOR: Re-run `DeskTests`.
- [x] T187 [A8] RED (UI): `PackageGroupTests.Ungroup_PutsThePackagesBackOnTheLevel` in `UiTests/PackageGroupTests.cs`. Fails: no ungroup.
- [x] T188 [A8] GREEN: Wire anything the UI test still needs.
- [x] T189 [A8] REFACTOR: Re-run `UiTests`.
- [x] T190 [P] [A8] RED (unit): `PackageGroupCommandsTests.Remove_UngroupsAndPrintsEmpty` and `Revert_WithPackage_RevertsOnlyThatMembership` in `CliTests/Commands/PackageGroupCommandsTests.cs`. Fails: no verbs.
- [x] T191 [P] [A8] RED (unit): `SystemCommandsPlanTests.SystemShow_ListsGroupAndMembershipChanges` and `ScopeTextTests.Format_PackageGroupAndMembershipItems` in `CliTests/Commands/SystemCommandsPlanTests.cs` and `CliTests/Running/ScopeTextTests.cs`. Fails: `ScopeText.Format(PlanItemRef)` falls through to `external-system:`.
- [x] T192 [A8] GREEN: Add `BuildRemove`, `BuildRevert` (`--package`) to `Cli/Commands/PackageGroupCommands.cs`; `package-group:` and `package-in-group:` cases in `Cli/Running/ScopeText.cs` `Format(PlanItemRef)`.
- [x] T193 [A8] REFACTOR: Re-run `CliTests`.

## Phase 11: A9 — Act on several items (request 1.8, 2.3, 9.6, D3)

**Goal:** Delete/Remove removes every shown selected item as one change (no question with several);
lines joined to any selected box are highlighted; Center on selection fits them all. **Test on its
own:** Core `RemoveItems` tests, level tests, UI tests.

- [x] T194 [P] [A9] RED (unit): `RemoveItemsChangeTests.ApplyTo_RemovesEveryItemSkipsGoneOnesAndMergesFiles` in `CoreTests/Editing/Changes/RemoveItemsChangeTests.cs` [NEW]. Fails: no class.
- [x] T195 [P] [A9] RED (unit): `RemoveItemsChangeTests.ApplyTo_WithARefusedItem_RemovesTheRestAndCountsTheRefused` in the same file. Fails: no class.
- [x] T196 [P] [A9] RED (unit): `OpenSystemApiTests.RemoveItems_RaisesChangedOnceThenThrowsNamingRefusedItems` in `CoreTests/ApiAdapters/OpenSystemApiTests.cs`. Fails: no method.
- [x] T197 [P] [A9] RED (unit): `OpenSystemApiPlanTests.RemoveItems_UnderAPlan_FoldsEveryRemovalIntoThePlan` in `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs`. Fails: no method.
- [x] T198 [A9] GREEN: Add `Core/Editing/Changes/RemoveItemsChange.cs` (wraps per-kind removals; `Removed` summary with count and refused count); `RemoveItems` on `Api/IOpenSystem.cs`, `OpenSystemApi` (one `SetPlanEntryChange` under a plan), `Fakes/FakeOpenSystem.cs`.
- [x] T199 [A9] REFACTOR: Re-run `CoreTests` (including the T049 coverage test).
- [x] T200 [P] [A9] RED (unit): `MapLevelViewModelTests.RemoveSelected_WithSeveral_CallsRemoveItemsWithoutAsking` in `DeskTests/ViewModels/MapLevelViewModelTests.cs`. Fails: `RemoveSelected` handles one item.
- [x] T201 [P] [A9] RED (unit): `MapLevelViewModelTests.RemoveSelected_WithOne_StillAsks` in the same file. **Guard test.**
- [x] T202 [P] [A9] RED (unit): `ComponentLevelViewModelTests.SelectionMenuItems_EveryItemRemovable_OffersRemove` in `DeskTests/ViewModels/ComponentLevelViewModelTests.cs`. Fails: no Remove in the selection menu.
- [x] T203 [P] [A9] RED (unit): `ConnectionVisibilityTests.IsConnectedToSelection_CoversEverySelectedBox` in `DeskTests/ViewModels/ConnectionVisibilityTests.cs`. Fails: only one box counts.
- [x] T204 [A9] GREEN: `CanRemove(item)` and `RemoveRefOf(item)` per level (a group's ref ungroups it); `RemoveSelected` sends several as `RemoveItems` and shows refused ones with `ShowError`; Remove in `SelectionMenuItems`; `IsConnectedToSelection`; `CenterOnSelection` (union) in `MapLevelViewModel` and `Desktop/Map/MapCanvas.cs`.
- [x] T205 [A9] REFACTOR: Remove the per-level single-only paths that are now dead. Re-run `DeskTests`.
- [x] T206 [P] [A9] RED (UI): `KeyboardTests.Delete_WithThreeSelected_RemovesThemWithNoQuestion` in `UiTests/KeyboardTests.cs`. Fails: Delete removes one.
- [x] T207 [P] [A9] RED (UI): `SelectionTests.LinesJoinedToAnySelectedBox_AreHighlighted` in `UiTests/SelectionTests.cs`. Fails: only one box's lines.
- [x] T208 [A9] GREEN: Wire anything the UI tests still need.
- [x] T209 [A9] REFACTOR: Re-run `UiTests`.
- [x] T210 [A9] RED (performance): `MapActionTimingTests.RemoveItems_TwentyBuildUnits_StaysUnderTheTarget` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs`. Fails today: no `RemoveItems`.
- [x] T211 [A9] GREEN: Fix any slowdown it shows.
- [x] T212 [A9] REFACTOR: Re-run the performance test in Release.

## Phase 12: A10 — A refresh drops packages from groups (request 8)

**Goal:** a refresh drops names the code no longer uses and removes a group only when that empties
it; new versions stay grouped. **Test on its own:** Core system and generate-change tests.

- [x] T213 [P] [A10] RED (unit): `SoftwareSystemPackageGroupTests.PrunePackageGroups_RemovesOnlyGroupsItEmpties` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails: no method.
- [x] T214 [P] [A10] RED (unit): `GenerateCodeChangeTests.ApplyTo_WhenAGroupedPackageIsGone_PrunesWritesAndDeletesGroupFiles` in `CoreTests/Editing/Changes/GenerateCodeChangeTests.cs`. Fails: generation doesn't touch groups.
- [x] T215 [P] [A10] RED (unit): `GenerateCodeChangeTests.ApplyTo_ANewVersionOfAGroupedPackage_StaysInItsGroup` in the same file. **Guard test** once groups exist (membership is by name).
- [x] T216 [A10] GREEN: Add `PrunePackageGroups` to `Core/Systems/SoftwareSystem.PackageGroups.cs`; call it after `SetExternalPackages` in `Core/Editing/Changes/GenerateCodeChange.cs` and add the groups' files to `FilesToWrite`/`FilesToDelete`.
- [x] T217 [A10] REFACTOR: Re-run `CoreTests`.
- [x] T218 [P] [A10] RED (unit): `SoftwareSystemPackageGroupTests.EditComponentOrBuildUnitId_RePointsGroupHomes` in `CoreTests/Systems/SoftwareSystemPackageGroupTests.cs`. Fails: homes keep the old ID.
- [x] T219 [A10] GREEN: Re-point `GroupHome` in `EditComponent`/`EditBuildUnit` in `Core/Systems/SoftwareSystem.cs`, and write the touched groups' files from those changes.
- [x] T220 [A10] REFACTOR: Re-run `CoreTests`.

## Final phase: Polish

- [x] T221 [P] Apply every change in [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/` (services, service-level diagram, external dependencies, the Core, Core.Api and Domain.Common module docs including the D3 exception and D5 summary rule, desktop conventions/components/component diagram, CLI conventions/components and the stale `PlanOptions` line).
- [x] T222 [P] Update `docs/cli/commands.md` (new "Package groups" section), `docs/cli/answers-and-failures.md`, `docs/cli/vizarchitect.1` and `docs/cli/guides/plans.md` for `package-group` and its `join`/`leave` verbs.
- [x] T223 [P] Run the request's domain changes: `/mich-docs-init-domain-concept "Package Group" Map`, then the redefines listed in [request.md](request.md) "Domain changes" (External Package, Actual State, Integration, Integration Pattern, the integration points, Plan, Plan Change) and `docs/domain/ontology.ttl`.
- [x] T224 Search the repo for anything this work left unused (old selection helpers, dead menu paths) and delete it, following the code hygiene rules.
- [x] T225 Run `dotnet test VizArchitect.sln` and the performance suite in Release; all must pass.

---

## Dependencies (action completion order)

```text
Setup (T001–T003) → Foundational (T004–T017)
  → A1 Select → A2 Menu
  → A3 Toasts (needs only Foundational; can run beside A1/A2)
  → A4 Make group (needs A2 for the selection menu, A3 for summaries)
      → A5 Show groups (needs A4's groups)
          → A6 Move packages (needs A5's boxes to drag)
          → A7 Edit/rename (needs A5)
          → A8 Ungroup/revert (needs A4, A6 for membership reverts)
  → A9 Act on several (needs A1, A2, A3; uses A8 for group removal)
  → A10 Refresh prunes (needs A4)
→ Polish
```

## Parallel examples

- **Foundational:** T004–T007 (one test file) can be written together; T010, T011 and T014 touch different files.
- **A1:** T018–T021 with T024–T025 (different files); UI tests T032–T035 together.
- **A3:** Core tests T052–T054 beside desktop tests T057–T059 and T062–T063.
- **A4:** integration tests T072–T074, Api tests T077–T078, plan tests T081–T083, desktop tests T089–T095 and CLI tests T101–T103 are all in different files.
- **A5:** T106, T109–T114, T120, T126–T128.
- **A6:** Core (T131–T139), desktop map (T142–T147) and CLI (T158–T159) streams side by side.
- **A7–A8:** Core, desktop and CLI RED tasks in each phase.
- **A9:** T194–T197 beside T200–T203.

## Implementation strategy

1. **First increment: A1 + A2** (multi-select and the empty-menu rule). It's useful on its own,
   touches only the desktop, and settles D1 before anything builds on the selection.
2. **A3 (toasts)** next, so every later change class is born with its summary.
3. **A4 → A5:** making and seeing groups, the smallest end-to-end slice of the feature, in both apps.
4. **A6 → A8:** changing, renaming and ungrouping groups.
5. **A9, A10**, then Polish.

Run the focused tests in each RED/GREEN step and the project's suite at each REFACTOR.

## Added during implementation

Work the run found it needed. Each change was made test-first like the tasks above.

- [x] T226 RED (unit): `OpenSystemApiPlanTests.EditPackageGroup_UnderAPlan_WithANewId_…` in `CoreTests`. Fails: membership entries kept the old group ID. GREEN: `PlanEditor.Fold` re-points memberships (`WithMembershipsFollowingGroupId`). REFACTOR: re-ran `CoreTests`.
- [x] T227 RED (unit): `OpenSystemApiPlanTests.RemovePackageGroup_UnderAPlanThatAddedIt…`. Fails: orphan membership entries stayed. GREEN: `PlanEditor.FoldRemove` drops them. REFACTOR: re-ran `CoreTests`.
- [x] T228 RED (unit): `PlanItemRefsTests` in `DesktopTests`. Fails: a group box mapped to `ForComponent(null)`. GREEN: `PlanItemRefs` maps it to `ForPackageGroup`. REFACTOR: none needed.
- [x] T229 RED (unit): `ComponentChangeTests.EditComponentChange_WithANewId_WritesTheFilesOfGroupsHomedOnIt` and `BuildUnitChangeTests.EditBuildUnitChange_WithANewId_WritesTheFilesOfGroupsHomedInsideIt`. Fail: re-homed group files weren't written. GREEN: both changes add `PackageGroupFiles.OfGroupsThatChanged`, which now also counts a changed home; `PackageGroupFiles.OfGroupsRemoved` added for `GenerateCodeChange`. REFACTOR: re-ran `CoreTests`.
- [x] T230 RED (CLI): `DescribeCommandTests.Describe_PackageGroupShow_CanFailWithARule`. Fails: `show` used the read-only failure list, but an unknown ID gives `rule`. GREEN: `CommandFailures.ReadOne` with `CliText.NoSuchItemFailureWhen`. REFACTOR: re-ran `CliTests`.
- [x] T231 Fix the two build warnings in `MapCanvas.Links.cs` (ambiguous cref) and `MapBoxViewModel.cs` (missing XML doc); re-ran the full suite.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking (task list):** C2: added `PlanItemFileDocument` (T086–T088), which the plan-file flow
needed for membership refs, and `PlanChangeTree`/`PlanMapper` (T139–T140); added `GroupHome`
re-pointing on ID changes (T218–T219), from the Core class diagram rules. C5: added performance RED
tasks for the map with groups (T117) and `RemoveItems` (T210), since both touch operations the
performance suite times; added UI tests for the toast (T066) and multi-move (T155), since they
change what the map shows. C4: marked T035, T038, T073, T201 and T215 as guard tests.

**Fixed while checking (implementation run):** C3/C4: the work the run added (plan rename keeps
memberships, removing a group the plan added, the group box's plan item, re-homed group files,
`package-group show` failures in `describe`, two build warnings) is now T226–T231, each traced to
the design (Core class diagram rules, CLI conventions) and done test-first. C2: `PackageDrop.TargetOf`
takes the shown boxes as well, and `PackageGroupFiles` gained `OfGroupsRemoved`; both are reflected
in `docs/architecture/`.
