# Tasks: Multiple windows and tabs

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(D1–D5 decided), class diagrams and flows under `architecture/`.

**Test commands** (run from the repository root):

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <test project> --filter "FullyQualifiedName~<Class>[.<Test>]"` |
| One project | `dotnet test tests/Core/VizArchitect.Core.Tests` (or any project below) |
| Full suite | `dotnet test VizArchitect.sln` |

Test projects: unit `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests`,
`tests/Apps/VizArchitect.App.Cli.Tests`; integration `tests/Core/VizArchitect.Core.IntegrationTests`,
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`; headless UI
`tests/Apps/VizArchitect.App.Desktop.UiTests`. Shared Core.Api fakes: `tests/Apps/VizArchitect.App.Fakes`.

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Paths below are short: `Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Cli/` =
`src/Apps/VizArchitect.App.Cli/`, `Core/` = `src/Core/VizArchitect.Core/`, `Api/` =
`src/Core/VizArchitect.Core.Api/`, `Port/` = `src/Core/VizArchitect.CodePort/`, `PortNet/` = the C#
adapter project beside it, `DesktopTests/` = `tests/Apps/VizArchitect.App.Desktop.Tests/`, `UiTests/` =
`tests/Apps/VizArchitect.App.Desktop.UiTests/`, `CoreTests/` = `tests/Core/VizArchitect.Core.Tests/`,
`CoreIt/` = `tests/Core/VizArchitect.Core.IntegrationTests/`, `CliTests/` =
`tests/Apps/VizArchitect.App.Cli.Tests/`, `Fakes/` = `tests/Apps/VizArchitect.App.Fakes/`.

---

## Phase 1: Setup

- [ ] T001 Run `dotnet test VizArchitect.sln` on the current main and note any test already failing, so later phases aren't blamed for it.
- [ ] T002 Invoke the `mich-write-code` skill to load the component, module and code-style conventions before any code is written.

## Phase 2: Foundational (blocks every action)

Pure refactors: no behavior changes, so no RED tasks. Each ends with a suite run.

**Map places instead of level objects in history**

- [ ] T003 Add `Desktop/ViewModels/MapPlace.cs`: a `sealed record` with `Kind` (`MapPlaceKind` enum: World, System, Component, Code, Flow), `ComponentId?`, `CodeScopeRef? Scope`, `CodeBoxRef? Member`, static factories (`World`, `SystemLevel`, `ForComponent`, `ForCode`, `ForFlow`) and `Above()` (the place one level up: flow → its type's code scope; code → parent scope, build unit → component; component → system; system → world). Documented with `///`.
- [ ] T004 Add `SystemMapViewModel.LevelFor(MapPlace)` and `PlaceOf(MapLevelViewModel)` in `Desktop/ViewModels/SystemMapViewModel.cs`, reusing `OpenComponent` / `OpenCode` / `OpenFlowLevel`'s cache lookups (`componentLevels`, `codeLevels`, `flowLevels`, `worldLevel`, `systemLevel`) without changing `Level`.
- [ ] T005 Change `HistoryPlace` (`Desktop/ViewModels/NavigationHistory.cs` and its record file) to hold `MapPlace Place` instead of `MapLevelViewModel Level`; `Visit(MapPlace)`, `Drop` compares places. Update `SystemMapViewModel` (`ShowPlace`, `MoveThroughHistory`, `ReturnIfArriving`, `ForgetGonePlace`, `history.Visit` calls) to resolve places with `LevelFor`. Update `DesktopTests/ViewModels/NavigationHistoryTests.cs` (if present) and any test building `HistoryPlace`.
- [ ] T006 Add `NavigationHistory.Copy()` (a new history with the same places and current index), documented.
- [ ] T007 Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`; all pass as before.

**Split the app session from the window (D1)**

- [ ] T008 Add `Desktop/ViewModels/AppSessionViewModel.cs` and move into it, unchanged, from `MainWindowViewModel`: `sessions`, `dialogs`, `toasts`, `codeEditorPicker`, `codeEditorOpener`, `UnsavedWorkGuard`, startup file and hand-over (`OpenStartupFile`, `OnFileHandedOver`, `HandedOverWork`, `BringToFrontRequested`), `Title`, read-only banner (`IsReadOnly`, `LockBannerText`, `IsTakeOverShown`, `TakeOverCommand`), and the File and Edit commands (New, Open, Save, Save As, Exit, Edit System Code Location, Refresh All Code, Code Editor…, New/Open/Close/Edit/Delete Plan), plus `ConfirmClose`, `CloseOpenSystem` and `CloseRequested`. It holds `Windows` (a list of `MainWindowViewModel`) and `Primary`.
- [ ] T009 Make `MainWindowViewModel` (`Desktop/ViewModels/MainWindowViewModel.cs`) one per window: constructor takes the `AppSessionViewModel`, `bool isPrimary`, its own `IDialogService` and `IToastService?`; keeps `Map` and the View commands (Fit to View … Diffs Only, Find, Layout); exposes `IsPrimary`, `Session`, and forwards `Title`, banner and the session's commands for binding. The session builds the primary window's view model.
- [ ] T010 Update `Desktop/App.axaml.cs` to build `AppSessionViewModel`, then `MainWindow` for `session.Primary`; update `Desktop/Views/MainWindow.axaml(.cs)` bindings to `Session.*` for File/Edit, title and banner; `OnClosing` calls the session.
- [ ] T011 Move the tests in `DesktopTests/ViewModels/MainWindowViewModelTests.cs` and `MainWindowViewModelPlanTests.cs` that exercise File/Edit/title/banner/hand-over into `DesktopTests/ViewModels/AppSessionViewModelTests.cs` and `AppSessionViewModelPlanTests.cs`, unchanged in what they assert; keep View-command tests in `MainWindowViewModelTests.cs`.
- [ ] T012 Run `dotnet test VizArchitect.sln`; all pass as before.

**One tab per window (no tab bar yet)**

- [ ] T013 Add `Desktop/ViewModels/MapTabViewModel.cs` (`Name`, `History` : `NavigationHistory`, `Place` => `History.Current.Place`) and `Desktop/ViewModels/MapTabsViewModel.cs` (`Tabs`, `Active`, starting with one tab on the System level).
- [ ] T014 Make `SystemMapViewModel` read and write history through `Tabs.Active.History` instead of its own `history` field, and add `ShowTab(MapTabViewModel)` (leave the current place with its selection and view, then `ShowPlace(tab.History.Current)` with `RestoreView`). `MainWindowViewModel` owns the `MapTabsViewModel` and hands it to its map.
- [ ] T015 Run `dotnet test VizArchitect.sln`; all pass as before.

---

## Phase 3: A1 — Code grouping is a per-window toggle, never saved (action 11.1, D4)

**Goal:** Group Code by Folder switches only the window's grouping, isn't unsaved work, works while read only, and starts from the language's natural grouping. Core reads take the grouping; plan rules use the natural grouping; the system file no longer holds it.
**Test on its own:** Core unit and integration tests for the reads, starting grouping, plan rules and the store; a desktop unit test and a headless UI test for the toggle.

**CodePort and the C# adapter**

- [ ] T016 [A1] RED: integration suite, `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs` `NaturalGrouping_IsByNamespace`. Fails today: `ICodeAdapter` has no `NaturalGrouping` (doesn't compile). (No suite's When to use asks for adapter constants; this is the only adapter test project.)
- [ ] T017 [A1] GREEN: add `CodeGrouping NaturalGrouping { get; }` to `Port/ICodeAdapter.cs` (documented) and `NaturalGrouping => CodeGrouping.Namespace` to the C# adapter (`PortNet/CSharpCodeAdapter.cs`); update every fake adapter in `CoreTests/Fakes/`.

**Natural groupings and the starting grouping**

- [ ] T018 [P] [A1] RED: unit suite, `CoreTests/Systems/NaturalGroupingsTests.cs`: `For_BuildUnitOfAFolderLanguage_IsFolder` (fake adapter with Folder), `For_PackageOwner_IsNamespace`, `For_UnknownAdapter_IsNamespace`. Fail today: `NaturalGroupings` doesn't exist.
- [ ] T019 [A1] GREEN: add `Core/Systems/NaturalGroupings.cs`, built from `IEnumerable<ICodeAdapter>`; `For(SoftwareSystem, CodeOwner)`. Register it with `AddVizArchitectCore` and pass it from `SystemSessionsApi` to the open system.
- [ ] T020 [P] [A1] RED: unit suite, `CoreTests/Systems/StartingGroupingTests.cs`: `Of_AllBuildUnitsOneLanguage_IsThatLanguagesGrouping`, `Of_MixedGroupings_IsNamespace`, `Of_NoBuildUnits_IsNamespace`. Fail today: no `StartingGrouping`.
- [ ] T021 [A1] GREEN: add `Core/Systems/StartingGrouping.cs` (`Of(system, naturalGroupings)`).
- [ ] T022 [A1] RED: unit suite, `CoreTests/ApiAdapters/SystemMapperTests.cs` `ToDto_GivesStartingGrouping` (a system with a fake folder-language build unit maps to `StartingGrouping == Folder`). Fails today: `SystemDto` has no `StartingGrouping`.
- [ ] T023 [A1] GREEN: in `Api/SystemDto.cs` replace `CodeGrouping` with `StartingGrouping` (documented); `Core/ApiAdapters/SystemMapper.cs` fills it from `StartingGrouping.Of`. Update `Fakes/FakeOpenSystem.cs` and `Fakes/FakeSystemSessions.cs`.
- [ ] T024 [A1] REFACTOR: tidy `NaturalGroupings` / `StartingGrouping` naming and docs; run `dotnet test tests/Core/VizArchitect.Core.Tests`.

**Reads take the caller's grouping**

- [ ] T025 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `CodeMapFor_WithFolderGrouping_ShowsFolders` (the request's `Grouping = Folder` shows folders, with no system setting). Fails today: `CodeMapRequest` has no `Grouping`.
- [ ] T026 [P] [A1] RED: unit suite, `CoreTests/Finding/ItemFinderTests.cs` `Find_WithFolderGrouping_PlacesResultsInFolders`. Fails today: `FindRequest` has no `Grouping`.
- [ ] T027 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `MethodFlowFor_WithFolderGrouping_CrumbsGoThroughFolders`. Fails today: `MethodFlowRequest` has no `Grouping`.
- [ ] T028 [P] [A1] RED: unit suite, `CoreTests/Planning/Feedback/ThreadResolverTests.cs` `ThreadsOn_FolderView_ShowsThreadInsideItsFolder` and `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `ThreadList_WithFolderGrouping_ShowsInFolderLevel`. Fail today: `ThreadViewRef` and `ThreadList` take no grouping.
- [ ] T029 [A1] GREEN: add `CodeGrouping Grouping` to `Api/CodeMapRequest.cs`, `Api/FindRequest.cs`, `Api/MethodFlowRequest.cs`, `Api/ThreadViewRef.cs`, and a `grouping` parameter to `IOpenSystem.ThreadList` (all documented); use them in `Core/ApiAdapters/OpenSystemApi.cs` (lines ~124, ~143, `ThreadsOn`, `ThreadList`), `CodeMapMapper.ToQuery`, `Core/Finding/ItemFinder.cs`, `Core/Planning/Feedback/ThreadResolver.cs`. Update `Fakes/FakeOpenSystem.cs`.
- [ ] T030 [A1] REFACTOR: remove now-unused grouping plumbing in `OpenSystemApi`; run `dotnet test tests/Core/VizArchitect.Core.Tests`.

**Plan rules use the natural grouping**

- [ ] T031 [P] [A1] RED: unit suite, `CoreTests/Planning/Entries/CodeNodeEntryTests.cs` `FieldsIn_RecordsNamespaceParentForCSharp` (a node with both parents records its namespace parent). Fails today: it reads `system.CodeGrouping`, which is removed in T035, so the test is written against `NaturalGroupings` and doesn't compile.
- [ ] T032 [P] [A1] RED: unit suite, `CoreTests/Planning/OverlayMergeTests.cs` `HasNodeNamedLike_MatchesFolderParent` (an entry recorded with a folder parent still counts as already there). Fails today: it compares only `ParentIn(actual.CodeGrouping)`, which is Namespace.
- [ ] T033 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `EditCodeNode_KeyUsesNamespaceParent` and `CoreTests/Planning/PlanItemRefTests.cs` `CodeParentOf_UsesNaturalGrouping`. Fail today: both read `system.CodeGrouping`.
- [ ] T034 [A1] GREEN: use `NaturalGroupings.For(system, owner)` in `Core/Planning/Entries/CodeNodeEntry.cs:43`, `Core/Planning/PlanItemRef.cs:366`, `Core/ApiAdapters/OpenSystemApi.cs:661`; `Core/Planning/OverlayMerge.cs:165` matches `NamespaceParent` or `FolderParent`.

**Remove the saved setting**

- [ ] T035 [A1] GREEN (removal; covered by T025–T034 and T037): delete `SoftwareSystem.CodeGrouping` and `SetCodeGrouping` (`Core/Systems/SoftwareSystem.cs`, `SoftwareSystem.Plans.cs:157`), `Core/Editing/Changes/SetCodeGroupingChange.cs`, `ChangeAction.GroupingSet` (`src/Core/VizArchitect.Domain.Common/ChangeAction.cs`), `IOpenSystem.SetCodeGrouping` and its adapter; delete `CoreTests/Editing/Changes/SetCodeGroupingChangeTests.cs` and update `ChangeSummaryCoverageTests.cs`, `SoftwareSystemTests.cs`, `Fakes/FakeOpenSystem.cs`. Search the repo for each removed name and delete dead references recursively.
- [ ] T036 [A1] RED: integration suite, `CoreIt/Storage/JsonSystemFolderStoreTests.cs` `Save_DoesNotWriteCodeGrouping` and `Load_FileWithCodeGrouping_OpensAndIgnoresIt`. The first fails today: the store writes `codeGrouping`.
- [ ] T037 [A1] GREEN: remove `CodeGrouping` from `Core/Storage/SystemFileDocument.cs` and its read/write in `Core/Storage/JsonSystemFolderStore.cs` (~262, ~1185); make sure an unknown `codeGrouping` field is ignored on read.
- [ ] T038 [A1] REFACTOR: run `dotnet test tests/Core/VizArchitect.Core.Tests` and `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`; clean up.

**Desktop: the window's own grouping**

- [ ] T039 [A1] RED: unit suite, `DesktopTests/ViewModels/MainWindowViewModelTests.cs` `GroupByFolder_SwitchesWindowGrouping_WithoutUnsavedWork` (no `SetCodeGrouping`, `HasUnsavedChanges` stays false, `Map.Grouping == Folder`). Fails today: the command writes to Core.
- [ ] T040 [A1] RED: unit suite, `DesktopTests/ViewModels/MainWindowViewModelTests.cs` `GroupByFolder_WhileReadOnly_IsEnabled` and `SystemMapViewModelTests.cs` `NewMap_StartsAtStartingGrouping` and `CodeLevel_SendsWindowGroupingInRequest`. Fail today: grouping is read from `Current.CodeGrouping` and the command needs `CanEditOpenSystem`.
- [ ] T041 [A1] GREEN: `SystemMapViewModel.Grouping` (observable, starts at `Current.StartingGrouping`; replaces `shownGrouping`; a change calls `FollowGroupingChange`); every request built by `CodeLevelViewModel`, `MethodFlowLevelViewModel`, `FindDialogViewModel`, comment reads and `PlanCommentsViewModel.ThreadList` passes it; `MainWindowViewModel.GroupByFolder` flips it (`CanExecute = HasOpenSystem`); `IsGroupedByFolder` reads it; `PaletteViewModel` and `ToastWording` drop the saved-grouping paths (`Desktop/Text/ToastText.cs` loses the grouping toast).
- [ ] T042 [A1] RED: headless UI suite, `UiTests/ViewMenuTests.cs` `GroupCodeByFolder_ShowsFoldersWithoutStar` (title has no `* ` after the toggle). Fails today: the toggle is unsaved work.
- [ ] T043 [A1] GREEN: wire anything the UI test still needs (menu `IsChecked` binding, read-only enabling in `Desktop/Views/MainWindow.axaml`).
- [ ] T044 [A1] REFACTOR: remove grouping from `ReadOnlyTests`/`UnsavedWorkGuardTests` expectations that no longer apply; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.

## Phase 4: A2 — The command-line app takes `--grouping` (action 21)

**Goal:** `code grouping` is gone, system answers have no `codeGrouping`, and commands that show code take `--grouping`, defaulting to the starting grouping.
**Test on its own:** CLI unit tests.

- [ ] T045 [P] [A2] RED: unit suite, `CliTests/Commands/MapCommandsTests.cs` `MapShow_WithGroupingFolder_ShowsFolders` and `MapShow_WithoutGrouping_UsesStartingGrouping`. Fail today: no `--grouping` option.
- [ ] T046 [P] [A2] RED: unit suite, `CliTests/Commands/FlowCommandsTests.cs` `FlowShow_WithGroupingFolder_CrumbsGoThroughFolders`, `CliTests/Commands/FindCommandTests.cs` `Find_WithGroupingFolder_PlacesInFolders`, `CliTests/Commands/CommentCommandsTests.cs` `CommentList_WithGroupingFolder_ShowsInFolderLevel`. Fail today: no option.
- [ ] T047 [P] [A2] RED: unit suite, `CliTests/Commands/CodeCommandsTests.cs` `CodeGrouping_IsUnknownCommand` and `CliTests/Commands/SystemCommandsTests.cs` `SystemShow_HasNoCodeGroupingField`. Fail today: both exist.
- [ ] T048 [A2] GREEN: add the grouping option and `GroupingOf(parseResult, openSystem)` to `Cli/Commands/CliOptions.cs` (name in `OptionNames.cs`, text in `Cli/Text/CliText.cs`); use it in `MapCommands.cs`, `FlowCommands.cs`, `FindCommand.cs`, `CommentCommands.cs`.
- [ ] T049 [A2] GREEN: remove `CodeCommands.BuildGrouping` and its names, `Cli/Output/CodeGroupingOutput.cs`, `ResultFields.CodeGrouping` and the system `codeGrouping` field, `SystemOutput.CodeGrouping`, `OutputMapper`'s grouping, and their `CliText` entries; fix `CliTests/SampleSystem.cs`. Search for dead references recursively.
- [ ] T050 [A2] REFACTOR: tidy option wiring; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.
- [ ] T051 [A2] Update `docs/cli/` (command reference, answers reference, man page source) for the removed command and field and the new `--grouping` option.

## Phase 5: A3 — The menus change (action 16)

**Goal:** Edit System is in Edit; the buttons above the map are gone; Plan is under File; File and Edit show only in the primary window (secondary windows come in A9).
**Test on its own:** headless UI tests.

- [ ] T052 [P] [A3] RED: headless UI suite, `UiTests/MainWindowTests.cs` `EditMenu_HasEditSystem` (opens the Edit System dialog). Fails today: Edit System is only a button.
- [ ] T053 [P] [A3] RED: headless UI suite, `UiTests/SystemDetailsTests.cs` `MapView_HasNoEditSystemOrRefreshButtons`. Fails today: both buttons exist.
- [ ] T054 [P] [A3] RED: headless UI suite, `UiTests/PlanTests.cs` `PlanSubmenu_IsUnderFile`. Fails today: it's under Edit.
- [ ] T055 [A3] GREEN: in `Desktop/Views/MainWindow.axaml` add Edit → Edit System (bound to the session's command, moved from `SystemMapViewModel.EditSystemDetailsCommand`), move the Plan submenu to File, and bind File and Edit `IsVisible` to `IsPrimary`; in `Desktop/Views/SystemMapView.axaml` remove `EditSystemDetailsButton` and `RefreshAllCodeButton` and their names in `SystemMapView.axaml.cs`; texts in `Desktop/Text/WindowText.cs`.
- [ ] T056 [A3] REFACTOR: update existing UI tests that clicked the removed buttons (`SystemDetailsTests`, `GenerateCodeTests`, `ReadOnlyTests`) to use the menu; run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.

## Phase 6: A4 — Open a node in a new tab; open a new tab (actions 1, 3; D2)

**Goal:** a tab bar under the menus; middle-click, Ctrl + the opening click, Open in New Tab, Ctrl+T and + open tabs (Chrome placement and focus); already-open nodes switch tabs; tabs are named.
**Test on its own:** unit tests for `OpenGesture`, `MapNavigator`, `MapTabsViewModel`; headless UI tests per opening spot.

**Open ways and gestures**

- [ ] T057 [P] [A4] RED: unit suite, `DesktopTests/Map/OpenGestureTests.cs`: `WayOf_DoubleClick_IsInPlace`, `WayOf_MiddleClick_IsNewTabBehind`, `WayOf_CtrlDoubleClick_IsNewTabInFront`, `WayOf_CtrlShiftDoubleClick_IsNewWindow`, `WayOf_CtrlSingleClickInList_IsNewTabInFront` (list mode). Fail today: no `OpenGesture`.
- [ ] T058 [A4] GREEN: add `Desktop/ViewModels/OpenWay.cs` (enum) and `Desktop/Map/OpenGesture.cs` (`WayOf(button, modifiers, clickCount, opensOnSingleClick)`, using `PlatformKeys.CommandModifiers()`).

**Tab strip and navigator**

- [ ] T059 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs`: `OpenTab_InFront_GoesRightAfterActiveAndActivates`, `OpenTab_Behind_GoesRightAfterActiveAndKeepsActive`, `OpenTab_CopiesHistory`, `FindOpen_ReturnsTabOnSamePlace`. Fail today: methods don't exist.
- [ ] T060 [A4] GREEN: `MapTabsViewModel.OpenTab(place, history, isInFront)`, `FindOpen(place)`, `Activate(tab)` in `Desktop/ViewModels/MapTabsViewModel.cs`; `MapTabViewModel.CopyHistory()`.
- [ ] T061 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/MapNavigatorTests.cs`: `Open_InPlace_VisitsInActiveTab`, `Open_NewTab_PlaceOpenInThisWindow_SwitchesToIt`, `Open_NewTab_NotOpen_AddsTab`, `Open_NewTab_SamePlaceAsOrigin_KeepsOriginView`, `OpenSelectedOrCurrent_OneBoxSelected_OpensIt`, `OpenSelectedOrCurrent_SeveralSelected_OpensCurrentPlace`, `OpenCurrent_NeverSwitchesToExistingTab`. Fail today: no `MapNavigator`.
- [ ] T062 [A4] GREEN: add `Desktop/ViewModels/MapNavigator.cs` (`Open(place, way, arrival)`, `OpenSelectedOrCurrent(way)`, `OpenCurrent(way)`); `MainWindowViewModel` owns it; `NewWindow` is a no-op until A9.
- [ ] T063 [A4] RED: unit suite, `DesktopTests/ViewModels/MapTabViewModelTests.cs` `Name_IsLastBreadcrumb` (World, a component's name, a type's name, a flow's member name — name only). Fails today: `Name` is never set.
- [ ] T064 [A4] GREEN: `SystemMapViewModel` names the active tab from the last breadcrumb in `RebuildBreadcrumbs` (as `history.NameCurrent` does), and each new tab once shown.
- [ ] T065 [A4] REFACTOR: tidy `MapTabsViewModel` / `MapNavigator`; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.

**Opening spots pass a way**

- [ ] T066 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `OpenBox_NewTabInFront_AsksNavigatorWithPlace`, and `ComponentLevelViewModelTests.cs` / `SystemLevelViewModelTests.cs` / `WorldLevelViewModelTests.cs` / `MethodFlowLevelViewModelTests.cs` the same for their open. Fail today: the open delegates take no way.
- [ ] T067 [A4] GREEN: change `MapLevelViewModel.OpenBoxCommand` to take `BoxOpenRequest(box, way)` (`Desktop/ViewModels/BoxOpenRequest.cs`), and every level's open delegate to `(target, OpenWay)` → `MapNavigator.Open`; update `SystemMapViewModel` construction of levels and `MapCanvas.BoxOpenCommand` usage.
- [ ] T068 [A4] RED: unit suite, `DesktopTests/ViewModels/MapMenuTests.cs` (or the level tests) `BoxMenu_HasOpenInNewTab_WhereOpenIs`. Fails today: no such item.
- [ ] T069 [A4] GREEN: add Open in New Tab (and Split to New Window, disabled until A9) after Open in each box menu; texts in `Desktop/Text/MapText.cs`.
- [ ] T070 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Jump_WithNewTabInFront_OpensInNewTab`, `PlanCommentsViewModelTests.cs` `ShowThread_InNewTab_OpensThreadThere`, `SystemMapViewModelTests.cs` `GoBack_WithNewTab_OpensBackPlaceInNewTab` and `Breadcrumb_OpenInNewTab_OpensThatLevel`. Fail today: none take a way.
- [ ] T071 [A4] GREEN: `SystemMapViewModel.JumpTo`, `ShowThread`, `GoTo` and back/forward/back-list take an `OpenWay`, and breadcrumbs get a menu (Open in New Tab, Split to New Window) via `BreadcrumbViewModel`; `PlanChangesViewModel`, `PlanCommentsViewModel` pass the way; the arrival (select + center, open thread) runs in the tab that opens.
- [ ] T072 [A4] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.

**Tab bar, keys and gestures in the views**

- [ ] T073 [A4] RED: headless UI suite, `UiTests/TabTests.cs` (new) `CtrlDoubleClickOnBox_OpensFrontTabNamedAfterIt`. Fails today: no tab bar.
- [ ] T074 [A4] GREEN: add `Desktop/Views/MapTabBar.cs` (custom control: draws tabs with name and ×, and a + button; click activates; no dragging yet) under the menus in `Desktop/Views/MainWindow.axaml`, bound to `Tabs`; names as constants for tests.
- [ ] T075 [A4] GREEN: in `Desktop/Map/MapCanvas.cs`, middle-click on a box and Ctrl / Ctrl+Shift double-click go through `OpenGesture` into `BoxOpenCommand`; Ctrl+double-click leaves the selection as it was before the first click (request 1.1.2).
- [ ] T076 [P] [A4] RED: headless UI suite, `UiTests/TabTests.cs` `MiddleClickOnBox_OpensBackgroundTab`, `CtrlT_WithOneBoxSelected_OpensItInFrontTab`, `CtrlT_WithNothingSelected_OpensCurrentPlace`, `PlusButton_OpensCurrentPlace`, `OpeningNodeOpenInAnotherTab_SwitchesToIt`. Fail today until T077.
- [ ] T077 [A4] GREEN: window key binding Ctrl+T → `MainWindowViewModel.NewTabCommand` (`OpenSelectedOrCurrent(NewTabInFront)`), the + button → `OpenCurrent(NewTabInFront)`.
- [ ] T078 [P] [A4] RED: headless UI suite, `UiTests/FindTests.cs` `CtrlDoubleClickResult_OpensNewTabAndSelects`, `UiTests/PlanChangesTests.cs` `CtrlClickChange_OpensNewTab`, `UiTests/PlanCommentsListTests.cs` `CtrlClickRow_OpensThreadInNewTab`, `UiTests/MapNavigationTests.cs` `CtrlClickBack_OpensBackPlaceInNewTab`, `UiTests/BreadcrumbTests.cs` `BreadcrumbMenu_OpenInNewTab`. Fail today: the views don't pass a way.
- [ ] T079 [A4] GREEN: middle-click and Ctrl clicks plus row menus in `Desktop/Views/FindDialog.axaml(.cs)`, `PlanChangesPanel.axaml(.cs)`, the comments list view, the Back/Forward buttons and back list, and breadcrumb menus in `SystemMapView.axaml`, each through `OpenGesture`.
- [ ] T080 [A4] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.

## Phase 7: A5 — Switch tabs and close tabs (actions 5, 6)

**Goal:** clicking a tab shows it with its own view; ×, middle-click, Ctrl+W, Ctrl+F4, Close Tab, Close Other Tabs; the right neighbor becomes active; the last tab closes the window (the primary's: exit, through the session).
**Test on its own:** `MapTabsViewModel` unit tests; headless UI tests.

- [ ] T081 [P] [A5] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs` `Close_Active_ActivatesRightNeighbour`, `Close_LastInRow_ActivatesLeftNeighbour`, `CloseOthers_KeepsOnlyThatTab`, `Close_LastTab_RaisesEmptied`. Fail today: no `Close`.
- [ ] T082 [A5] GREEN: `Close`, `CloseOthers`, `Emptied` event in `MapTabsViewModel`; `MainWindowViewModel` handles `Emptied` by `CloseWindow()` (primary: the session's exit path).
- [ ] T083 [A5] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ShowTab_RestoresThatTabsSelectionAndView`. Fails today if T014 left selection unrestored; otherwise mark as **guard test**.
- [ ] T084 [A5] GREEN: whatever `ShowTab` still lacks.
- [ ] T085 [P] [A5] RED: headless UI suite, `UiTests/TabTests.cs` `ClickTab_ShowsItsLevel`, `CtrlW_ClosesActiveTab`, `CtrlF4_ClosesActiveTab`, `MiddleClickTab_ClosesIt`, `TabMenu_CloseOtherTabs`. Fail today: no close actions.
- [ ] T086 [A5] GREEN: × and middle-click in `MapTabBar`, tab context menu (Close Tab, Close Other Tabs, Split to New Window disabled until A9), window key bindings Ctrl+W and Ctrl+F4 → `CloseTabCommand`; texts in `WindowText`.
- [ ] T087 [A5] REFACTOR: run the desktop unit and UI projects.

## Phase 8: A6 — Each tab keeps its own back/forward history (action 12)

**Goal:** Back, Forward, the back list and Alt+Left/Right use the active tab's history only.
**Test on its own:** unit and headless UI tests.

- [ ] T088 [A6] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `GoBack_UsesActiveTabsHistoryOnly` (two tabs with different visits; Back in tab 2 doesn't reach tab 1's places). Should pass after T014: mark as **guard test**.
- [ ] T089 [A6] RED: headless UI suite, `UiTests/MapNavigationTests.cs` `BackList_ShowsOnlyActiveTabsPlaces` (and refreshes on tab switch). Fails today if the back list isn't re-raised on `ShowTab`.
- [ ] T090 [A6] GREEN: `SystemMapViewModel.ShowTab` raises `NotifyHistoryChanged` and the commands' `CanExecute`.
- [ ] T091 [A6] REFACTOR: run the desktop unit and UI projects.

## Phase 9: A7 — A tab whose node is gone moves up (action 19)

**Goal:** every tab of a window, active or not, whose place no longer exists moves to the nearest place above and is renamed; history is kept.
**Test on its own:** unit tests.

- [ ] T092 [P] [A7] RED: unit suite, `DesktopTests/ViewModels/MapPlaceTests.cs` `Above_FromEachKind_IsOneLevelUp`. Fails if T003's `Above()` is incomplete; otherwise **guard test**.
- [ ] T093 [A7] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ComponentRemoved_InactiveTabOnIt_MovesToSystemLevelAndRenames`. Fails today: only the active history follows a removal.
- [ ] T094 [A7] GREEN: on `Changed`, after `DropLevelsOfRemovedComponents` / closing code and flow levels, walk every tab of the window and move a tab on a gone place to the first `Above()` that `LevelFor` finds, keeping its history (`NavigationHistory.Drop` as today).
- [ ] T095 [A7] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.

## Phase 10: A8 — Find with several tabs (action 17)

**Goal:** Find searches from the active tab's level with the window's grouping; picking a result opens it in place, a new tab or a new window.
**Test on its own:** unit and headless UI tests (the new-tab path is in T078).

- [ ] T096 [A8] RED: unit suite, `DesktopTests/ViewModels/FindDialogViewModelTests.cs` `Search_UsesWindowGroupingAndActiveLevelScope` and `Pick_WithWay_KeepsWay`. Fails today: no grouping in `FindRequest` from the dialog, no way on the pick.
- [ ] T097 [A8] GREEN: `FindDialogViewModel` takes the grouping and keeps `PickedWay`; `MainWindowViewModel.Find` passes `Map.Grouping` and `Map.Level.FindScope`, then `Map.JumpTo(dialog.Picked, dialog.PickedWay)`; the dialog is owned by its window (window's `IDialogService`).
- [ ] T098 [A8] REFACTOR: run the desktop unit tests.

## Phase 11: A9 — Open a node in a new window; open a new window (actions 2, 4; D1)

**Goal:** Ctrl+Shift + the opening click, Split to New Window, Ctrl+Shift+N and View → Add New Window open a secondary window (no File/Edit) with one tab, a copy of the history, and the source window's view.
**Test on its own:** `AppSessionViewModel` unit tests; headless UI tests.

- [ ] T099 [P] [A9] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `OpenWindow_AddsSecondaryWindowWithOneTabOnPlace`, `OpenWindow_CopiesSourceTabsHistory`, `OpenWindow_RaisesWindowOpened`. Fail today: no `OpenWindow`.
- [ ] T100 [A9] GREEN: `AppSessionViewModel.OpenWindow(from, place)` builds a `MainWindowViewModel(isPrimary: false)` with its own dialog and toast services from factories passed in at startup (`Func<MainWindowViewModel, IDialogService>`, `Func<…, IToastService>`), adds it to `Windows`, raises `WindowOpened`; `MapNavigator.Open(…, NewWindow)` calls it.
- [ ] T101 [A9] RED: unit suite, `DesktopTests/ViewModels/MapNavigatorTests.cs` `Open_NewWindow_PlaceOpenInThisWindow_StillOpensWindow` and `OpenSelectedOrCurrent_NewWindow_SeveralSelected_OpensCurrentPlace`. Fail today until T100 wires the call.
- [ ] T102 [A9] GREEN: finish `MapNavigator`'s `NewWindow` path; enable Split to New Window in box, breadcrumb and tab menus.
- [ ] T103 [A9] REFACTOR: run the desktop unit tests.
- [ ] T104 [A9] RED: headless UI suite, `UiTests/WindowTests.cs` (new) `CtrlShiftDoubleClickOnBox_OpensSecondaryWindowWithoutFileOrEdit`. Fails today: startup never opens a second window.
- [ ] T105 [A9] GREEN: `Desktop/App.axaml.cs` handles `WindowOpened`: new `MainWindow(viewModel)` with `AvaloniaDialogService(() => thatWindow)` and `AvaloniaToastService(() => thatWindow.Toasts)`, shown; `UiTests/TestAppBuilder.cs` gets a helper to find the session's windows.
- [ ] T106 [P] [A9] RED: headless UI suite, `UiTests/WindowTests.cs` `CtrlShiftN_WithNothingSelected_OpensWindowOnCurrentPlace`, `ViewMenu_AddNewWindow_OpensWindow`, `SecondaryWindow_CtrlS_Saves`, `SplitToNewWindow_FromFindAndChangeList`. Fail today: no key binding, menu item or secondary shortcuts.
- [ ] T107 [A9] GREEN: View → Add New Window (`Desktop/Views/MainWindow.axaml`, `WindowText.AddNewWindow`), key bindings Ctrl+Shift+N in every window, and File/Edit shortcut key bindings bound to the session's commands in every window (`MainWindow.axaml.cs SetMenuShortcuts` binds the commands even when the menu is hidden); Ctrl+Shift + opening click in Find, change list, comments list, back/forward via `OpenGesture`.
- [ ] T108 [A9] REFACTOR: run the desktop UI tests.

## Phase 12: A10 — Each window keeps its own View choices and per-box view actions (action 11)

**Goal:** a new window starts with copies of its source window's View choices (grouping included), each level's hidden/expanded/collapsed boxes and hidden connections, box positions, and plan changes panel state; afterwards they differ per window.
**Test on its own:** unit tests for the copies; a headless UI test with two windows.

- [ ] T109 [P] [A10] RED: unit suite, `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `ViewStateCopy_ThenApply_KeepsHiddenExpandedAndCollapsed`, and the same in `ComponentLevelViewModelTests.cs`, `MethodFlowLevelViewModelTests.cs` (collapsed paths, opened used members), `WorldLevelViewModelTests.cs`, `SystemLevelViewModelTests.cs`, `ConnectionVisibilityTests.cs` (hidden connections). Fail today: no `ViewStateCopy`.
- [ ] T110 [A10] GREEN: add `Desktop/ViewModels/LevelViewState.cs` and `MapLevelViewModel.ViewStateCopy()` / `ApplyViewState(LevelViewState)`, overridden where a level keeps more.
- [ ] T111 [A10] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ApplyViewState_CopiesViewChoicesGroupingAndLevels` and `AfterCopy_ChangingOneWindowLeavesTheOther`. Fails today: no `ViewStateCopy` on the map.
- [ ] T112 [A10] GREEN: `SystemMapViewModel.ViewStateCopy()` / `ApplyViewState()` (View choices: platform libraries, external packages, other build units, Diffs Only, layout, hidden labels, grouping; each kept level's `LevelViewState` by `MapPlace`, applied to `LevelFor(place)`); `AppSessionViewModel.OpenWindow` applies it.
- [ ] T113 [A10] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Width_AndIsHidden_AreCopiedToNewWindow`. Fails today: width lives in the view.
- [ ] T114 [A10] GREEN: move the change list width into `PlanChangesViewModel.Width` (bound two-way from `Desktop/Views/PlanChangesPanel.axaml.cs`) and include it (and `IsHidden` from A14, defaulting false here) in the map's copy.
- [ ] T115 [A10] RED: unit suite, `DesktopTests/Map/BoxPlacementsTests.cs` `CopyFrom_KeepsEachBoxPosition`. Fails today: no copy.
- [ ] T116 [A10] GREEN: `BoxPlacements.CopyFrom(other)` and `MapCanvas.CopyLayoutFrom(MapCanvas source, Func<MapLevelViewModel, MapLevelViewModel?> sameLevelIn)`; `App.axaml.cs` calls it for a new window from its source window's canvas, matching levels by `MapPlace`.
- [ ] T117 [A10] RED: headless UI suite, `UiTests/WindowTests.cs` `HideInOneWindow_DoesNotHideInTheOther` and `NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping`. Fail today until T112/T116 are wired in startup.
- [ ] T118 [A10] GREEN: anything the UI tests still need (copy order: view model state before the canvas lays out).
- [ ] T119 [A10] REFACTOR: run the desktop unit and UI projects.

## Phase 13: A11 — Close a window (action 7)

**Goal:** a secondary window's X, Ctrl+Shift+W or last tab closes only it and never asks; the primary's asks about unsaved work and closes every window; Cancel keeps them all.
**Test on its own:** session unit tests; headless UI tests.

- [ ] T120 [P] [A11] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `CloseWindow_Secondary_RemovesOnlyItAndNeverAsks`, `ConfirmExit_Cancel_KeepsEveryWindow`, `ConfirmExit_Discard_ClosesEveryWindowAndTheSystem`. Fail today: no `CloseWindow` / exit closes only one window.
- [ ] T121 [A11] GREEN: `AppSessionViewModel.CloseWindow(window)` (secondary: `Map.Close()`, remove, raise `WindowClosed`), `ConfirmExit()` (guard, then raise `CloseAllRequested`, close the open system); `MainWindowViewModel.CloseWindowCommand`.
- [ ] T122 [A11] REFACTOR: run the desktop unit tests.
- [ ] T123 [P] [A11] RED: headless UI suite, `UiTests/WindowTests.cs` `SecondaryWindowCloseButton_ClosesOnlyIt_PrimaryAndSystemStayOpen` (the request's must-not-break case), `CtrlShiftW_InSecondary_ClosesOnlyIt`, `ClosingSecondarysLastTab_ClosesIt`, `PrimaryClose_WithUnsavedWork_AsksThenClosesAll`, `PrimaryClose_Cancel_KeepsAllOpen`. Fail today: closing goes through the one-window path.
- [ ] T124 [A11] GREEN: `Desktop/Views/MainWindow.axaml.cs` `OnClosing` branches on `IsPrimary` (secondary: `Session.CloseWindow`, no question; primary: today's confirm path, then `CloseAllRequested` closes every other window); Ctrl+Shift+W key binding → `CloseWindowCommand`; `App.axaml.cs` sets `desktop.ShutdownMode = ShutdownMode.OnMainWindowClose` and closes windows on `WindowClosed`.
- [ ] T125 [A11] REFACTOR: run the desktop UI tests.

## Phase 14: A12 — One system, seen and changed from every window (actions 13, 14)

**Goal:** every window's title shows the same `*`; changes from any window show at once in all; plans open and close for all; toasts show in the window that made the change (reload toast in the active window); one cut item works across windows.
**Test on its own:** unit and headless UI tests.

- [ ] T126 [P] [A12] RED: headless UI suite, `UiTests/WindowTests.cs` `ChangeInSecondary_BothTitlesShowStar` and `AddComponentInOneWindow_ShowsInTheOther`. Should pass once windows share the session's `Title` and the one open system: mark as **guard tests**.
- [ ] T127 [P] [A12] RED: headless UI suite, `UiTests/WindowTests.cs` `OpenPlanFromPrimary_SecondaryShowsPlan` and `ClosePlan_TurnsOffDiffsOnlyInEveryWindow`. **Guard tests** if each map already follows `Changed`; otherwise they fail for the window that doesn't.
- [ ] T128 [A12] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `Changed_ToastShowsInWindowThatStartedTheWrite` and `FolderChanged_ToastShowsInActiveWindow`. Fails today: toasts go to one service.
- [ ] T129 [A12] GREEN: `MapActivity` raises `WriteStarted`; the session notes the window whose map started the last write and shows `Changed` summaries through that window's `IToastService`; `FolderChanged` uses the active window's (the session tracks the active window from each window's `Activated`, raised by `MainWindow.axaml.cs`).
- [ ] T130 [A12] RED: unit suite, `DesktopTests/ViewModels/CodeMoveMenuTests.cs` `CutInOneWindow_MarksIsCutInOtherWindowsLevels`, `PasteInOtherWindow_MovesTheItem`, `EscInAnyWindow_ClearsCutEverywhere`. Fail today: `Cut` lives on each `SystemMapViewModel`.
- [ ] T131 [A12] GREEN: add `Desktop/ViewModels/SharedCodeCut.cs` (observable `Cut`, `Targets`), owned by `AppSessionViewModel` and passed to each window's `SystemMapViewModel`; move `Cut`/`CutCode`/`ClearCut`/targets logic from `SystemMapViewModel.CodeMoves.cs` to read and write it, and every window's levels re-mark `IsCut` when it changes; the plan closing clears it once.
- [ ] T132 [A12] REFACTOR: run the desktop unit and UI projects.

## Phase 15: A13 — Close, open or start another system (actions 18, 20)

**Goal:** after the unsaved-work prompt, every secondary window closes and the primary has one World tab of the new system; nothing about tabs or windows is saved.
**Test on its own:** unit and headless UI tests.

- [ ] T133 [A13] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `OpenSystem_ClosesSecondaryWindows_PrimaryHasOneWorldTab` and `NewSystem_Cancelled_KeepsWindows`. Fails today: the primary keeps its tabs and secondaries stay.
- [ ] T134 [A13] GREEN: the session's `Show(openSystem)` closes every secondary window (`CloseWindow`) and resets the primary's `MapTabsViewModel` to one World tab, with the new map's grouping at its `StartingGrouping`.
- [ ] T135 [A13] RED: headless UI suite, `UiTests/WindowTests.cs` `OpenAnotherSystem_ClosesSecondaryWindows`. Fails today until T134.
- [ ] T136 [A13] REFACTOR: run the desktop unit and UI projects.

## Phase 16: A14 — Hide the plan changes panel (action 15)

**Goal:** while a plan is open, the panel hides to a thin strip at the map's edge; clicking it brings it back; kept per window.
**Test on its own:** unit and headless UI tests.

- [ ] T137 [A14] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Hide_ThenShow_TogglesIsHidden` (separate from `IsCollapsed`). Fails today: no `IsHidden`.
- [ ] T138 [A14] GREEN: `PlanChangesViewModel.IsHidden` with `HideCommand` / `ShowCommand`.
- [ ] T139 [A14] RED: headless UI suite, `UiTests/PlanChangesTests.cs` `HideButton_ShowsEdgeStrip_ClickStripBringsPanelBack`. Fails today: no hide button.
- [ ] T140 [A14] GREEN: hide button and edge strip in `Desktop/Views/PlanChangesPanel.axaml(.cs)` (names as constants, texts in `MapText`).
- [ ] T141 [A14] REFACTOR: run the desktop unit and UI projects.

## Phase 17: A15 — Reorder, detach and join tabs by dragging (actions 8, 9, 10; D3)

**Goal:** Chrome-style drag: tabs slide aside while reordering; about 5 mm off the bar the tab becomes a window under the pointer; dropping on another window's bar joins it at the half it's over; a secondary's only tab drags its window; the primary's last tab can't come off.
**Test on its own:** unit tests for the math and the tab moves; headless UI tests for reorder and the menu path; a manual check on Linux (X11 and Wayland) for the live window.

- [ ] T142 [P] [A15] RED: unit suite, `DesktopTests/Map/TabDropSpotTests.cs` `IndexAt_FirstHalfOfTab_IsBeforeIt`, `IndexAt_SecondHalf_IsAfterIt`, `IndexAt_PastLastTab_IsEnd`. Fail today: no class.
- [ ] T143 [P] [A15] RED: unit suite, `DesktopTests/Map/TabDetachRuleTests.cs` `IsDetached_UnderFiveMillimetres_IsFalse`, `IsDetached_PastFiveMillimetres_IsTrue`, `IsDetached_ScalesWithRenderScaling`. Fail today: no class.
- [ ] T144 [A15] GREEN: `Desktop/Map/TabDropSpot.cs` and `Desktop/Map/TabDetachRule.cs` (5 mm at 96 device-independent pixels per inch; the distance a named constant).
- [ ] T145 [P] [A15] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs` `Move_ReordersTab`, `TakeOut_LastTabOfPrimary_IsRefused`, `CanTakeOut_LastTabOfSecondary_IsTrue`, `Insert_AtIndex_KeepsTabsHistory`. Fail today: methods missing.
- [ ] T146 [A15] GREEN: `Move`, `TakeOut`, `Insert`, `CanTakeOut` in `MapTabsViewModel` (the primary flag comes from its window).
- [ ] T147 [A15] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `SplitToNewWindow_MovesTabWithItsHistory_CopiesSourceView`, `JoinTab_IntoOtherWindow_TakesThatWindowsView_ClosesEmptiedSecondary`. Fail today: no split or join.
- [ ] T148 [A15] GREEN: `AppSessionViewModel.SplitToNewWindow(tab, from, screenPoint)` and `JoinTab(tab, from, to, index)` (close `from` when it's a secondary left with no tabs); the target map shows the tab through its own `LevelFor`.
- [ ] T149 [A15] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
- [ ] T150 [A15] RED: headless UI suite, `UiTests/TabTests.cs` `DragTabAlongBar_Reorders` and `TabMenu_SplitToNewWindow_MovesTabToNewWindow`. Fail today: no dragging and the menu item is disabled.
- [ ] T151 [A15] GREEN: in `Desktop/Views/MapTabBar.cs`, press captures the pointer; moves within the bar use `TabDropSpot` and slide the other tabs with a short composition animation; release calls `Move`; enable Split to New Window in the tab menu.
- [ ] T152 [A15] GREEN: add `Desktop/Views/TabDragCoordinator.cs` (built in `App.axaml.cs`; `Register(window, bar)` on `WindowOpened`, unregister on close; `BarAt(screenPoint)` from each bar's screen bounds); past `TabDetachRule`, the bar asks the session to split (or, for a secondary's only tab, moves that window) and the dragged window follows the pointer (`Window.Position`); over another bar, that bar opens a gap at `TabDropSpot`; release over it calls `JoinTab`, elsewhere leaves the window there.
- [ ] T153 [A15] RED: headless UI suite, `UiTests/TabTests.cs` `DragOffBarPastThreshold_DetachesIntoNewWindow` (headless pointer events with screen points). Fails today until T152. If headless mode can't move a window, keep only the view-model path (T147) and record that in the test file.
- [ ] T154 [A15] REFACTOR: tidy the drag state into small methods; run the desktop unit and UI projects.
- [ ] T155 [A15] Manual check (no automated suite fits): run the app on Linux X11 and Wayland and on Windows if available; reorder, detach, move a secondary by its only tab, join another window at each half, and try to detach the primary's last tab. Note what differs on Wayland in the PR.

## Final phase: Polish

- [ ] T156 [P] Apply `architecture/doc-changes.md` to `docs/architecture/services.md`, `components/vizarchitect-app-desktop/{README,conventions,components,component-diagram}.md`, `components/vizarchitect-app-cli/components.md`, and `modules/VizArchitect.{CodePort,CodePort.Net,Core.Api,Core}.md`.
- [ ] T157 [P] Create the domain docs for the new concepts: run `/mich-docs-init-domain-concept "Map Tab" Workspace` and `/mich-docs-init-domain-concept "Map Window" Workspace`.
- [ ] T158 [P] Apply the request's **Domain changes** redefinitions to `docs/domain/map/system.md`, `map/code/namespace.md`, `map/code/code-folder.md`, `map/code/code-file.md`, `planning/plan.md`, `adapters/language-adapter.md`.
- [ ] T159 Search the repository for every name removed in this change (`SetCodeGrouping`, `SetCodeGroupingChange`, `GroupingSet`, `CodeGroupingOutput`, `EditSystemDetailsButton`, `RefreshAllCodeButton`, `SystemMapViewModel.Cut`, `shownGrouping`) and delete any dead reference, recursively.
- [ ] T160 Run `dotnet test VizArchitect.sln`; everything passes (compare with T001).
- [ ] T161 Check the working tree is clean of stray files; run the `/simplify` or `mich-revise-code-style` review on the change set if wanted.

---

## Dependencies (action completion order)

```text
Setup → Foundational (places, session split, one tab)
  → A1 grouping (Core first) → A2 CLI
  → A3 menus
  → A4 new tabs → A5 switch/close → A6 per-tab history → A7 lost node → A8 Find
  → A9 new windows → A10 per-window view → A11 close window → A12 shared system → A13 switch system
  → A14 hide panel (needs only A4's window layout; can run any time after Foundational)
  → A15 drag tabs (needs A5, A9, A10, A11)
  → Polish
```

- A2 needs A1's Core.Api changes. A3 needs the session split. A8's new-window path needs A9.
- A14 is independent of A4–A13 except that A10 copies its `IsHidden`.

## Parallel examples

| Action | Can run together |
|---|---|
| A1 | T018, T020 (different classes); T025–T028 (different test files); T031–T033 |
| A2 | T045, T046, T047 |
| A3 | T052, T053, T054 |
| A4 | T057, T059, T061 (gesture, tabs, navigator tests); T066, T070; T076, T078 |
| A5 | T081 with T085 |
| A7 | T092 with T093 |
| A9 | T099 with T101; T104 then T106 |
| A10 | T109, T113, T115 |
| A11 | T120 with T123 |
| A12 | T126, T127 (guards) with T128, T130 |
| A15 | T142, T143, T145 |
| Polish | T156, T157, T158 |

## Implementation strategy

1. **First increment: Foundational + A1 + A2.** A per-window grouping that isn't saved, with the
   CLI's `--grouping`. It ships value alone (grouping no longer marks the system unsaved) and lands
   the Core.Api change before the UI work.
2. **Tabs in one window: A3–A8.** Menus, opening tabs, switching and closing, per-tab history,
   lost nodes, Find. Each phase leaves the app usable.
3. **Several windows: A9–A13.** New windows, per-window view copies, closing rules, the shared
   system, switching systems.
4. **A14** any time after Foundational.
5. **A15 last.** The riskiest part (platform differences); everything before it works without
   dragging, through the tab menu's Split to New Window.

## Summary

- **Total tasks:** 161.
- **Per action:** Setup 2, Foundational 13, A1 29, A2 7, A3 5, A4 24, A5 7, A6 4, A7 4, A8 3, A9 10,
  A10 11, A11 6, A12 7, A13 4, A14 5, A15 14, Polish 6.
- **Test suites with a missing or `TBD` When to use:** none. Performance and release suites don't
  apply: nothing here grows with system size beyond what each level already does, and no
  dependency changes.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**

- C2: added `BoxOpenRequest` (T067), `LevelViewState` (T110), `SharedCodeCut` (T131),
  `TabDragCoordinator` (T152) and `MapCanvas.CopyLayoutFrom` (T116), which were only in the class
  diagram.
- C4: A15's live-window drag has a RED UI test with a fallback (T153), plus a manual check (T155)
  for what headless mode can't show.
- C5: the store change got an integration test (T036), since `Storage` is the integration suite's
  When to use; the adapter's `NaturalGrouping` test (T016) sits in the adapter integration project,
  the only adapter test project.
- C3: the domain doc tasks (T157, T158) trace to the request's **Domain changes**.
