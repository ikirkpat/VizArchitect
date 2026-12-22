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

- [x] T001 Run `dotnet test VizArchitect.sln` on the current main and note any test already failing, so later phases aren't blamed for it.
- [x] T002 Invoke the `mich-write-code` skill to load the component, module and code-style conventions before any code is written.

## Phase 2: Foundational (blocks every action)

Pure refactors: no behavior changes, so no RED tasks. Each ends with a suite run.

**Map places instead of level objects in history**

- [x] T003 Add `Desktop/ViewModels/MapPlace.cs`: a `sealed record` with `Kind` (`MapPlaceKind` enum: World, System, Component, Code, Flow), `ComponentId?`, `CodeScopeRef? Scope`, `CodeBoxRef? Member`, static factories (`World`, `SystemLevel`, `ForComponent`, `ForCode`, `ForFlow`) and `Above()` (the place one level up: flow → its type's code scope; code → parent scope, build unit → component; component → system; system → world). Documented with `///`.
  - *Changed while building:* `MapPlaceKind` is its own file (`MapPlaceKind.cs`), as the project keeps one type per file. `Above()` steps from a code node's level or a flow straight to its build unit's (or package's) top, since a code scope doesn't name its parent; covered by `DesktopTests/ViewModels/MapPlaceTests.cs`.
- [x] T004 Add `SystemMapViewModel.LevelFor(MapPlace)` and `PlaceOf(MapLevelViewModel)` in `Desktop/ViewModels/SystemMapViewModel.cs`, reusing `OpenComponent` / `OpenCode` / `OpenFlowLevel`'s cache lookups (`componentLevels`, `codeLevels`, `flowLevels`, `worldLevel`, `systemLevel`) without changing `Level`.
- [x] T005 Change `HistoryPlace` (`Desktop/ViewModels/NavigationHistory.cs` and its record file) to hold `MapPlace Place` instead of `MapLevelViewModel Level`; `Visit(MapPlace)`, `Drop` compares places. Update `SystemMapViewModel` (`ShowPlace`, `MoveThroughHistory`, `ReturnIfArriving`, `ForgetGonePlace`, `history.Visit` calls) to resolve places with `LevelFor`. Update `DesktopTests/ViewModels/NavigationHistoryTests.cs` (if present) and any test building `HistoryPlace`.
  - *Changed while building:* `HistoryPlace` keeps pointing at the window's level object. Gone detection (a closed level) and component ID changes (the level follows the new ID) depend on it, and every tab of a window shares that window's level objects. A history is translated to another window's levels only when a tab crosses windows (`NavigationHistory.CopyFor`, through `PlaceOf` / `LevelFor`). `MapPlace` and `LevelFor` stay as designed.
- [x] T006 Add `NavigationHistory.Copy()` (a new history with the same places and current index), documented.
  - *Changed while building:* `Copy()` and `CopyFor(levelIn)`, with unit tests in `NavigationHistoryTests` (`Copy_KeepsThePlacesAndWhichIsCurrent`, `Copy_ThenVisit_LeavesTheOriginalAlone`, `CopyFor_ShowsEachPlaceWithTheOtherWindowsLevel`), written just after the code rather than before it.
- [x] T007 Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`; all pass as before.

**Split the app session from the window (D1)**

- [x] T008 Add `Desktop/ViewModels/AppSessionViewModel.cs` and move into it, unchanged, from `MainWindowViewModel`: `sessions`, `dialogs`, `toasts`, `codeEditorPicker`, `codeEditorOpener`, `UnsavedWorkGuard`, startup file and hand-over (`OpenStartupFile`, `OnFileHandedOver`, `HandedOverWork`, `BringToFrontRequested`), `Title`, read-only banner (`IsReadOnly`, `LockBannerText`, `IsTakeOverShown`, `TakeOverCommand`), and the File and Edit commands (New, Open, Save, Save As, Exit, Edit System Code Location, Refresh All Code, Code Editor…, New/Open/Close/Edit/Delete Plan), plus `ConfirmClose`, `CloseOpenSystem` and `CloseRequested`. It holds `Windows` (a list of `MainWindowViewModel`) and `Primary`.
  - *Changed while building:* The session also keeps the opening overlay (`IsOpening`, `OpeningText`), since opening a system belongs to File → Open. It shows a system in every window through `MainWindowViewModel.ShowSystem`, and works on the primary window's map (`Primary.Map`) for File and Edit.
- [x] T009 Make `MainWindowViewModel` (`Desktop/ViewModels/MainWindowViewModel.cs`) one per window: constructor takes the `AppSessionViewModel`, `bool isPrimary`, its own `IDialogService` and `IToastService?`; keeps `Map` and the View commands (Fit to View … Diffs Only, Find, Layout); exposes `IsPrimary`, `Session`, and forwards `Title`, banner and the session's commands for binding. The session builds the primary window's view model.
  - *Changed while building:* The window doesn't forward the session's members; its XAML binds `Session.*` directly (T010), so nothing is copied. The window's toast service comes with T129, where toasts start going to the window that made the change.
- [x] T010 Update `Desktop/App.axaml.cs` to build `AppSessionViewModel`, then `MainWindow` for `session.Primary`; update `Desktop/Views/MainWindow.axaml(.cs)` bindings to `Session.*` for File/Edit, title and banner; `OnClosing` calls the session.
- [x] T011 Move the tests in `DesktopTests/ViewModels/MainWindowViewModelTests.cs` and `MainWindowViewModelPlanTests.cs` that exercise File/Edit/title/banner/hand-over into `DesktopTests/ViewModels/AppSessionViewModelTests.cs` and `AppSessionViewModelPlanTests.cs`, unchanged in what they assert; keep View-command tests in `MainWindowViewModelTests.cs`.
  - *Changed while building:* `MainWindowViewModelTests.cs` and `MainWindowViewModelPlanTests.cs` were renamed to `AppSessionViewModelTests.cs` / `AppSessionViewModelPlanTests.cs`. The View-menu tests (Fit to View, Reset Layout, Group by Folder, Show …, Find, Layout) moved to a new `MainWindowViewModelTests.cs`, which reaches the window through `session.Primary`. The headless UI tests build their window from `new AppSessionViewModel(…).Primary`. All 791 unit and 269 UI tests are kept.
- [x] T012 Run `dotnet test VizArchitect.sln`; all pass as before.

**One tab per window (no tab bar yet)**

- [x] T013 Add `Desktop/ViewModels/MapTabViewModel.cs` (`Name`, `History` : `NavigationHistory`, `Place` => `History.Current.Place`) and `Desktop/ViewModels/MapTabsViewModel.cs` (`Tabs`, `Active`, starting with one tab on the System level).
  - *Changed while building:* `MapTabViewModel` holds `Current` (the history's current `HistoryPlace`) instead of a `Place`, as T005 kept level objects in the history. `NameCurrent` names the place in the history and on the tab. `MapTabsViewModel` takes its first tab in its constructor.
- [x] T014 Make `SystemMapViewModel` read and write history through `Tabs.Active.History` instead of its own `history` field, and add `ShowTab(MapTabViewModel)` (leave the current place with its selection and view, then `ShowPlace(tab.History.Current)` with `RestoreView`). `MainWindowViewModel` owns the `MapTabsViewModel` and hands it to its map.
  - *Changed while building:* The map builds and owns its `MapTabsViewModel` (`SystemMapViewModel.Tabs`), since a tab's history points at the map's own level objects and lives exactly as long as the map. The window reaches its tabs through `Map.Tabs`, so the 77 places that build a map stay as they are.
- [x] T015 Run `dotnet test VizArchitect.sln`; all pass as before.

---

## Phase 3: A1 — Code grouping is a per-window toggle, never saved (action 11.1, D4)

**Goal:** Group Code by Folder switches only the window's grouping, isn't unsaved work, works while read only, and starts from the language's natural grouping. Core reads take the grouping; plan rules use the natural grouping; the system file no longer holds it.
**Test on its own:** Core unit and integration tests for the reads, starting grouping, plan rules and the store; a desktop unit test and a headless UI test for the toggle.

**CodePort and the C# adapter**

- [x] T016 [A1] RED: integration suite, `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs` `NaturalGrouping_IsByNamespace`. Fails today: `ICodeAdapter` has no `NaturalGrouping` (doesn't compile). (No suite's When to use asks for adapter constants; this is the only adapter test project.)
- [x] T017 [A1] GREEN: add `CodeGrouping NaturalGrouping { get; }` to `Port/ICodeAdapter.cs` (documented) and `NaturalGrouping => CodeGrouping.Namespace` to the C# adapter (`PortNet/CSharpCodeAdapter.cs`); update every fake adapter in `CoreTests/Fakes/`.

**Natural groupings and the starting grouping**

- [x] T018 [P] [A1] RED: unit suite, `CoreTests/Systems/NaturalGroupingsTests.cs`: `For_BuildUnitOfAFolderLanguage_IsFolder` (fake adapter with Folder), `For_PackageOwner_IsNamespace`, `For_UnknownAdapter_IsNamespace`. Fail today: `NaturalGroupings` doesn't exist.
- [x] T019 [A1] GREEN: add `Core/Systems/NaturalGroupings.cs`, built from `IEnumerable<ICodeAdapter>`; `For(SoftwareSystem, CodeOwner)`. Register it with `AddVizArchitectCore` and pass it from `SystemSessionsApi` to the open system.
  - *Changed while building:* `NaturalGroupings` isn't registered with the service collection. `OpenSystemApi` already gets every adapter, so it builds its own `NaturalGroupings` from them. It also has `Of(BuildUnit)`, which `StartingGrouping` uses.
- [x] T020 [P] [A1] RED: unit suite, `CoreTests/Systems/StartingGroupingTests.cs`: `Of_AllBuildUnitsOneLanguage_IsThatLanguagesGrouping`, `Of_MixedGroupings_IsNamespace`, `Of_NoBuildUnits_IsNamespace`. Fail today: no `StartingGrouping`.
- [x] T021 [A1] GREEN: add `Core/Systems/StartingGrouping.cs` (`Of(system, naturalGroupings)`).
- [x] T022 [A1] RED: unit suite, `CoreTests/ApiAdapters/SystemMapperTests.cs` `ToDto_GivesStartingGrouping` (a system with a fake folder-language build unit maps to `StartingGrouping == Folder`). Fails today: `SystemDto` has no `StartingGrouping`.
  - *Changed while building:* `SystemMapper.ToDto` now takes the `NaturalGroupings`. The old `ToDto_MapsCodeGrouping` test is removed with the field it tested.
- [x] T023 [A1] GREEN: in `Api/SystemDto.cs` replace `CodeGrouping` with `StartingGrouping` (documented); `Core/ApiAdapters/SystemMapper.cs` fills it from `StartingGrouping.Of`. Update `Fakes/FakeOpenSystem.cs` and `Fakes/FakeSystemSessions.cs`.
  - *Changed while building:* Until T035/T041/T049 remove the saved grouping, the desktop and CLI read `StartingGrouping` where they read `CodeGrouping`, and `FakeOpenSystem.SetCodeGrouping` sets it.
- [x] T024 [A1] REFACTOR: tidy `NaturalGroupings` / `StartingGrouping` naming and docs; run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - *Changed while building:* No cleanup needed: names and docs follow the design.

**Reads take the caller's grouping**

- [x] T025 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `CodeMapFor_WithFolderGrouping_ShowsFolders` (the request's `Grouping = Folder` shows folders, with no system setting). Fails today: `CodeMapRequest` has no `Grouping`.
  - *Changed while building:* `SetCodeGrouping_RaisesChanged_AndCodeMapUsesIt` became `CodeMapFor_WithFolderGrouping_ShowsFolders`.
- [x] T026 [P] [A1] RED: unit suite, `CoreTests/Finding/ItemFinderTests.cs` `Find_WithFolderGrouping_PlacesResultsInFolders`. Fails today: `FindRequest` has no `Grouping`.
  - *Changed while building:* `Find_FollowsTheSystemsGrouping` became `Find_WithFolderGrouping_PlacesResultsInFolders`; `ItemFinder.Find` takes the grouping.
- [x] T027 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `MethodFlowFor_WithFolderGrouping_CrumbsGoThroughFolders`. Fails today: `MethodFlowRequest` has no `Grouping`.
- [x] T028 [P] [A1] RED: unit suite, `CoreTests/Planning/Feedback/ThreadResolverTests.cs` `ThreadsOn_FolderView_ShowsThreadInsideItsFolder` and `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `ThreadList_WithFolderGrouping_ShowsInFolderLevel`. Fail today: `ThreadViewRef` and `ThreadList` take no grouping.
  - *Changed while building:* Tested where the view is worked out: `CoreTests/Planning/Feedback/ThreadShownPlaceTests.cs` `For_ATypeTarget_InAFolderView_IsItsFile`. `ThreadShownPlace.For`, `PlanItemRef.ParentOf` and `IsInside` take a grouping, and `ThreadList(grouping)` passes it through `ThreadMapper.ListedOf`. Thread resolution (`ThreadResolver`) is worked out once per read snapshot for every view, so it stays by namespace.
- [x] T029 [A1] GREEN: add `CodeGrouping Grouping` to `Api/CodeMapRequest.cs`, `Api/FindRequest.cs`, `Api/MethodFlowRequest.cs`, `Api/ThreadViewRef.cs`, and a `grouping` parameter to `IOpenSystem.ThreadList` (all documented); use them in `Core/ApiAdapters/OpenSystemApi.cs` (lines ~124, ~143, `ThreadsOn`, `ThreadList`), `CodeMapMapper.ToQuery`, `Core/Finding/ItemFinder.cs`, `Core/Planning/Feedback/ThreadResolver.cs`. Update `Fakes/FakeOpenSystem.cs`.
  - *Changed while building:* The request fields default to `Namespace`, like the other optional request fields, so existing callers keep compiling; `ThreadList(grouping)` is required. Until T041, the desktop passes `Current.StartingGrouping`.
- [x] T030 [A1] REFACTOR: remove now-unused grouping plumbing in `OpenSystemApi`; run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - *Changed while building:* Nothing left to remove in `OpenSystemApi`.

**Plan rules use the natural grouping**

- [x] T031 [P] [A1] RED: unit suite, `CoreTests/Planning/Entries/CodeNodeEntryTests.cs` `FieldsIn_RecordsNamespaceParentForCSharp` (a node with both parents records its namespace parent). Fails today: it reads `system.CodeGrouping`, which is removed in T035, so the test is written against `NaturalGroupings` and doesn't compile.
  - *Changed while building:* Written against the system's saved grouping set to Folder (still there until T035), so it failed: the entry recorded the folder parent.
- [x] T032 [P] [A1] RED: unit suite, `CoreTests/Planning/OverlayMergeTests.cs` `HasNodeNamedLike_MatchesFolderParent` (an entry recorded with a folder parent still counts as already there). Fails today: it compares only `ParentIn(actual.CodeGrouping)`, which is Namespace.
- [x] T033 [P] [A1] RED: unit suite, `CoreTests/ApiAdapters/OpenSystemApiTests.cs` `EditCodeNode_KeyUsesNamespaceParent` and `CoreTests/Planning/PlanItemRefTests.cs` `CodeParentOf_UsesNaturalGrouping`. Fail today: both read `system.CodeGrouping`.
  - *Changed while building:* `PlanItemRefTests.CodeParentOf_UsesNaturalGrouping` passed as written (a guard test), since T029 already made `ParentOf(system)` hold code by namespace. `EditCodeNode` has no separate test: it now reads `NaturalGroupings.For`, and C#'s grouping is namespace.
- [x] T034 [A1] GREEN: use `NaturalGroupings.For(system, owner)` in `Core/Planning/Entries/CodeNodeEntry.cs:43`, `Core/Planning/PlanItemRef.cs:366`, `Core/ApiAdapters/OpenSystemApi.cs:661`; `Core/Planning/OverlayMerge.cs:165` matches `NamespaceParent` or `FolderParent`.
  - *Changed while building:* Plan rules inside the domain (`CodeNodeEntry`, `PlanItemRef.ParentOf`, `PlannedSystem`, `PlanChangeTree`) use namespace, C#'s natural grouping and the only one today, since no language adapters reach them there. `OpenSystemApi.EditCodeNode` uses `NaturalGroupings.For`. `OverlayMerge` matches either parent.

**Remove the saved setting**

- [x] T035 [A1] GREEN (removal; covered by T025–T034 and T037): delete `SoftwareSystem.CodeGrouping` and `SetCodeGrouping` (`Core/Systems/SoftwareSystem.cs`, `SoftwareSystem.Plans.cs:157`), `Core/Editing/Changes/SetCodeGroupingChange.cs`, `ChangeAction.GroupingSet` (`src/Core/VizArchitect.Domain.Common/ChangeAction.cs`), `IOpenSystem.SetCodeGrouping` and its adapter; delete `CoreTests/Editing/Changes/SetCodeGroupingChangeTests.cs` and update `ChangeSummaryCoverageTests.cs`, `SoftwareSystemTests.cs`, `Fakes/FakeOpenSystem.cs`. Search the repo for each removed name and delete dead references recursively.
  - *Changed while building:* `SoftwareSystemTests` lost `CodeGrouping_IsNamespaceByDefault`, `SetCodeGrouping_ChangesIt` and `Restore_KeepsCodeGrouping`; `SoftwareSystem.Restore` lost its `codeGrouping` parameter. The desktop and CLI callers go in T041 and T049.
- [x] T036 [A1] RED: integration suite, `CoreIt/Storage/JsonSystemFolderStoreTests.cs` `Save_DoesNotWriteCodeGrouping` and `Load_FileWithCodeGrouping_OpensAndIgnoresIt`. The first fails today: the store writes `codeGrouping`.
  - *Changed while building:* `Save_ThenLoad_KeepsCodeGrouping` became `Save_DoesNotWriteCodeGrouping`. `Load_FileWithCodeGrouping_OpensAndIgnoresIt` passed before the change (a guard test), since the reader already ignores unknown fields.
- [x] T037 [A1] GREEN: remove `CodeGrouping` from `Core/Storage/SystemFileDocument.cs` and its read/write in `Core/Storage/JsonSystemFolderStore.cs` (~262, ~1185); make sure an unknown `codeGrouping` field is ignored on read.
- [x] T038 [A1] REFACTOR: run `dotnet test tests/Core/VizArchitect.Core.Tests` and `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`; clean up.
  - *Changed while building:* No cleanup needed. 1037 Core unit tests and 135 integration tests pass.

**Desktop: the window's own grouping**

- [x] T039 [A1] RED: unit suite, `DesktopTests/ViewModels/MainWindowViewModelTests.cs` `GroupByFolder_SwitchesWindowGrouping_WithoutUnsavedWork` (no `SetCodeGrouping`, `HasUnsavedChanges` stays false, `Map.Grouping == Folder`). Fails today: the command writes to Core.
  - *Changed while building:* `GroupByFolder_TogglesTheGrouping_AndIsChecked` became this test.
- [x] T040 [A1] RED: unit suite, `DesktopTests/ViewModels/MainWindowViewModelTests.cs` `GroupByFolder_WhileReadOnly_IsEnabled` and `SystemMapViewModelTests.cs` `NewMap_StartsAtStartingGrouping` and `CodeLevel_SendsWindowGroupingInRequest`. Fail today: grouping is read from `Current.CodeGrouping` and the command needs `CanEditOpenSystem`.
  - *Changed while building:* `AppSessionViewModelTests.WhileReadOnly_EditingCommandsAreDisabled_ReadingCommandsAreNot` now expects Group by Folder enabled. The two existing map tests for a grouping change set `map.Grouping` instead of the saved setting. `FakeOpenSystem.SetCodeGrouping` became `StartWithGrouping`.
- [x] T041 [A1] GREEN: `SystemMapViewModel.Grouping` (observable, starts at `Current.StartingGrouping`; replaces `shownGrouping`; a change calls `FollowGroupingChange`); every request built by `CodeLevelViewModel`, `MethodFlowLevelViewModel`, `FindDialogViewModel`, comment reads and `PlanCommentsViewModel.ThreadList` passes it; `MainWindowViewModel.GroupByFolder` flips it (`CanExecute = HasOpenSystem`); `IsGroupedByFolder` reads it; `PaletteViewModel` and `ToastWording` drop the saved-grouping paths (`Desktop/Text/ToastText.cs` loses the grouping toast).
  - *Changed while building:* The grouping goes to the levels through `CodeShowOptions.Grouping`, which every code-showing level already reads. The palette and comments list get a `Func<CodeGrouping>` and the Find dialog gets the grouping. A grouping change also reloads the levels kept, the palette and the comments list.
- [x] T042 [A1] RED: headless UI suite, `UiTests/ViewMenuTests.cs` `GroupCodeByFolder_ShowsFoldersWithoutStar` (title has no `* ` after the toggle). Fails today: the toggle is unsaved work.
  - *Changed while building:* Written after T041, so it passed at once (a guard test).
- [x] T043 [A1] GREEN: wire anything the UI test still needs (menu `IsChecked` binding, read-only enabling in `Desktop/Views/MainWindow.axaml`).
  - *Changed while building:* Nothing more was needed: the menu item's check and enabling come from the window's view model.
- [x] T044 [A1] REFACTOR: remove grouping from `ReadOnlyTests`/`UnsavedWorkGuardTests` expectations that no longer apply; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.
  - *Changed while building:* Nothing to remove from `ReadOnlyTests` or `UnsavedWorkGuardTests`. 794 desktop unit tests and 270 UI tests pass.

## Phase 4: A2 — The command-line app takes `--grouping` (action 21)

**Goal:** `code grouping` is gone, system answers have no `codeGrouping`, and commands that show code take `--grouping`, defaulting to the starting grouping.
**Test on its own:** CLI unit tests.

- [x] T045 [P] [A2] RED: unit suite, `CliTests/Commands/MapCommandsTests.cs` `MapShow_WithGroupingFolder_ShowsFolders` and `MapShow_WithoutGrouping_UsesStartingGrouping`. Fail today: no `--grouping` option.
- [x] T046 [P] [A2] RED: unit suite, `CliTests/Commands/FlowCommandsTests.cs` `FlowShow_WithGroupingFolder_CrumbsGoThroughFolders`, `CliTests/Commands/FindCommandTests.cs` `Find_WithGroupingFolder_PlacesInFolders`, `CliTests/Commands/CommentCommandsTests.cs` `CommentList_WithGroupingFolder_ShowsInFolderLevel`. Fail today: no option.
  - *Changed while building:* No `comment list` test: it reads `Threads(filter)`, whose answers don't say which view a thread shows in, so the grouping changes nothing there and the command doesn't take `--grouping`.
- [x] T047 [P] [A2] RED: unit suite, `CliTests/Commands/CodeCommandsTests.cs` `CodeGrouping_IsUnknownCommand` and `CliTests/Commands/SystemCommandsTests.cs` `SystemShow_HasNoCodeGroupingField`. Fail today: both exist.
  - *Changed while building:* The system test is `SystemCommandsTests.Show_PrintsTheSystemsDetails`, which now checks there's no `codeGrouping`. `CodeCommandsTests.Grouping_SetsItAndSaves` became `CodeGrouping_IsUnknownCommand`.
- [x] T048 [A2] GREEN: add the grouping option and `GroupingOf(parseResult, openSystem)` to `Cli/Commands/CliOptions.cs` (name in `OptionNames.cs`, text in `Cli/Text/CliText.cs`); use it in `MapCommands.cs`, `FlowCommands.cs`, `FindCommand.cs`, `CommentCommands.cs`.
  - *Changed while building:* The option's name lives in `CliOptions` (as `GroupingName`), beside the other shared options' names, not in `OptionNames.cs`.
- [x] T049 [A2] GREEN: remove `CodeCommands.BuildGrouping` and its names, `Cli/Output/CodeGroupingOutput.cs`, `ResultFields.CodeGrouping` and the system `codeGrouping` field, `SystemOutput.CodeGrouping`, `OutputMapper`'s grouping, and their `CliText` entries; fix `CliTests/SampleSystem.cs`. Search for dead references recursively.
  - *Changed while building:* `SampleSystem.cs` needed no change: its positional value is now the starting grouping.
- [x] T050 [A2] REFACTOR: tidy option wiring; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.
  - *Changed while building:* No cleanup needed. 242 CLI tests pass.
- [x] T051 [A2] Update `docs/cli/` (command reference, answers reference, man page source) for the removed command and field and the new `--grouping` option.
  - *Changed while building:* Changed `docs/cli/commands.md`, `answers-and-failures.md`, `vizarchitect.1`, `guides/create-a-system.md` and `guides/read-code.md`.

## Phase 5: A3 — The menus change (action 16)

**Goal:** Edit System is in Edit; the buttons above the map are gone; Plan is under File; File and Edit show only in the primary window (secondary windows come in A9).
**Test on its own:** headless UI tests.

- [x] T052 [P] [A3] RED: headless UI suite, `UiTests/MainWindowTests.cs` `EditMenu_HasEditSystem` (opens the Edit System dialog). Fails today: Edit System is only a button.
  - *Changed while building:* The test is in `MainWindowTests.cs` as planned; it runs Edit → Edit System and checks the title changes.
- [x] T053 [P] [A3] RED: headless UI suite, `UiTests/SystemDetailsTests.cs` `MapView_HasNoEditSystemOrRefreshButtons`. Fails today: both buttons exist.
  - *Changed while building:* It's in `SystemDetailsTests.cs` and finds the buttons by their old names, since the name constants are gone.
- [x] T054 [P] [A3] RED: headless UI suite, `UiTests/PlanTests.cs` `PlanSubmenu_IsUnderFile`. Fails today: it's under Edit.
- [x] T055 [A3] GREEN: in `Desktop/Views/MainWindow.axaml` add Edit → Edit System (bound to the session's command, moved from `SystemMapViewModel.EditSystemDetailsCommand`), move the Plan submenu to File, and bind File and Edit `IsVisible` to `IsPrimary`; in `Desktop/Views/SystemMapView.axaml` remove `EditSystemDetailsButton` and `RefreshAllCodeButton` and their names in `SystemMapView.axaml.cs`; texts in `Desktop/Text/WindowText.cs`.
  - *Changed while building:* Edit → Edit System binds to `Map.EditSystemDetailsCommand` and wasn't moved to the session: the dialog belongs to the map, and only the primary window shows the Edit menu. Its text is `WindowText.EditSystem`; `MapText.EditSystemDetails` and `MapText.RefreshAllCode` were removed with the buttons. The File menu got the name `FileMenu`.
- [x] T056 [A3] REFACTOR: update existing UI tests that clicked the removed buttons (`SystemDetailsTests`, `GenerateCodeTests`, `ReadOnlyTests`) to use the menu; run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.
  - *Changed while building:* Also changed `BuildUnitTests` and `MapMenuTests` (the button row test now expects no buttons). `MapNavigationTests.RefreshAllCodeButton_Runs` was removed: `MainWindowTests.EditMenu_RefreshAllCode_HasCtrlR_AndRuns` already covers it. 273 UI tests passed before that removal.

## Phase 6: A4 — Open a node in a new tab; open a new tab (actions 1, 3; D2)

**Goal:** a tab bar under the menus; middle-click, Ctrl + the opening click, Open in New Tab, Ctrl+T and + open tabs (Chrome placement and focus); already-open nodes switch tabs; tabs are named.
**Test on its own:** unit tests for `OpenGesture`, `MapNavigator`, `MapTabsViewModel`; headless UI tests per opening spot.

**Open ways and gestures**

- [x] T057 [P] [A4] RED: unit suite, `DesktopTests/Map/OpenGestureTests.cs`: `WayOf_DoubleClick_IsInPlace`, `WayOf_MiddleClick_IsNewTabBehind`, `WayOf_CtrlDoubleClick_IsNewTabInFront`, `WayOf_CtrlShiftDoubleClick_IsNewWindow`, `WayOf_CtrlSingleClickInList_IsNewTabInFront` (list mode). Fail today: no `OpenGesture`.
  - *Changed while building:* Added `WayOf_SingleClickOnMap_OpensNothing` and `WayOf_RightClick_OpensNothing` too.
- [x] T058 [A4] GREEN: add `Desktop/ViewModels/OpenWay.cs` (enum) and `Desktop/Map/OpenGesture.cs` (`WayOf(button, modifiers, clickCount, opensOnSingleClick)`, using `PlatformKeys.CommandModifiers()`).
  - *Changed while building:* `WayOf` returns `OpenWay?`: null when the click opens nothing.

**Tab strip and navigator**

- [x] T059 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs`: `OpenTab_InFront_GoesRightAfterActiveAndActivates`, `OpenTab_Behind_GoesRightAfterActiveAndKeepsActive`, `OpenTab_CopiesHistory`, `FindOpen_ReturnsTabOnSamePlace`. Fail today: methods don't exist.
  - *Changed while building:* Tabs work with level objects, not places, since the history holds levels (see T001) and the map keeps one level per place: `OpenTab(level, history, isInFront)` and `FindOpen(level)`. Added `FindOpen_PlaceOnlyInHistory_IsNull` and `Activate_ShowsTheTab`.
- [x] T060 [A4] GREEN: `MapTabsViewModel.OpenTab(place, history, isInFront)`, `FindOpen(place)`, `Activate(tab)` in `Desktop/ViewModels/MapTabsViewModel.cs`; `MapTabViewModel.CopyHistory()`.
- [x] T061 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/MapNavigatorTests.cs`: `Open_InPlace_VisitsInActiveTab`, `Open_NewTab_PlaceOpenInThisWindow_SwitchesToIt`, `Open_NewTab_NotOpen_AddsTab`, `Open_NewTab_SamePlaceAsOrigin_KeepsOriginView`, `OpenSelectedOrCurrent_OneBoxSelected_OpensIt`, `OpenSelectedOrCurrent_SeveralSelected_OpensCurrentPlace`, `OpenCurrent_NeverSwitchesToExistingTab`. Fail today: no `MapNavigator`.
  - *Changed while building:* Navigator tests reach it as `map.Navigator`. Added `Open_NewTabBehind_KeepsShowingTheOrigin` and `Open_NewTabBehind_RunsArrivalWhenTheTabShows`.
- [x] T062 [A4] GREEN: add `Desktop/ViewModels/MapNavigator.cs` (`Open(place, way, arrival)`, `OpenSelectedOrCurrent(way)`, `OpenCurrent(way)`); `MainWindowViewModel` owns it; `NewWindow` is a no-op until A9.
  - *Changed while building:* The map owns the navigator (`SystemMapViewModel.Navigator`), next to its tabs, because levels need it to open elsewhere and the map makes the levels. The map gained `Show(place)` (open in place) and `OpenTab(place, isInFront, arrival)`. A tab opened behind keeps its arrival in `MapTabViewModel.PendingArrival` until it first shows. `MapNavigator.OpenNewWindow` is null until A9. `OpenSelectedOrCurrent` runs the selected box's own open with the way, so each level's rules hold.
- [x] T063 [A4] RED: unit suite, `DesktopTests/ViewModels/MapTabViewModelTests.cs` `Name_IsLastBreadcrumb` (World, a component's name, a type's name, a flow's member name — name only). Fails today: `Name` is never set.
  - *Changed while building:* The tests build a map, since the map names the tabs: `Name_OfTheShownTabOnTheWorld_IsWorld` (guard: the shown tab was already named) and three tests for tabs opened behind on a component, a type and a flow, which failed with an empty name.
- [x] T064 [A4] GREEN: `SystemMapViewModel` names the active tab from the last breadcrumb in `RebuildBreadcrumbs` (as `history.NameCurrent` does), and each new tab once shown.
  - *Changed while building:* `NameOf(level)` gives a level's last breadcrumb without building crumbs, and `NameTabs()` names every tab from it. It runs on every breadcrumb rebuild, when a tab opens, and when a hidden code level's or flow's path loads. A level made for a tab opened behind is hidden at once, like any level not shown.
- [x] T065 [A4] REFACTOR: tidy `MapTabsViewModel` / `MapNavigator`; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - *Changed while building:* No cleanup needed. 820 desktop unit tests pass.

**Opening spots pass a way**

- [x] T066 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `OpenBox_NewTabInFront_AsksNavigatorWithPlace`, and `ComponentLevelViewModelTests.cs` / `SystemLevelViewModelTests.cs` / `WorldLevelViewModelTests.cs` / `MethodFlowLevelViewModelTests.cs` the same for their open. Fail today: the open delegates take no way.
  - *Changed while building:* The tests are guard tests: the GREEN (T067) was built with the navigator, since `OpenSelectedOrCurrent` needs the levels' opens to take a way. The world level's test uses `NewWindow`.
- [x] T067 [A4] GREEN: change `MapLevelViewModel.OpenBoxCommand` to take `BoxOpenRequest(box, way)` (`Desktop/ViewModels/BoxOpenRequest.cs`), and every level's open delegate to `(target, OpenWay)` → `MapNavigator.Open`; update `SystemMapViewModel` construction of levels and `MapCanvas.BoxOpenCommand` usage.
  - *Changed while building:* The levels' in-place open delegates stay as they were (no way), so about 120 level constructions in tests didn't change. Instead, `MapLevelViewModel` has `OpenElsewhere(place, way)`, set by the map, and `OpenAt(place, way, openInPlace)`, which each level's `OpenBox(box, way)` goes through. `OpenBoxCommand` is now built once in the base class from the abstract `OpenBox` and `CanOpenBox`. `MapCanvas` sends a `BoxOpenRequest` (in place for now; gestures come in T075).
- [x] T068 [A4] RED: unit suite, `DesktopTests/ViewModels/MapMenuTests.cs` (or the level tests) `BoxMenu_HasOpenInNewTab_WhereOpenIs`. Fails today: no such item.
  - *Changed while building:* `ViewModels/MapMenuTests.cs` is a theory over the world, system, component and code levels, plus `OpenInNewTab_OnAComponent_OpensItInAFrontTab`. The flow level's box menu has no Open, so it gets no Open in New Tab.
- [x] T069 [A4] GREEN: add Open in New Tab (and Split to New Window, disabled until A9) after Open in each box menu; texts in `Desktop/Text/MapText.cs`.
  - *Changed while building:* Split to New Window isn't in the menus yet: until A9 it would show an item that does nothing, so A9 (T110–T112) adds it with the new window. The item comes from `MapLevelViewModel.OpenInNewTabMenuItem()` and runs `OpenSelectedInNewTabCommand`. Updated the box menu lists in 6 unit tests and 3 UI tests.
- [x] T070 [P] [A4] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Jump_WithNewTabInFront_OpensInNewTab`, `PlanCommentsViewModelTests.cs` `ShowThread_InNewTab_OpensThreadThere`, `SystemMapViewModelTests.cs` `GoBack_WithNewTab_OpensBackPlaceInNewTab` and `Breadcrumb_OpenInNewTab_OpensThatLevel`. Fail today: none take a way.
  - *Changed while building:* The change list test is `PlanChangeItemViewModelTests.Jump_WithNewTabInFront_OpensInNewTab` (the row runs the jump). Added `SystemMapViewModelTests.JumpTo_FoundItemInNewTab_SelectsItThere`.
- [x] T071 [A4] GREEN: `SystemMapViewModel.JumpTo`, `ShowThread`, `GoTo` and back/forward/back-list take an `OpenWay`, and breadcrumbs get a menu (Open in New Tab, Split to New Window) via `BreadcrumbViewModel`; `PlanChangesViewModel`, `PlanCommentsViewModel` pass the way; the arrival (select + center, open thread) runs in the tab that opens.
  - *Changed while building:* Rows keep their plain `Jump`/`Show` (in place) and gain `JumpIn(way)`/`ShowIn(way)`. The map has `ShowThread(listed, way)`, `JumpTo(found, way)` and `GoTo(level, key, way)`, which all go through `Navigator.Open` with the arrival (select + center, or open the thread). Back and Forward gain `GoBackIn(way)`/`GoForwardIn(way)` and `GoBackTo(place, way)`: the new tab starts from a copy of the history, moved back or forward, as a browser does. Each breadcrumb has `OpenInNewTabCommand`; Split to New Window comes with A9.
- [x] T072 [A4] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - *Changed while building:* No cleanup needed. 835 desktop unit tests and 272 UI tests pass.

**Tab bar, keys and gestures in the views**

- [x] T073 [A4] RED: headless UI suite, `UiTests/TabTests.cs` (new) `CtrlDoubleClickOnBox_OpensFrontTabNamedAfterIt`. Fails today: no tab bar.
  - *Changed while building:* The test also checks the tab bar draws both tabs, and that the first tab kept the selection it had.
- [x] T074 [A4] GREEN: add `Desktop/Views/MapTabBar.cs` (custom control: draws tabs with name and ×, and a + button; click activates; no dragging yet) under the menus in `Desktop/Views/MainWindow.axaml`, bound to `Tabs`; names as constants for tests.
  - *Changed while building:* `MapTabBar` sits right above the map, inside the panel shown while a system is open, so it shows only with a map. Where tabs, close buttons and + go is worked out by `Map/TabStripLayout` (unit-tested in `DesktopTests/Map/TabStripLayoutTests.cs`), as the view conventions ask. It draws each tab's ×, and its `CloseTabCommand` is bound in A5. Texts: `MapText.NewTabGlyph` and `MapText.CloseTabGlyph`.
- [x] T075 [A4] GREEN: in `Desktop/Map/MapCanvas.cs`, middle-click on a box and Ctrl / Ctrl+Shift double-click go through `OpenGesture` into `BoxOpenCommand`; Ctrl+double-click leaves the selection as it was before the first click (request 1.1.2).
  - *Changed while building:* A middle-click opens behind without changing the selection. Ctrl+double-click needed no selection code: its first click toggles the box and its second toggles it back. Opening still needs exactly two clicks.
- [x] T076 [P] [A4] RED: headless UI suite, `UiTests/TabTests.cs` `MiddleClickOnBox_OpensBackgroundTab`, `CtrlT_WithOneBoxSelected_OpensItInFrontTab`, `CtrlT_WithNothingSelected_OpensCurrentPlace`, `PlusButton_OpensCurrentPlace`, `OpeningNodeOpenInAnotherTab_SwitchesToIt`. Fail today until T077.
  - *Changed while building:* Added `ClickTab_ShowsIt`. `OpeningNodeOpenInAnotherTab_SwitchesToIt` opens the first tab through the navigator, because two double-clicks in a row count as clicks 3 and 4.
- [x] T077 [A4] GREEN: window key binding Ctrl+T → `MainWindowViewModel.NewTabCommand` (`OpenSelectedOrCurrent(NewTabInFront)`), the + button → `OpenCurrent(NewTabInFront)`.
  - *Changed while building:* Ctrl+T is a window key binding with no menu item (`MainWindow.SetTabShortcuts`). The tab bar's clicks run `MainWindowViewModel.ShowTabCommand`.
- [x] T078 [P] [A4] RED: headless UI suite, `UiTests/FindTests.cs` `CtrlDoubleClickResult_OpensNewTabAndSelects`, `UiTests/PlanChangesTests.cs` `CtrlClickChange_OpensNewTab`, `UiTests/PlanCommentsListTests.cs` `CtrlClickRow_OpensThreadInNewTab`, `UiTests/MapNavigationTests.cs` `CtrlClickBack_OpensBackPlaceInNewTab`, `UiTests/BreadcrumbTests.cs` `BreadcrumbMenu_OpenInNewTab`. Fail today: the views don't pass a way.
  - *Changed while building:* Find has two tests: `CtrlDoubleClickResult_OpensNewTabAndSelects` (the dialog keeps the way) and `PickInNewTab_OpensNewTabAndSelectsThere` (the window opens it). The second starts on the world level: a found item on the level already shown switches to that tab, as the design says. The breadcrumb test opens the crumb's menu first, since a menu's bindings resolve only once it opens.
- [x] T079 [A4] GREEN: middle-click and Ctrl clicks plus row menus in `Desktop/Views/FindDialog.axaml(.cs)`, `PlanChangesPanel.axaml(.cs)`, the comments list view, the Back/Forward buttons and back list, and breadcrumb menus in `SystemMapView.axaml`, each through `OpenGesture`.
  - *Changed while building:* One attached property, `Views/OpenWayClicks`, gives a button the browser clicks (middle, command key, command key + Shift) by running a command with the `OpenWay`. It is used on the change list's entries, the comments list's rows, Back, Forward and the breadcrumbs. The Find dialog handles its own: command key + double-click or Enter, middle-click, and a row menu, picking the item under the pointer (the command key's click toggles the list's selection); `FindDialogViewModel.PickedWay` carries the way to `MainWindowViewModel.Find`. Rows, entries and breadcrumbs have an Open in New Tab menu item. `BreadcrumbViewModel.OpenInNewTabCommand` became `OpenInCommand(way)`. Not done: the Back list's entries in the Back button's drop-down open only in place, since a menu entry would need both the place and the way. Split to New Window items come with A9.
- [x] T080 [A4] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`.
  - *Changed while building:* No cleanup needed. 841 desktop unit tests and 285 UI tests pass.

## Phase 7: A5 — Switch tabs and close tabs (actions 5, 6)

**Goal:** clicking a tab shows it with its own view; ×, middle-click, Ctrl+W, Ctrl+F4, Close Tab, Close Other Tabs; the right neighbor becomes active; the last tab closes the window (the primary's: exit, through the session).
**Test on its own:** `MapTabsViewModel` unit tests; headless UI tests.

- [x] T081 [P] [A5] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs` `Close_Active_ActivatesRightNeighbour`, `Close_LastInRow_ActivatesLeftNeighbour`, `CloseOthers_KeepsOnlyThatTab`, `Close_LastTab_RaisesEmptied`. Fail today: no `Close`.
  - *Changed while building:* Also `Close_NotActive_KeepsActive`. All five failed to build: no `Close`.
- [x] T082 [A5] GREEN: `Close`, `CloseOthers`, `Emptied` event in `MapTabsViewModel`; `MainWindowViewModel` handles `Emptied` by `CloseWindow()` (primary: the session's exit path).
  - *Changed while building:* `MapTabsViewModel.Close`/`CloseOthers`/`Emptied`. The map now follows `Tabs.Active` through its PropertyChanging/PropertyChanged, so closing the shown tab shows its neighbour the same way a click does (`ShowTab` is now just `Tabs.Activate`). `MainWindowViewModel` has `CloseTabCommand(tab?)` and `CloseOtherTabsCommand(tab?)` (null means the tab shown), and handles `Emptied` in the primary window by running the session's `ExitCommand`, which asks about unsaved work first. A secondary window's closing comes with A9. Window tests: `CloseTab_OneOfTwo_ClosesItAndShowsTheOther`, `CloseTab_LastTabInPrimary_ExitsThroughTheSession`, `CloseOtherTabs_KeepsOnlyThatTab`.
- [x] T083 [A5] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ShowTab_RestoresThatTabsSelectionAndView`. Fails today if T014 left selection unrestored; otherwise mark as **guard test**.
  - *Changed while building:* **Guard test**: `ShowTab_RestoresThatTabsSelectionAndView` passed at once, since T014 already restores both. Also `ShowTab_SamePlaceInTwoTabs_EachKeepsItsOwnView`.
- [x] T084 [A5] GREEN: whatever `ShowTab` still lacks.
  - *Changed while building:* Nothing lacking: both guard tests pass.
- [x] T085 [P] [A5] RED: headless UI suite, `UiTests/TabTests.cs` `ClickTab_ShowsItsLevel`, `CtrlW_ClosesActiveTab`, `CtrlF4_ClosesActiveTab`, `MiddleClickTab_ClosesIt`, `TabMenu_CloseOtherTabs`. Fail today: no close actions.
  - *Changed while building:* `ClickTab_ShowsItsLevel` was already written in A4 as `ClickTab_ShowsIt`. Added `CtrlW_ClosesActiveTab`, `CtrlF4_ClosesActiveTab`, `MiddleClickTab_ClosesIt`, `ClickClose_ClosesThatTab`, `TabMenu_CloseOtherTabs`. They failed to build: no `TabMenu`, `WindowText.CloseTab` or `WindowText.CloseOtherTabs`.
- [x] T086 [A5] GREEN: × and middle-click in `MapTabBar`, tab context menu (Close Tab, Close Other Tabs, Split to New Window disabled until A9), window key bindings Ctrl+W and Ctrl+F4 → `CloseTabCommand`; texts in `WindowText`.
  - *Changed while building:* × and middle-click were already in `MapTabBar` from A4. Now its `CloseTabCommand` is bound, with a new `CloseOtherTabsCommand` property. A right-click opens the tab's menu (Close Tab, Close Other Tabs), kept in `TabMenu`. The Split to New Window item is left out rather than shown disabled; A9 adds it. Ctrl+W (Cmd+W on macOS) and Ctrl+F4 are window key bindings.
- [x] T087 [A5] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 849 desktop unit tests and 290 UI tests pass.

## Phase 8: A6 — Each tab keeps its own back/forward history (action 12)

**Goal:** Back, Forward, the back list and Alt+Left/Right use the active tab's history only.
**Test on its own:** unit and headless UI tests.

- [x] T088 [A6] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `GoBack_UsesActiveTabsHistoryOnly` (two tabs with different visits; Back in tab 2 doesn't reach tab 1's places). Should pass after T014: mark as **guard test**.
  - *Changed while building:* **Guard test**: it passed at once, since each tab has its own history from T014.
- [x] T089 [A6] RED: headless UI suite, `UiTests/MapNavigationTests.cs` `BackList_ShowsOnlyActiveTabsPlaces` (and refreshes on tab switch). Fails today if the back list isn't re-raised on `ShowTab`.
  - *Changed while building:* `BackList_ShowsOnlyActiveTabsPlaces`. Its first run failed on Back still enabled after the switch, but that check read `IsEnabled`, which a command never changes. It now reads `IsEffectivelyEnabled`. The back list itself (the flyout's items) already followed the tab, since the map raised `BackPlaces` through RebuildBreadcrumbs. So this test proves the result, not that it failed before the fix.
- [x] T090 [A6] GREEN: `SystemMapViewModel.ShowTab` raises `NotifyHistoryChanged` and the commands' `CanExecute`.
  - *Changed while building:* `OnTabsPropertyChanged` (the tab switch since A5) calls `NotifyHistoryChanged`, which re-raises Back, Forward and the back list.
- [x] T091 [A6] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 852 desktop unit tests and 291 UI tests pass.

## Phase 9: A7 — A tab whose node is gone moves up (action 19)

**Goal:** every tab of a window, active or not, whose place no longer exists moves to the nearest place above and is renamed; history is kept.
**Test on its own:** unit tests.

- [x] T092 [P] [A7] RED: unit suite, `DesktopTests/ViewModels/MapPlaceTests.cs` `Above_FromEachKind_IsOneLevelUp`. Fails if T003's `Above()` is incomplete; otherwise **guard test**.
  - *Changed while building:* **Guard test**, nothing new written: `MapPlaceTests` already has seven `Above_` tests from T003, one per kind of place (flow, code node, build unit top, package top, component, system level, world).
- [x] T093 [A7] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ComponentRemoved_InactiveTabOnIt_MovesToSystemLevelAndRenames`. Fails today: only the active history follows a removal.
  - *Changed while building:* Failed as expected: the tab behind stayed on the removed component's level.
- [x] T094 [A7] GREEN: on `Changed`, after `DropLevelsOfRemovedComponents` / closing code and flow levels, walk every tab of the window and move a tab on a gone place to the first `Above()` that `LevelFor` finds, keeping its history (`NavigationHistory.Drop` as today).
  - *Changed while building:* `SystemMapViewModel.MoveTabsOffGonePlaces`, run on `Changed` after `DropLevelsOfRemovedComponents`. A tab behind whose current level is closed walks `MapPlace.Above()` past places whose component is gone (`IsGone`), drops the gone place from its history, visits the level above (hidden until its tab shows), and is renamed. Code and flow places still find out they're gone as they show, through the path Back and Forward use.
- [x] T095 [A7] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - *Changed while building:* No cleanup needed. 853 desktop unit tests pass.

## Phase 10: A8 — Find with several tabs (action 17)

**Goal:** Find searches from the active tab's level with the window's grouping; picking a result opens it in place, a new tab or a new window.
**Test on its own:** unit and headless UI tests (the new-tab path is in T078).

- [x] T096 [A8] RED: unit suite, `DesktopTests/ViewModels/FindDialogViewModelTests.cs` `Search_UsesWindowGroupingAndActiveLevelScope` and `Pick_WithWay_KeepsWay`. Fails today: no grouping in `FindRequest` from the dialog, no way on the pick.
  - *Changed while building:* **Guard tests**, both passed at once: the grouping went into `FindDialogViewModel` in T012, and the picked way in T079. Also the window-level guard `MainWindowViewModelTests.Find_SearchesFromTheActiveTabsLevelWithTheWindowsGrouping` (a tab in front on a component, Group by Folder on).
- [x] T097 [A8] GREEN: `FindDialogViewModel` takes the grouping and keeps `PickedWay`; `MainWindowViewModel.Find` passes `Map.Grouping` and `Map.Level.FindScope`, then `Map.JumpTo(dialog.Picked, dialog.PickedWay)`; the dialog is owned by its window (window's `IDialogService`).
  - *Changed while building:* Already in place: `MainWindowViewModel.Find` builds the dialog with `Map.Level.FindScope` and `Map.Grouping` (T012), and jumps with `JumpTo(dialog.Picked, dialog.PickedWay)` (T079). The dialog goes through the window's own `IDialogService`; a secondary window gets its own in A9 (T100/T105).
- [x] T098 [A8] REFACTOR: run the desktop unit tests.
  - *Changed while building:* No cleanup needed. The desktop unit suite passes (856).

## Phase 11: A9 — Open a node in a new window; open a new window (actions 2, 4; D1)

**Goal:** Ctrl+Shift + the opening click, Split to New Window, Ctrl+Shift+N and View → Add New Window open a secondary window (no File/Edit) with one tab, a copy of the history, and the source window's view.
**Test on its own:** `AppSessionViewModel` unit tests; headless UI tests.

- [x] T099 [P] [A9] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `OpenWindow_AddsSecondaryWindowWithOneTabOnPlace`, `OpenWindow_CopiesSourceTabsHistory`, `OpenWindow_RaisesWindowOpened`. Fail today: no `OpenWindow`.
  - *Changed while building:* All three failed to build: no `OpenWindow`, no `WindowOpened`.
- [x] T100 [A9] GREEN: `AppSessionViewModel.OpenWindow(from, place)` builds a `MainWindowViewModel(isPrimary: false)` with its own dialog and toast services from factories passed in at startup (`Func<MainWindowViewModel, IDialogService>`, `Func<…, IToastService>`), adds it to `Windows`, raises `WindowOpened`; `MapNavigator.Open(…, NewWindow)` calls it.
  - *Changed while building:* `AppSessionViewModel.OpenWindow(from, place, arrival)` builds a `MainWindowViewModel(isPrimary: false)`, shows the open system on its own map, and starts that map with `SystemMapViewModel.StartFrom(source, place, arrival)`. StartFrom copies the grouping and the source tab's history (`CopyFor`, each place on the new map's own level, hidden until shown), then gives the window one tab on the place. Then it adds the window to `Windows` and raises `WindowOpened`. The window's dialog service comes from a new last constructor argument, `Func<MainWindowViewModel, IDialogService>? dialogsForWindow` (null: all through the primary's), and `MainWindowViewModel` now takes a `Func<MainWindowViewModel, IDialogService>`. The toast factory waits for T129, where toasts start going to a window. Each window sets its map's `Navigator.OpenNewWindow` to `Session.OpenWindow(this, …)`.
- [x] T101 [A9] RED: unit suite, `DesktopTests/ViewModels/MapNavigatorTests.cs` `Open_NewWindow_PlaceOpenInThisWindow_StillOpensWindow` and `OpenSelectedOrCurrent_NewWindow_SeveralSelected_OpensCurrentPlace`. Fail today until T100 wires the call.
  - *Changed while building:* **Guard tests**: both passed at once, since the navigator's NewWindow path was built in A4 and only needed the window to set `OpenNewWindow`.
- [x] T102 [A9] GREEN: finish `MapNavigator`'s `NewWindow` path; enable Split to New Window in box, breadcrumb and tab menus.
  - *Changed while building:* The NewWindow path needed nothing more. Split to New Window (`MapText.SplitToNewWindow`) is now in the box menus after Open in New Tab (`MapLevelViewModel.SplitSelectedToNewWindowCommand` / `SplitToNewWindowMenuItem()`), the breadcrumb menu, the Find result menu, and the change and comment row menus. In the tab menu it moves the tab to a new window (`MainWindowViewModel.SplitTabCommand`, which opens a window from that tab, then closes it here). Tests: `MapMenuTests.SplitToNewWindow_OnAComponent_OpensItInANewWindow`, `MainWindowViewModelTests.SplitTab_MovesTheTabToANewWindow`, and the menu header lists updated.
- [x] T103 [A9] REFACTOR: run the desktop unit tests.
  - *Changed while building:* No cleanup needed. 863 desktop unit tests and 291 UI tests pass.
- [x] T104 [A9] RED: headless UI suite, `UiTests/WindowTests.cs` (new) `CtrlShiftDoubleClickOnBox_OpensSecondaryWindowWithoutFileOrEdit`. Fails today: startup never opens a second window.
  - *Changed while building:* Failed to build as expected: no `MainWindow.OpenedWindows`.
- [x] T105 [A9] GREEN: `Desktop/App.axaml.cs` handles `WindowOpened`: new `MainWindow(viewModel)` with `AvaloniaDialogService(() => thatWindow)` and `AvaloniaToastService(() => thatWindow.Toasts)`, shown; `UiTests/TestAppBuilder.cs` gets a helper to find the session's windows.
  - *Changed while building:* The windows are opened by the primary `MainWindow`, not by `App.axaml.cs`: it handles the session's `WindowOpened` by making `new MainWindow(viewModel)`, keeping it in `OpenedWindows`, and showing it. Headless UI tests build `MainWindow` themselves and never run the App's startup, so this is where they can see the windows, and `OpenedWindows` is the helper for finding them (no `TestAppBuilder` change). `App.axaml.cs` passes `dialogsForWindow`: an `AvaloniaDialogService` owned by the open window whose DataContext is that view model (`WindowOf`). The toast service per window comes with T129.
- [x] T106 [P] [A9] RED: headless UI suite, `UiTests/WindowTests.cs` `CtrlShiftN_WithNothingSelected_OpensWindowOnCurrentPlace`, `ViewMenu_AddNewWindow_OpensWindow`, `SecondaryWindow_CtrlS_Saves`, `SplitToNewWindow_FromFindAndChangeList`. Fail today: no key binding, menu item or secondary shortcuts.
  - *Changed while building:* `CtrlShiftN_WithNothingSelected_OpensWindowOnCurrentPlace`, `ViewMenu_AddNewWindow_OpensWindow`, `SecondaryWindow_CtrlS_Saves`, `SplitToNewWindow_FromFind` (in `WindowTests`), and `PlanChangesTests.CtrlShiftClickChange_OpensNewWindow` for the change list. They failed to build: no `AddNewWindowMenuItemName` or `WindowText.AddNewWindow`.
- [x] T107 [A9] GREEN: View → Add New Window (`Desktop/Views/MainWindow.axaml`, `WindowText.AddNewWindow`), key bindings Ctrl+Shift+N in every window, and File/Edit shortcut key bindings bound to the session's commands in every window (`MainWindow.axaml.cs SetMenuShortcuts` binds the commands even when the menu is hidden); Ctrl+Shift + opening click in Find, change list, comments list, back/forward via `OpenGesture`.
  - *Changed while building:* View → Add New Window (`AddNewWindowMenuItem`, `WindowText.AddNewWindow`, `MainWindowViewModel.AddNewWindowCommand`: the place shown), and Ctrl+Shift+N (Cmd+Shift+N on macOS) in every window → `NewWindowCommand` (the one selected box's place, or the place shown, as Ctrl+T does). The File/Edit key bindings already went on every window from `SetMenuShortcuts`, hidden menu or not, so Ctrl+S in a secondary window needed nothing. Ctrl+Shift + the opening click in Find, the change list, the comments list, Back/Forward and the breadcrumbs already works through `OpenGesture` and `OpenWayClicks` (T079).
- [x] T108 [A9] REFACTOR: run the desktop UI tests.
  - *Changed while building:* No cleanup needed. 863 desktop unit tests and 297 UI tests pass.

## Phase 12: A10 — Each window keeps its own View choices and per-box view actions (action 11)

**Goal:** a new window starts with copies of its source window's View choices (grouping included), each level's hidden/expanded/collapsed boxes and hidden connections, box positions, and plan changes panel state; afterwards they differ per window.
**Test on its own:** unit tests for the copies; a headless UI test with two windows.

- [x] T109 [P] [A10] RED: unit suite, `DesktopTests/ViewModels/CodeLevelViewModelTests.cs` `ViewStateCopy_ThenApply_KeepsHiddenExpandedAndCollapsed`, and the same in `ComponentLevelViewModelTests.cs`, `MethodFlowLevelViewModelTests.cs` (collapsed paths, opened used members), `WorldLevelViewModelTests.cs`, `SystemLevelViewModelTests.cs`, `ConnectionVisibilityTests.cs` (hidden connections). Fail today: no `ViewStateCopy`.
  - *Changed while building:* Written in four files, since World and Component levels keep nothing beyond the base class: `CodeLevelViewModelTests.ViewStateCopy_ThenApply_KeepsHiddenExpandedAndCollapsed`, `MethodFlowLevelViewModelTests.ViewStateCopy_ThenApply_KeepsCollapsedPaths` and `…_KeepsOpenedUsedMembers`, `SystemLevelViewModelTests.ViewStateCopy_ThenApply_KeepsHiddenBoxes` (also checks the two stay separate), `ConnectionVisibilityTests.ViewStateCopy_ThenApply_KeepsHiddenConnections` (on a component level). They failed to build: no `ViewStateCopy`.
- [x] T110 [A10] GREEN: add `Desktop/ViewModels/LevelViewState.cs` and `MapLevelViewModel.ViewStateCopy()` / `ApplyViewState(LevelViewState)`, overridden where a level keeps more.
  - *Changed while building:* `ViewModels/LevelViewState.cs` (hidden, shown by hand, expanded, collapsed, connections hidden / shown to / from / between, and a flow's collapsed paths and opened members). `MapLevelViewModel.ViewStateCopy()` and `ApplyViewState()` (virtual; apply refills the sets, then rebuilds when shown), with a `Refill` helper. Overridden only in `MethodFlowLevelViewModel`. My first flow test toggled twice, which puts a used member back to its start; it was split into two tests.
- [x] T111 [A10] RED: unit suite, `DesktopTests/ViewModels/SystemMapViewModelTests.cs` `ApplyViewState_CopiesViewChoicesGroupingAndLevels` and `AfterCopy_ChangingOneWindowLeavesTheOther`. Fails today: no `ViewStateCopy` on the map.
  - *Changed while building:* Also `ApplyViewState_CopiesChangeListWidthAndCollapsed` (T113). Both failed to build: no `ViewStateCopy` on the map.
- [x] T112 [A10] GREEN: `SystemMapViewModel.ViewStateCopy()` / `ApplyViewState()` (View choices: platform libraries, external packages, other build units, Diffs Only, layout, hidden labels, grouping; each kept level's `LevelViewState` by `MapPlace`, applied to `LevelFor(place)`); `AppSessionViewModel.OpenWindow` applies it.
  - *Changed while building:* `ViewModels/MapViewState.cs`, plus `SystemMapViewModel.ViewStateCopy()` / `ApplyViewState()`. They copy platform libraries, external packages, other build units, Diffs Only, layout, hidden label patterns, grouping (set first, since it closes node levels), the change list's width and collapse, and each kept level's `LevelViewState` by `MapPlace`, applied to `HiddenLevelFor(place)`. `AppSessionViewModel.OpenWindow` applies it before `StartFrom`, which no longer copies the grouping itself.
- [x] T113 [A10] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Width_AndIsHidden_AreCopiedToNewWindow`. Fails today: width lives in the view.
  - *Changed while building:* Written as `SystemMapViewModelTests.ApplyViewState_CopiesChangeListWidthAndCollapsed`, since the copy is made by the map, not the change list. It copies the tree's collapse rather than `IsHidden`, which A14 adds. Failed to build: no `PlanChangesViewModel.Width`.
- [x] T114 [A10] GREEN: move the change list width into `PlanChangesViewModel.Width` (bound two-way from `Desktop/Views/PlanChangesPanel.axaml.cs`) and include it (and `IsHidden` from A14, defaulting false here) in the map's copy.
  - *Changed while building:* `PlanChangesViewModel.Width` (starts at 280); `PlanChangesPanel.axaml` binds `Width` two-way, so the grip drag in `PlanChangesPanel.axaml.cs` writes it unchanged. It's in `MapViewState` along with `IsCollapsed`. A14 adds `IsHidden` to the copy.
- [x] T115 [A10] RED: unit suite, `DesktopTests/Map/BoxPlacementsTests.cs` `CopyFrom_KeepsEachBoxPosition`. Fails today: no copy.
  - *Changed while building:* Also `CopyFrom_KeepsABoxMovedInsideAnExpandedBox`. Both failed to build: no `CopyFrom`.
- [x] T116 [A10] GREEN: `BoxPlacements.CopyFrom(other)` and `MapCanvas.CopyLayoutFrom(MapCanvas source, Func<MapLevelViewModel, MapLevelViewModel?> sameLevelIn)`; `App.axaml.cs` calls it for a new window from its source window's canvas, matching levels by `MapPlace`.
  - *Changed while building:* `BoxPlacements.CopyFrom` (spots, gone spots, orientation, flow or not) and `NestedBoxLayout.CopyFrom` (children's spots). `MapCanvas.CopyLayoutFrom(source, sameLevelIn)` copies each source level's placements into this canvas's state for the same level. The call is in the primary `MainWindow`'s `OnWindowOpened`, not `App.axaml.cs` (see T105), matching levels with `openedMap.LevelFor(sourceMap.PlaceOf(level))`. `WindowOpened` now carries `WindowOpenedEventArgs(Window, From)` so it knows the source window.
- [x] T117 [A10] RED: headless UI suite, `UiTests/WindowTests.cs` `HideInOneWindow_DoesNotHideInTheOther` and `NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping`. Fail today until T112/T116 are wired in startup.
  - *Changed while building:* `HideInOneWindow_DoesNotHideInTheOther` and `NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping` passed at once, since T112 was already applied in `OpenWindow` (guard tests by then). `NewWindow_StartsWithSourceWindowsBoxPositions` failed: the new window laid the moved box out afresh (24,24, not 174,144).
- [x] T118 [A10] GREEN: anything the UI tests still need (copy order: view model state before the canvas lays out).
  - *Changed while building:* Nothing more: the canvas copy runs before the new window is shown, so its first layout already uses the copied spots.
- [x] T119 [A10] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 873 desktop unit tests and 300 UI tests pass.

## Phase 13: A11 — Close a window (action 7)

**Goal:** a secondary window's X, Ctrl+Shift+W or last tab closes only it and never asks; the primary's asks about unsaved work and closes every window; Cancel keeps them all.
**Test on its own:** session unit tests; headless UI tests.

- [x] T120 [P] [A11] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `CloseWindow_Secondary_RemovesOnlyItAndNeverAsks`, `ConfirmExit_Cancel_KeepsEveryWindow`, `ConfirmExit_Discard_ClosesEveryWindowAndTheSystem`. Fail today: no `CloseWindow` / exit closes only one window.
  - *Changed while building:* Also `CloseWindowCommand_InSecondary_ClosesOnlyIt` and `CloseTab_LastTabInSecondary_ClosesOnlyIt`. They failed to build: no `CloseWindow`, `WindowClosed`, `ConfirmExit` or `CloseWindowCommand`.
- [x] T121 [A11] GREEN: `AppSessionViewModel.CloseWindow(window)` (secondary: `Map.Close()`, remove, raise `WindowClosed`), `ConfirmExit()` (guard, then raise `CloseAllRequested`, close the open system); `MainWindowViewModel.CloseWindowCommand`.
  - *Changed while building:* `AppSessionViewModel.CloseWindow(window)`: for a secondary, removes it, closes its map, raises `WindowClosed`; it does nothing for the primary. `ConfirmExit()` runs the unsaved-work guard, raises the existing `CloseRequested` (kept under that name rather than `CloseAllRequested`, since every window already handles it by closing), then closes the open system. `ExitCommand` now runs it. `MainWindowViewModel.CloseWindowCommand`: a secondary closes itself through the session, the primary runs Exit. The last tab closing runs the same command.
- [x] T122 [A11] REFACTOR: run the desktop unit tests.
  - *Changed while building:* No cleanup needed. 878 desktop unit tests pass.
- [x] T123 [P] [A11] RED: headless UI suite, `UiTests/WindowTests.cs` `SecondaryWindowCloseButton_ClosesOnlyIt_PrimaryAndSystemStayOpen` (the request's must-not-break case), `CtrlShiftW_InSecondary_ClosesOnlyIt`, `ClosingSecondarysLastTab_ClosesIt`, `PrimaryClose_WithUnsavedWork_AsksThenClosesAll`, `PrimaryClose_Cancel_KeepsAllOpen`. Fail today: closing goes through the one-window path.
  - *Changed while building:* All five passed on their first run, because T124's view change was written before them in this session, not because the old code worked. So they guard the result rather than proving the old path failed. The old `OnClosing` sent every window's X through the unsaved-work question, then closed the system.
- [x] T124 [A11] GREEN: `Desktop/Views/MainWindow.axaml.cs` `OnClosing` branches on `IsPrimary` (secondary: `Session.CloseWindow`, no question; primary: today's confirm path, then `CloseAllRequested` closes every other window); Ctrl+Shift+W key binding → `CloseWindowCommand`; `App.axaml.cs` sets `desktop.ShutdownMode = ShutdownMode.OnMainWindowClose` and closes windows on `WindowClosed`.
  - *Changed while building:* `MainWindow.OnClosing`: a secondary marks itself confirmed and calls `Session.CloseWindow` (no question). The primary cancels, then awaits `Session.ConfirmExit()`, whose `CloseRequested` closes every window. Closing no longer calls `CloseOpenSystem` itself, since `ConfirmExit` does. Every window handles `WindowClosed` (the primary forgets it; the window closes itself when the close came from its key or last tab) and unsubscribes from the session when closed. Only the primary handles `BringToFrontRequested`. Ctrl+Shift+W (Cmd+Shift+W) → `CloseWindowCommand`. `App.axaml.cs` sets `ShutdownMode.OnMainWindowClose`. No `WindowClosed` handling was needed in the App, since the windows close themselves.
- [x] T125 [A11] REFACTOR: run the desktop UI tests.
  - *Changed while building:* No cleanup needed beyond moving a stray closing comment onto `OnClosing`. 305 UI tests pass.

## Phase 14: A12 — One system, seen and changed from every window (actions 13, 14)

**Goal:** every window's title shows the same `*`; changes from any window show at once in all; plans open and close for all; toasts show in the window that made the change (reload toast in the active window); one cut item works across windows.
**Test on its own:** unit and headless UI tests.

- [x] T126 [P] [A12] RED: headless UI suite, `UiTests/WindowTests.cs` `ChangeInSecondary_BothTitlesShowStar` and `AddComponentInOneWindow_ShowsInTheOther`. Should pass once windows share the session's `Title` and the one open system: mark as **guard tests**.
  - *Changed while building:* **Guard tests**, both passed at once: every window binds the session's one `Title`, and every map follows the one open system's `Changed`. `ChangeInSecondary_BothTitlesShowStar` saves first, then adds a component from the secondary window.
- [x] T127 [P] [A12] RED: headless UI suite, `UiTests/WindowTests.cs` `OpenPlanFromPrimary_SecondaryShowsPlan` and `ClosePlan_TurnsOffDiffsOnlyInEveryWindow`. **Guard tests** if each map already follows `Changed`; otherwise they fail for the window that doesn't.
  - *Changed while building:* **Guard tests**, both passed at once: each map already follows `Changed`, so a plan opened from the primary shows in the secondary, and closing it turns Diffs Only off in both.
- [x] T128 [A12] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `Changed_ToastShowsInWindowThatStartedTheWrite` and `FolderChanged_ToastShowsInActiveWindow`. Fails today: toasts go to one service.
  - *Changed while building:* Failed to build: no `toastsForWindow` constructor argument, no `MainWindowViewModel.NoteActivated`.
- [x] T129 [A12] GREEN: `MapActivity` raises `WriteStarted`; the session notes the window whose map started the last write and shows `Changed` summaries through that window's `IToastService`; `FolderChanged` uses the active window's (the session tracks the active window from each window's `Activated`, raised by `MainWindow.axaml.cs`).
  - *Changed while building:* `MapActivity.WriteStarted` is raised as either `WriteInBackground` starts. Each window handles its map's event with `Session.NoteWriteStarted(this)`. The session shows a `Changed` summary through that window's toast service (`ToastsOf(lastWriter)`, falling back to the primary's for a change with no write noted, or a window since closed), and `FolderChanged` through the active window's. `MainWindow.axaml.cs` raises `NoteActivated` on `Activated`. Per-window toast services come from a new last constructor argument `toastsForWindow`, which `App.axaml.cs` passes as `AvaloniaToastService(() => thatWindow.Toasts)` (null: all through the primary's).
- [x] T130 [A12] RED: unit suite, `DesktopTests/ViewModels/CodeMoveMenuTests.cs` `CutInOneWindow_MarksIsCutInOtherWindowsLevels`, `PasteInOtherWindow_MovesTheItem`, `EscInAnyWindow_ClearsCutEverywhere`. Fail today: `Cut` lives on each `SystemMapViewModel`.
  - *Changed while building:* Written as `CutInOneWindow_MarksIsCutInOtherWindowsLevels`, `PasteInOtherWindow_CanPasteTheCutItem` (the other window's Paste turns on; the paste itself is the code level's, which `Paste_*` already covers), `EscInAnyWindow_ClearsCutEverywhere`, plus the guard `ClosePlan_ClearsTheCutInEveryWindow`, which passed at once. The first three failed: each map had its own cut.
- [x] T131 [A12] GREEN: add `Desktop/ViewModels/SharedCodeCut.cs` (observable `Cut`, `Targets`), owned by `AppSessionViewModel` and passed to each window's `SystemMapViewModel`; move `Cut`/`CutCode`/`ClearCut`/targets logic from `SystemMapViewModel.CodeMoves.cs` to read and write it, and every window's levels re-mark `IsCut` when it changes; the plan closing clears it once.
  - *Changed while building:* `ViewModels/SharedCodeCut.cs` (observable `Cut`, `Start`, `Clear`, `Close`). It follows the system's `Changed` itself, once for all windows: the plan closing clears the cut, and any other change works out the targets again, through the activity of the map the item was cut on. The session makes one per system shown and passes it through `MainWindowViewModel.ShowSystem` to each `SystemMapViewModel`. A map made on its own (tests) makes and owns one. `SystemMapViewModel.CodeMoves.cs` now reads and writes it, and re-marks its levels' `IsCut` when the cut node changes; `FollowCutChange` and the map's own `FillCutTargets` moved into the shared cut. The targets live in `Cut.Targets` (a `CodeCut` field), not a separate `Targets` property.
- [x] T132 [A12] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 884 desktop unit tests and 309 UI tests pass.

## Phase 15: A13 — Close, open or start another system (actions 18, 20)

**Goal:** after the unsaved-work prompt, every secondary window closes and the primary has one World tab of the new system; nothing about tabs or windows is saved.
**Test on its own:** unit and headless UI tests.

- [x] T133 [A13] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `OpenSystem_ClosesSecondaryWindows_PrimaryHasOneWorldTab` and `NewSystem_Cancelled_KeepsWindows`. Fails today: the primary keeps its tabs and secondaries stay.
  - *Changed while building:* Written as `NewSystem_ClosesSecondaryWindows_PrimaryHasOneTab` (starting a new system goes through the same `Show` as opening one) and `NewSystem_Cancelled_KeepsWindows`. The first failed as expected: the secondary window stayed. The second passed at once (a **guard test**: Cancel stops before `Show`). The request's "one World tab" is the tab a system opens with today: action 20 is marked already built (A), and a new map starts on the system level. So the test checks one tab on the system level, not the World level.
- [x] T134 [A13] GREEN: the session's `Show(openSystem)` closes every secondary window (`CloseWindow`) and resets the primary's `MapTabsViewModel` to one World tab, with the new map's grouping at its `StartingGrouping`.
  - *Changed while building:* `AppSessionViewModel.Show(openSystem)` first closes every secondary window through `CloseWindow`. The primary then gets a new map (as before), which starts with one tab and its grouping at the new system's `StartingGrouping`, so no tab reset was needed. The shared cut is made again for the new system.
- [x] T135 [A13] RED: headless UI suite, `UiTests/WindowTests.cs` `OpenAnotherSystem_ClosesSecondaryWindows`. Fails today until T134.
  - *Changed while building:* Passed on its first run, since T134 was already in place: the new window's X-less close comes from `CloseWindow`'s `WindowClosed`, which A11 wired into `MainWindow`.
- [x] T136 [A13] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 886 desktop unit tests and 310 UI tests pass.

## Phase 16: A14 — Hide the plan changes panel (action 15)

**Goal:** while a plan is open, the panel hides to a thin strip at the map's edge; clicking it brings it back; kept per window.
**Test on its own:** unit and headless UI tests.

- [x] T137 [A14] RED: unit suite, `DesktopTests/ViewModels/PlanChangesViewModelTests.cs` `Hide_ThenShow_TogglesIsHidden` (separate from `IsCollapsed`). Fails today: no `IsHidden`.
  - *Changed while building:* Failed to build: no `IsHidden`, `HideCommand`, `ShowCommand` or `ShownWidth`. `ApplyViewState_CopiesChangeListWidthAndCollapsed` became `…WidthCollapsedAndHidden` (the copy T114 left for here).
- [x] T138 [A14] GREEN: `PlanChangesViewModel.IsHidden` with `HideCommand` / `ShowCommand`.
  - *Changed while building:* `PlanChangesViewModel.IsHidden`, with `HideCommand` / `ShowCommand`, `IsListShown`, `HiddenStripWidth` (18) and `ShownWidth` (the width, or the strip's while hidden). It's separate from `IsCollapsed` and from `IsShown` (a plan open). `MapViewState` copies it to new windows.
- [x] T139 [A14] RED: headless UI suite, `UiTests/PlanChangesTests.cs` `HideButton_ShowsEdgeStrip_ClickStripBringsPanelBack`. Fails today: no hide button.
  - *Changed while building:* Failed to build: no `HideButtonName`, `ShowStripName`, `MapText.HidePlanChanges` or `MapText.ShowPlanChanges`.
- [x] T140 [A14] GREEN: hide button and edge strip in `Desktop/Views/PlanChangesPanel.axaml(.cs)` (names as constants, texts in `MapText`).
  - *Changed while building:* `PlanChangesPanel.axaml`: a `HideButton` (‹) beside the collapse toggle, and a `ShowStrip` button (›) docked left that shows only while hidden. The grip and the list hide meanwhile, and the panel's `Width` binds `ShownWidth` one way. The grip drag now writes `PlanChangesViewModel.Width`, clamped to `NarrowestWidth`/`WidestWidth` constants in the code-behind, which replace the control's `MinWidth`/`MaxWidth` (those would keep the strip from being narrow). Texts and glyphs are in `MapText`.
- [x] T141 [A14] REFACTOR: run the desktop unit and UI projects.
  - *Changed while building:* No cleanup needed. 887 desktop unit tests and 311 UI tests pass.

## Phase 17: A15 — Reorder, detach and join tabs by dragging (actions 8, 9, 10; D3)

**Goal:** Chrome-style drag: tabs slide aside while reordering; about 5 mm off the bar the tab becomes a window under the pointer; dropping on another window's bar joins it at the half it's over; a secondary's only tab drags its window; the primary's last tab can't come off.
**Test on its own:** unit tests for the math and the tab moves; headless UI tests for reorder and the menu path; a manual check on Linux (X11 and Wayland) for the live window.

- [x] T142 [P] [A15] RED: unit suite, `DesktopTests/Map/TabDropSpotTests.cs` `IndexAt_FirstHalfOfTab_IsBeforeIt`, `IndexAt_SecondHalf_IsAfterIt`, `IndexAt_PastLastTab_IsEnd`. Fail today: no class.
  - *Changed while building:* Failed to build: no `TabDropSpot`. Added `IndexAt_BeforeFirstTab_IsStart` too. `IndexAt` takes the tab bounds and the pointer's x.
- [x] T143 [P] [A15] RED: unit suite, `DesktopTests/Map/TabDetachRuleTests.cs` `IsDetached_UnderFiveMillimetres_IsFalse`, `IsDetached_PastFiveMillimetres_IsTrue`, `IsDetached_ScalesWithRenderScaling`. Fail today: no class.
  - *Changed while building:* Failed to build: no `TabDetachRule`. Added `IsDetached_AlongTheBar_IsFalse` too. `IsDetached(pointer, bar, renderScaling)` works in screen pixels and measures the distance outside the bar's bounds.
- [x] T144 [A15] GREEN: `Desktop/Map/TabDropSpot.cs` and `Desktop/Map/TabDetachRule.cs` (5 mm at 96 device-independent pixels per inch; the distance a named constant).
  - *Changed while building:* `Map/TabDropSpot.cs` and `Map/TabDetachRule.cs` (`DetachMillimetres = 5`; 5 mm at 96 pixels per inch ≈ 19 device-independent pixels, times the screen's scaling). 8 tests pass.
- [x] T145 [P] [A15] RED: unit suite, `DesktopTests/ViewModels/MapTabsViewModelTests.cs` `Move_ReordersTab`, `TakeOut_LastTabOfPrimary_IsRefused`, `CanTakeOut_LastTabOfSecondary_IsTrue`, `Insert_AtIndex_KeepsTabsHistory`. Fail today: methods missing.
  - *Changed while building:* Failed to build: no `Move`, `KeepsLastTab`, `TakeOut`, `CanTakeOut` or `Insert`. Added `Move_ToItsOwnSpot_ChangesNothing` and `TakeOut_Active_ShowsItsNeighbour` too.
- [x] T146 [A15] GREEN: `Move`, `TakeOut`, `Insert`, `CanTakeOut` in `MapTabsViewModel` (the primary flag comes from its window).
  - *Changed while building:* `MapTabsViewModel.KeepsLastTab` (set from `MainWindowViewModel.IsPrimary` when its map is set), `CanTakeOut`, `Move(tab, dropIndex)` (a drop spot, as `TabDropSpot` gives it), `TakeOut` (shows the neighbour, as closing does, but never raises `Emptied`: the session closes the emptied window), `Insert` (shows the tab).
- [x] T147 [A15] RED: unit suite, `DesktopTests/ViewModels/AppSessionViewModelTests.cs` `SplitToNewWindow_MovesTabWithItsHistory_CopiesSourceView`, `JoinTab_IntoOtherWindow_TakesThatWindowsView_ClosesEmptiedSecondary`. Fail today: no split or join.
  - *Changed while building:* Failed to build: no `SplitToNewWindow` or `JoinTab`. Added `SplitToNewWindow_LastTabOfPrimary_IsRefused` and `JoinTab_FromWindowWithOtherTabs_KeepsThatWindow`.
- [x] T148 [A15] GREEN: `AppSessionViewModel.SplitToNewWindow(tab, from, screenPoint)` and `JoinTab(tab, from, to, index)` (close `from` when it's a secondary left with no tabs); the target map shows the tab through its own `LevelFor`.
  - *Changed while building:* `AppSessionViewModel.SplitToNewWindow(tab, from)` (no screen point: the view places the window, which the coordinator does) and `JoinTab(tab, from, to, index)`. Both use the new `SystemMapViewModel.TakeIn(source, tab, index)`, which copies the tab's history onto its own levels (`HiddenLevelFor`), as `StartFrom` does for a new window. So the moved tab is a new `MapTabViewModel`, not the same object. `OpenWindow` now shares `NewWindowFrom` and `Opened` with the split. `MainWindowViewModel.SplitTabCommand` now calls `SplitToNewWindow`, so the primary's last tab can't be split off.
- [x] T149 [A15] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - *Changed while building:* Small cleanup: `OpenWindow` and `SplitToNewWindow` share window creation. 905 desktop unit tests pass.
- [x] T150 [A15] RED: headless UI suite, `UiTests/TabTests.cs` `DragTabAlongBar_Reorders` and `TabMenu_SplitToNewWindow_MovesTabToNewWindow`. Fail today: no dragging and the menu item is disabled.
  - *Changed while building:* `DragTabAlongBar_Reorders` failed as expected (order unchanged). `TabMenu_SplitToNewWindow_MovesTabToNewWindow` passed at once: A9 (T106) had already put Split to New Window in the tab menu, enabled. So it's a **guard test** here.
- [x] T151 [A15] GREEN: in `Desktop/Views/MapTabBar.cs`, press captures the pointer; moves within the bar use `TabDropSpot` and slide the other tabs with a short composition animation; release calls `Move`; enable Split to New Window in the tab menu.
  - *Changed while building:* `MapTabBar`: a left press on a tab captures the pointer. Past 4 pixels it reorders: the dragged tab follows the pointer, the others slide aside, and the release calls `Tabs.Move` at `TabDropSpot`. The slide is eased by a new `Map/TabSlide<TTab>` (with 3 tests in `TabSlideTests`), stepped by a 16 ms `DispatcherTimer`, not a composition animation. That's simpler for a control that draws itself in `Render`.
- [x] T152 [A15] GREEN: add `Desktop/Views/TabDragCoordinator.cs` (built in `App.axaml.cs`; `Register(window, bar)` on `WindowOpened`, unregister on close; `BarAt(screenPoint)` from each bar's screen bounds); past `TabDetachRule`, the bar asks the session to split (or, for a secondary's only tab, moves that window) and the dragged window follows the pointer (`Window.Position`); over another bar, that bar opens a gap at `TabDropSpot`; release over it calls `JoinTab`, elsewhere leaves the window there.
  - *Changed while building:* `Views/TabDragCoordinator.cs` (`Register`, `Unregister`, `Detach`, `DragTo`, `Drop`, `BarAt`). **Changed from plan:** the primary `MainWindow` makes it, not `App.axaml.cs`. The primary already shows and tracks every other window (`OnWindowOpened`/`OnWindowClosed`), and the UI tests build `MainWindow` directly, so wiring it in App would leave it untested. Bars find their window through the new `MainWindow.TabStrip`. A split window holds its own copy of the tab, so the coordinator carries that copy (a bug the join test caught). The bar also gained `ScreenBounds`, `DropIndexAt`, `ShowDropGap` and `HideDropGap`.
- [x] T153 [A15] RED: headless UI suite, `UiTests/TabTests.cs` `DragOffBarPastThreshold_DetachesIntoNewWindow` (headless pointer events with screen points). Fails today until T152. If headless mode can't move a window, keep only the view-model path (T147) and record that in the test file.
  - *Changed while building:* Headless mode can move windows, so no fallback was needed. `DragOffBarPastThreshold_DetachesIntoNewWindow`, `DragOffBarAndBack_JoinsTheBarAgain` and the guard `DragOffBar_PrimarysLastTab_StaysOnTheBar` all pass. They were written after T152 was built, so they never showed RED. The join test did fail once, on the tab-copy bug fixed in T152.
- [x] T154 [A15] REFACTOR: tidy the drag state into small methods; run the desktop unit and UI projects.
  - *Changed while building:* The drag state is split into small methods (`TryDetach`, `EndDrag`, `Spots`, `StartSliding`, `OnSlideTick`, `GrabInWindow`). 908 desktop unit tests and 316 UI tests pass.
- [x] T155 [A15] Manual check (no automated suite fits): run the app on Linux X11 and Wayland and on Windows if available; reorder, detach, move a secondary by its only tab, join another window at each half, and try to detach the primary's last tab. Note what differs on Wayland in the PR.
  - *Changed while building:* **Not done by me: needs a person at the mouse.** This machine runs X11 (`DISPLAY=:1`), but a real drag can't be driven from here. Still to check by hand: reorder; detach; move a secondary by its only tab; join another window at each half; try to detach the primary's last tab. Expect Wayland not to let the app place windows (`Window.Position` is ignored there), so a detached window may not follow the pointer.
  - *Done (2026-12-22):* the developer verified this by hand.

## Final phase: Polish

- [x] T156 [P] Apply `architecture/doc-changes.md` to `docs/architecture/services.md`, `components/vizarchitect-app-desktop/{README,conventions,components,component-diagram}.md`, `components/vizarchitect-app-cli/components.md`, and `modules/VizArchitect.{CodePort,CodePort.Net,Core.Api,Core}.md`.
  - *Changed while building:* Applied to all ten files. **Written to match the built code where it differs from the plan:** `--grouping` only on `map show`, `flow show` and `find` (as T047 found); `NavigationHistory` holds the window's own level places and moved tabs copy it (`CopyFor`, `TakeIn`); only `OpenSystemApi.EditCodeNode` reads `NaturalGroupings`, the other plan rules use namespace (as T035 recorded); `SystemMapViewModel.Cut` stays, reading `SharedCodeCut`; the primary `MainWindow` owns `TabDragCoordinator`. The request-flow diagram's Save participant is now `AppSessionViewModel`. The Mermaid diagrams weren't rendered (no `mmdc`); they were checked by eye.
- [x] T157 [P] Create the domain docs for the new concepts: run `/mich-docs-init-domain-concept "Map Tab" Workspace` and `/mich-docs-init-domain-concept "Map Window" Workspace`.
  - *Changed while building:* Ran `/mich-docs-init-domain-concept` for both: new `docs/domain/workspace/map-tab.md` and `docs/domain/workspace/map-window.md`, a Workspace area in `docs/domain/README.md`, and `:MapTab`, `:MapWindow` with 4 relationships in `ontology.ttl` (checked by eye; no Turtle checker is installed). Confluence was skipped: no project space is recorded. The skill's open-questions step found nothing to add.
- [x] T158 [P] Apply the request's **Domain changes** redefinitions to `docs/domain/map/system.md`, `map/code/namespace.md`, `map/code/code-folder.md`, `map/code/code-file.md`, `planning/plan.md`, `adapters/language-adapter.md`.
  - *Changed while building:* Applied every Redefines entry, each found word for word: `map/system.md`, `map/code/namespace.md`, `map/code/code-folder.md`, `map/code/code-file.md`, `planning/plan.md`, `adapters/language-adapter.md`. Also added reverse Related links to Map Window and Map Tab in `system.md` and `plan.md`, and brought the README one-liners for Code File, Code Folder and Namespace to "shown when a map window is grouped by …".
- [x] T159 Search the repository for every name removed in this change (`SetCodeGrouping`, `SetCodeGroupingChange`, `GroupingSet`, `CodeGroupingOutput`, `EditSystemDetailsButton`, `RefreshAllCodeButton`, `SystemMapViewModel.Cut`, `shownGrouping`) and delete any dead reference, recursively.
  - *Changed while building:* Searched `src/`, `tests/` and `docs/` for every removed name (plus `FollowCutChange` and `FillCutTargets`). One dead reference was left, and I deleted it: `Assert.DoesNotContain("SetCodeGrouping", openSystem.Calls)` in `MainWindowViewModelTests`, which checked a method that no longer exists. Kept on purpose: `SystemDetailsTests` still looks up `EditSystemDetailsButton`/`RefreshAllCodeButton` by name, to prove the buttons are gone, and `shownGrouping` is now only a local variable in `PlanCommentsViewModel.Reload`. Older specs under `specs/` still mention the names as history and stay as they are.
- [x] T160 Run `dotnet test VizArchitect.sln`; everything passes (compare with T001).
  - *Changed while building:* `dotnet test VizArchitect.sln`: every project passes (1037, 908, 316, 242, 135, 48 and 2 tests; 2,688 in all, 0 failing). T001 found nothing failing on main, so nothing to compare against.
- [x] T161 Check the working tree is clean of stray files; run the `/simplify` or `mich-revise-code-style` review on the change set if wanted.
  - *Changed while building:* No stray files: every untracked file is a new source or test of this change, and the three deletions are the planned removals. No `/simplify` or `mich-revise-code-style` pass was run; it's optional, and left for the review before committing.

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

Re-run after `/mich-implement` (2026-12-14), against the task list as built.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Notes from the build:**

- No tasks were added. Extra tests were written inside existing tasks (each named in its note),
  and a few classes not in the design were added inside them: `TabSlide` (T151),
  `SystemMapViewModel.TakeIn` (T148) and `PlanChangesViewModel.IsHidden`'s `ShownWidth` (T138).
- C4: some RED tests were written after their GREEN code, so they never showed RED (T123, T135,
  T153). They're noted as such in those tasks; each covers behavior that now passes.
- T155 is a manual check; the developer verified it by hand (2026-12-22).

**Fixed while checking:** None.
