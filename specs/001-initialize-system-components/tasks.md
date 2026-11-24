# Tasks: Initialize a system and its components

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

No suite is documented yet, so none has a **When to use** section. Until T010 to T012 write them,
tasks pick suites from decision D6:

| Suite | Project(s) | Use it for |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | One class at a time, with fakes for ports: domain rules, `OpenSystem` and changes, view models with a fake dialog service |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | Core's JSON folder store and machine settings against real files in a temp folder |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | Real Avalonia windows, run headless: File menu states, dialogs, title mark, save/discard/cancel prompt. Dialogs that open OS pickers are replaced by a scripted dialog service |

Ports in Core unit tests use hand-written fakes (`FakeSystemFolderStore`, `FakeCodeLocationSettings`)
that record what they were sent. For a command, the tests assert on what was sent; no mocking library
is added.

## Phase 1: Setup

- [x] T001 Create `.gitignore` at the repository root from `dotnet new gitignore`.
- [x] T002 Create `.editorconfig` at the repository root: 2-space indentation for every file type, C# next-line braces (`csharp_new_line_before_open_brace = all`), and `var` only when the type is obvious (`csharp_style_var_when_type_is_apparent = true`, `csharp_style_var_elsewhere = false`, `csharp_style_var_for_built_in_types = false`) (`docs/conventions/code-style.md`, `docs/conventions/csharp-code-style.md`).
- [x] T003 Create `Directory.Build.props` at the repository root: `net10.0`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<GenerateDocumentationFile>true</GenerateDocumentationFile>` for `src/` projects.
- [x] T004 Create `Directory.Packages.props` at the repository root with central package versions (latest stable at implementation time): Avalonia 12 (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Skia`, `Avalonia.Headless.XUnit`), `CommunityToolkit.Mvvm`, `Msagl`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` (D5, D6, design note D5).
  - _Changed:_ `xunit.v3` 3.2.2 instead of `xunit`, because `Avalonia.Headless.XUnit` 12.2 is built on xUnit v3 3.2.2; `xunit.runner.visualstudio` 3.1.5 to match. Also added a repo `nuget.config` that uses nuget.org only, because a machine with extra package sources gets warning NU1507 under central package versions.
- [x] T005 Create `src/Core/VizArchitect.Core/VizArchitect.Core.csproj` (class library, no package references) (D1).
- [x] T006 Create `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj` (Avalonia WinExe referencing `VizArchitect.Core`, Avalonia packages, `CommunityToolkit.Mvvm`, `Msagl`), plus `Program.cs`, `App.axaml` and `App.axaml.cs` that start Avalonia and show an empty `Views/MainWindow.axaml` (D1, D5).
- [x] T007 Create the four test projects, each referencing xUnit and `Microsoft.NET.Test.Sdk` (D6):
  - `tests/Core/VizArchitect.Core.Tests/VizArchitect.Core.Tests.csproj` → references Core
  - `tests/Core/VizArchitect.Core.IntegrationTests/VizArchitect.Core.IntegrationTests.csproj` → references Core
  - `tests/Apps/VizArchitect.App.Desktop.Tests/VizArchitect.App.Desktop.Tests.csproj` → references App.Desktop and Core
  - `tests/Apps/VizArchitect.App.Desktop.UiTests/VizArchitect.App.Desktop.UiTests.csproj` → references App.Desktop, Core, `VizArchitect.App.Desktop.Tests` (to share its scripted dialog service) and `Avalonia.Headless.XUnit`, with an `AvaloniaTestApplication` attribute pointing at a headless `TestAppBuilder.cs`
- [x] T008 Create `VizArchitect.sln` at the repository root and add all six projects (`dotnet new sln`, `dotnet sln add`).
- [x] T009 Run `dotnet build VizArchitect.sln` and `dotnet test VizArchitect.sln`; both succeed with zero tests.
- [x] T010 [P] Run `/mich-docs-init-test-suite` with the unit-tests description from `architecture/doc-changes.md`.
- [x] T011 [P] Run `/mich-docs-init-test-suite` with the integration-tests description from `architecture/doc-changes.md`.
- [x] T012 [P] Run `/mich-docs-init-test-suite` with the headless-UI-tests description from `architecture/doc-changes.md`.
  - _Changed:_ T010 to T012 ran in parallel, so the three lines in `docs/architecture/test-suites/README.md` were added afterwards in one edit. The unit suite set the test layout (`// Given`, `// When`, `// Then`); the integration and headless UI suites now say the same.

## Phase 2: Foundational

Blocks every action: the domain basics, the open system and its pending list, the ports, and the
main window shell.

- [x] T013 [P] Create `tests/Core/VizArchitect.Core.IntegrationTests/TempFolder.cs`: a disposable that makes a unique folder under the OS temp folder and deletes it on dispose.
- [x] T014 [P] Create `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs`: an `IDialogService` whose answers (folders, dialog results, unsaved choice) are queued by the test, and which records every error shown. The headless UI suite uses it too.
  - _Changed:_ also creates `src/Apps/VizArchitect.App.Desktop/Dialogs/IDialogService.cs` and `Dialogs/UnsavedChoice.cs` (moved here from T034), because the fake can't compile without them.
- [x] T015 RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Systems/ItemIdTests.cs` → `Parse_AcceptsLowercaseLettersDigitsAndHyphensStartingWithALetter` (theory: `orders-api`, `a1`, `shop`). Fails: `ItemId` doesn't exist.
- [x] T016 RED: Unit suite. `ItemIdTests.Parse_RejectsAnythingElse` (theory: `Orders`, `orders api`, `1orders`, `-orders`, empty) expects `DomainRuleException` with a reason. Fails: `ItemId` doesn't exist.
- [x] T017 GREEN: Create `src/Core/VizArchitect.Core/Systems/ItemId.cs` (value type, `Parse`, the format rule as a named constant) and `Systems/DomainRuleException.cs`.
- [x] T018 REFACTOR: Tidy `ItemId` and its tests; add `///` comments to public members; run the Core unit suite.
- [x] T019 RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Systems/ItemNameTests.cs` → `IsSame_IgnoresCapitalLetters` and `RequireValid_RejectsBlankName`. Fails: `ItemName` doesn't exist.
- [x] T020 GREEN: Create `src/Core/VizArchitect.Core/Systems/ItemName.cs` (`IsSame`, `RequireValid`).
- [x] T021 RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemTests.cs` → `Constructor_KeepsIdNameAndDescription_WithNoComponentsAndNeverRefreshed` (empty `Components`, null `LastRefreshedAt`, null `SharedCodeLocation`). Fails: `SoftwareSystem` doesn't exist.
- [x] T022 RED: Unit suite. `SoftwareSystemTests.Constructor_RejectsBlankName` expects `DomainRuleException`. Fails: `SoftwareSystem` doesn't exist.
- [x] T023 GREEN: Create `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs` (constructor and read-only properties from the class diagram) and `Systems/Component.cs` (`Id`, `Name`, `Description`, `SystemId`).
- [x] T024 REFACTOR: Tidy `ItemName`, `SoftwareSystem` and `Component`; run the Core unit suite.
- [x] T025 Create the Core ports, no behavior: `src/Core/VizArchitect.Core/Storage/ISystemFolderStore.cs` (`CheckFolder`, `Load`, `Save(system, path, filesToWrite, filesToDelete)`), `Storage/FolderCheck.cs`, `Settings/ICodeLocationSettings.cs` (keyed by system folder path), `Settings/CodeLocationSource.cs`, `Settings/MachineCodeLocation.cs`, `Editing/ISystemChange.cs` (`FilesToWrite`, `FilesToDelete`, `ApplyTo`), `Editing/ItemRef.cs` (the system, or a component ID).
- [x] T026 [P] Create `tests/Core/VizArchitect.Core.Tests/Fakes/FakeSystemFolderStore.cs` and `Fakes/FakeCodeLocationSettings.cs`: record every call's arguments; can be told to throw.
- [x] T027 RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs` → `Apply_AddsChangeToPendingAndRaisesChanged` (with a test-only change). Fails: `OpenSystem` doesn't exist.
- [x] T028 RED: Unit suite. `OpenSystemTests.Apply_WhenChangeBreaksARule_KeepsPendingAsItWasAndRethrows`. Fails: `OpenSystem` doesn't exist.
- [x] T029 RED: Unit suite. `OpenSystemTests.HasUnsavedChanges_IsTrueOnlyWhilePendingIsNotEmpty`. Fails: `OpenSystem` doesn't exist.
- [x] T030 GREEN: Create `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`: constructor (system, folder path or none, store, settings), `System`, `FolderPath`, `PendingChanges`, `HasUnsavedChanges`, `Changed`, `Apply` (apply first; add to pending only if no rule broke) (D3).
- [x] T031 REFACTOR: Tidy `OpenSystem` and the ports; `///` comments on public members; run the Core unit suite.
- [x] T032 RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs` → `WithNoSystemOpen_TitleIsAppNameAndSaveCannotExecute`. Fails: `MainWindowViewModel` doesn't exist.
- [x] T033 RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/MainWindowTests.cs` → `Startup_ShowsNoSystemAndAFileMenu` (title `VizArchitect`; File menu has New system, Open system, Save disabled, Exit). Fails: the window has no menu.
- [x] T034 GREEN: Create `src/Apps/VizArchitect.App.Desktop/Dialogs/IDialogService.cs` and `Dialogs/UnsavedChoice.cs`; `ViewModels/MainWindowViewModel.cs` (`Title`, `Map`, `NewSystemCommand`, `OpenSystemCommand`, `SaveCommand` with `CanExecute` false while no system is open, `ExitCommand`); File menu in `Views/MainWindow.axaml` bound to it; wire services in `App.axaml.cs`. Title and menu text as named constants (D5).
  - _Changed:_ `IDialogService` and `UnsavedChoice` were already made in T014. Menu and title text live in `Views/WindowText.cs`. `MainWindow` takes its view model in its constructor, so the app project ignores Avalonia warning AVLN3001 (runtime XAML loading isn't used). New system, Open system and Save are empty commands until A1, A5 and A4 fill them in.
- [x] T035 REFACTOR: Tidy the shell; run the App unit and headless UI suites.

## Phase 3: A1 — Start a new system

**Goal:** File → New system asks for ID, name and description and opens the new system, unsaved,
with nothing written (flow `new-system.md`; request 1, 1.1, 1.3).
**Test on its own:** start the app, File → New system, enter details: the map opens empty, the title
has `*`, the status shows "Never refreshed", and no folder exists.

- [x] T036 [A1] RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs` → `CreateNew_ReturnsSystemWithOneCreateSystemChangePendingAndNoFolder`. Fails: `SystemSessions` doesn't exist.
- [x] T037 [A1] RED: Unit suite. `SystemSessionsTests.CreateNew_RejectsAnInvalidId` expects `DomainRuleException`. Fails: `SystemSessions` doesn't exist.
- [x] T038 [A1] GREEN: Create `src/Core/VizArchitect.Core/Editing/SystemSessions.cs` (`CreateNew`) and `Editing/Changes/CreateSystemChange.cs` (writes the system file and nothing else).
- [x] T039 [A1] REFACTOR: Tidy; run the Core unit suite.
- [x] T040 [A1] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/NewSystemDialogViewModelTests.cs` → `Confirm_WithAnInvalidIdOrBlankName_ShowsTheReasonAndStaysOpen`. Fails: the view model doesn't exist.
- [x] T041 [A1] RED: Unit suite. `MainWindowViewModelTests.NewSystem_WhenConfirmed_OpensTheSystemWithAStarredTitle` (title `* <name> — VizArchitect`, `Map` set, `SaveCommand` can execute). Fails: `NewSystem` does nothing.
- [x] T042 [A1] RED: Unit suite. `MainWindowViewModelTests.NewSystem_WhenCancelled_KeepsNoSystemOpen`. **Guard test**: passes today because `NewSystem` does nothing; keep it.
- [x] T043 [A1] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs` → `StatusText_IsNeverRefreshedWhenTheCodeHasNeverBeenRead`. Fails: `SystemMapViewModel` doesn't exist.
- [x] T044 [A1] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/NewSystemTests.cs` → `FileNewSystem_OpensAnEmptyMapWithStarredTitleAndNeverRefreshed` (scripted dialog answers). Fails: no dialog or map view yet.
- [x] T045 [A1] GREEN: Create `src/Apps/VizArchitect.App.Desktop/ViewModels/NewSystemDialogViewModel.cs` and `Views/NewSystemDialog.axaml`; `ViewModels/SystemMapViewModel.cs` (`StatusText`) and `Views/SystemMapView.axaml` (map area and status bar); `MainWindowViewModel.NewSystem` and `Title` (star while `HasUnsavedChanges`, reloads on `Changed`); `Dialogs/AvaloniaDialogService.cs` with `ShowDialog`.
  - _Changed:_ dialog view models share a new `ViewModels/RuleCheckedDialogViewModel.cs`, whose `Confirm()` keeps the dialog open and shows the reason when a domain rule breaks. Dialog text is in `Views/DialogText.cs`, map text in `Views/MapText.cs`. `AvaloniaDialogService` was built whole (folder pickers, `Views/MessageDialog.axaml`, `Views/UnsavedChangesDialog.axaml`), because its interface needs every member to compile; A4 to A7 only call it. The app can't build `SystemSessions` without a store and settings, so `Startup/UnbuiltStorage.cs` stands in until A4 and A6. `VizArchitect.App.Desktop.Tests` references `VizArchitect.Core.Tests` to reuse its fakes. The map sits in a panel whose visibility follows `Map`.
- [x] T046 [A1] REFACTOR: Tidy; run the App unit and headless UI suites.

## Phase 4: A2 — Add, edit and remove components

**Goal:** components are added, edited and removed by hand and shown as boxes; each change is
pending (flow `manage-components.md`; request 3).
**Test on its own:** with a new system open, add two components, edit one's ID, remove the other:
the boxes follow, the title keeps `*`, and a duplicate ID or name is refused with a reason.

- [x] T047 [A2] RED: Unit suite. `SoftwareSystemTests.AddComponent_AddsAComponentOwnedByTheSystem`. Fails: no `AddComponent`.
- [x] T048 [A2] RED: Unit suite. `SoftwareSystemTests.AddComponent_RejectsAnIdAnotherComponentHas`. Fails: no `AddComponent`.
- [x] T049 [A2] RED: Unit suite. `SoftwareSystemTests.AddComponent_RejectsANameMatchingAnotherIgnoringCapitalLetters`. Fails: no `AddComponent`.
- [x] T050 [A2] RED: Unit suite. `SoftwareSystemTests.EditComponent_ChangesItsIdNameAndDescription`. Fails: no `EditComponent`.
- [x] T051 [A2] RED: Unit suite. `SoftwareSystemTests.EditComponent_RejectsTheIdOrNameOfAnotherComponent`. Fails: no `EditComponent`.
- [x] T052 [A2] RED: Unit suite. `SoftwareSystemTests.RemoveComponent_RemovesIt`. Fails: no `RemoveComponent`.
- [x] T053 [A2] GREEN: Add `AddComponent`, `EditComponent`, `RemoveComponent` to `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`.
- [x] T054 [A2] REFACTOR: Tidy; run the Core unit suite.
- [x] T055 [A2] RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Editing/Changes/ComponentChangeTests.cs` → `AddComponentChange_WritesTheNewComponentsFile`. Fails: the change doesn't exist.
- [x] T056 [A2] RED: Unit suite. `ComponentChangeTests.EditComponentChange_WhenTheIdChanges_DeletesTheOldFileAndWritesTheNewOne`. Fails: the change doesn't exist.
- [x] T057 [A2] RED: Unit suite. `ComponentChangeTests.RemoveComponentChange_DeletesTheComponentsFile`. Fails: the change doesn't exist.
- [x] T058 [A2] GREEN: Create `src/Core/VizArchitect.Core/Editing/Changes/AddComponentChange.cs`, `EditComponentChange.cs`, `RemoveComponentChange.cs`.
- [x] T059 [A2] REFACTOR: Tidy; run the Core unit suite.
- [x] T060 [A2] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/Map/BoxLayoutTests.cs` → `Layout_GivesEveryBoxAPositionWithNoOverlaps`. Fails: `BoxLayout` doesn't exist.
- [x] T061 [A2] GREEN: Create `src/Apps/VizArchitect.App.Desktop/Map/BoxLayout.cs` using MSAGL (design note D5.5).
- [x] T062 [A2] REFACTOR: Tidy; run the App unit suite.
- [x] T063 [A2] RED: Unit suite. `SystemMapViewModelTests.AddComponent_WhenConfirmed_ShowsANewBoxAndKeepsTheSystemUnsaved`. Fails: no `AddComponentCommand`.
- [x] T064 [A2] RED: Unit suite. `SystemMapViewModelTests.EditComponent_WhenConfirmed_UpdatesTheBox`. Fails: no `EditComponentCommand`.
- [x] T065 [A2] RED: Unit suite. `SystemMapViewModelTests.RemoveComponent_RemovesTheBox`. Fails: no `RemoveComponentCommand`.
- [x] T066 [A2] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentDialogViewModelTests.cs` → `Confirm_WhenARuleBreaks_ShowsTheReasonAndStaysOpen`. Fails: the view model doesn't exist.
- [x] T067 [A2] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/ComponentTests.cs` → `AddComponent_ShowsItsBoxOnTheMap` (asserts `MapCanvas.Boxes` holds it and clicking it selects it). Fails: no canvas.
- [x] T068 [A2] GREEN: Create `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentDialogViewModel.cs`, `Views/ComponentDialog.axaml`, `ViewModels/ComponentBoxViewModel.cs`, and `Map/MapCanvas.cs` (Skia-drawn boxes from `Boxes`, laid out by `BoxLayout`, click to select); add the three component commands to `SystemMapViewModel` and the controls to `Views/SystemMapView.axaml`.
  - _Changed:_ edit and remove act on the selected box (`SystemMapViewModel.SelectedBox`, set by clicking a box on `MapCanvas`). `ComponentDialogViewModel` has `ForAdd` and `ForEdit`. The two rule-checked dialog windows share `Views/RuleCheckedDialog.cs` for OK and Cancel. `Map/LayoutBox.cs` is the input to `BoxLayout`. `MapCanvas.LaidOutBoxes` exposes where each box was drawn, which hit-testing and the UI test use.
- [x] T069 [A2] REFACTOR: Tidy; run the App unit and headless UI suites.

## Phase 5: A3 — Change the system's ID, name or description

**Goal:** the system's details can be edited later; a system ID change carries to every component
(flow `edit-system-details.md`; request 1.3.1, 1.3.2).
**Test on its own:** with a system open, edit its ID and name: the title changes, the `*` shows, and
each component's owner ID follows.

- [x] T070 [A3] RED: Unit suite. `SoftwareSystemTests.EditDetails_ChangesIdNameAndDescription`. Fails: no `EditDetails`.
- [x] T071 [A3] RED: Unit suite. `SoftwareSystemTests.EditDetails_RejectsAnInvalidIdOrBlankName`. Fails: no `EditDetails`.
- [x] T072 [A3] RED: Unit suite. `SoftwareSystemTests.EditDetails_WhenTheIdChanges_UpdatesEveryComponentsSystemId`. Fails: no `EditDetails`.
- [x] T073 [A3] GREEN: Add `EditDetails` to `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`.
- [x] T074 [A3] REFACTOR: Tidy; run the Core unit suite.
- [x] T075 [A3] RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Editing/Changes/EditSystemDetailsChangeTests.cs` → `WhenOnlyNameOrDescriptionChange_WritesOnlyTheSystemFile`. Fails: the change doesn't exist.
- [x] T076 [A3] RED: Unit suite. `EditSystemDetailsChangeTests.WhenTheIdChanges_WritesTheSystemFileAndEveryComponentFile`. Fails: the change doesn't exist.
- [x] T077 [A3] GREEN: Create `src/Core/VizArchitect.Core/Editing/Changes/EditSystemDetailsChange.cs`.
- [x] T078 [A3] REFACTOR: Tidy; run the Core unit suite.
- [x] T079 [A3] RED: Unit suite. `SystemMapViewModelTests.EditSystemDetails_WhenConfirmed_UpdatesTheWindowTitle`. Fails: no `EditSystemDetailsCommand`.
  - _Changed:_ named `EditSystemDetails_WhenConfirmed_ChangesTheSystemAndMarksItUnsaved`; the map's view model can't see the window title, so T080 checks the title.
- [x] T080 [A3] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/SystemDetailsTests.cs` → `EditSystemDetails_UpdatesTheWindowTitle`. Fails: no dialog or command.
- [x] T081 [A3] GREEN: Create `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemDetailsDialogViewModel.cs` and `Views/SystemDetailsDialog.axaml`; add `EditSystemDetailsCommand` to `SystemMapViewModel` and its control to `Views/SystemMapView.axaml`.
- [x] T082 [A3] REFACTOR: Tidy; run the App unit and headless UI suites.
  - _Changed:_ the New system, Edit system and component dialogs had the same fields, so they're now one window, `Views/ItemDetailsDialog.axaml`, over a shared `ViewModels/ItemDetailsDialogViewModel.cs`. Each dialog view model gives its own title. `NewSystemDialog`, `ComponentDialog` and `SystemDetailsDialog` windows are gone.

## Phase 6: A4 — Save

**Goal:** File → Save writes only what the pending changes touch, asking for an empty or new folder
the first time; failures keep the work (flow `save-system.md`; request 6, 1.2, 6.1, 6.3).
**Test on its own:** new system, add components, File → Save into an empty folder: `system.json` and
one `components/<id>.json` per component appear, the `*` goes, Save greys out. A non-empty folder is
refused with a reason.

- [x] T083 [A4] RED: Integration suite. `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` → `CheckFolder_AnEmptyOrMissingFolderIsUsable`. Fails: `JsonSystemFolderStore` doesn't exist.
- [x] T084 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.CheckFolder_AFolderWithFilesIsNotUsable_WithAReason`. Fails: the store doesn't exist.
- [x] T085 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.Save_WritesSystemJsonWithFormatVersionIdNameDescriptionCodeLocationAndLastRefreshed` (indented JSON). Fails: the store doesn't exist.
- [x] T086 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.Save_WritesOneFilePerComponentNamedByItsId_WithItsOwner`. Fails: the store doesn't exist.
- [x] T087 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.Save_DeletesTheFilesItIsToldToDelete`. Fails: the store doesn't exist.
- [x] T088 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.Save_LeavesNoTemporaryFilesBehind`. Fails: the store doesn't exist.
- [x] T089 [A4] RED: Integration suite. `JsonSystemFolderStoreTests.Save_WhenTheFolderCannotBeWritten_ThrowsAndLeavesExistingFilesWhole`. Fails: the store doesn't exist.
- [x] T090 [A4] GREEN: Create `src/Core/VizArchitect.Core/Storage/SafeFileWriter.cs` (temp file, then move), `Storage/SystemFileDocument.cs`, `Storage/ComponentFileDocument.cs` (format version and file names as named constants), and `Storage/JsonSystemFolderStore.cs` (`CheckFolder`, `Save`) (D2).
- [x] T091 [A4] REFACTOR: Tidy; run the integration suite.
- [x] T092 [A4] RED: Unit suite. `OpenSystemTests.Save_SendsTheGatheredFilesToTheStoreAndEmptiesPending`. Fails: no `Save`.
- [x] T093 [A4] RED: Unit suite. `OpenSystemTests.Save_DropsDeletesOfFilesThatAreWrittenAgain` (component ID `a` → `b` → `a`). Fails: no `Save`.
- [x] T094 [A4] RED: Unit suite. `OpenSystemTests.Save_FirstSave_UsesTheGivenFolderFromThenOn`. Fails: no `Save`.
- [x] T095 [A4] RED: Unit suite. `OpenSystemTests.Save_WhenTheStoreFails_KeepsPendingAndRethrows`. Fails: no `Save`.
- [x] T096 [A4] GREEN: Add `Save(folderPath?)` to `src/Core/VizArchitect.Core/Editing/OpenSystem.cs` (D3).
- [x] T097 [A4] REFACTOR: Tidy; run the Core unit suite.
- [x] T098 [A4] RED: Unit suite. `MainWindowViewModelTests.Save_FirstTime_AsksForAFolderChecksItThenSaves_AndTheStarGoes`. Fails: `Save` does nothing.
- [x] T099 [A4] RED: Unit suite. `MainWindowViewModelTests.Save_WhenTheFolderIsNotUsable_ShowsWhyAndAsksAgain`. Fails: `Save` does nothing.
- [x] T100 [A4] RED: Unit suite. `MainWindowViewModelTests.Save_WhenFolderPickingIsCancelled_KeepsTheUnsavedWork`. **Guard test**: passes today because `Save` does nothing; keep it.
- [x] T101 [A4] RED: Unit suite. `MainWindowViewModelTests.Save_WhenTheStoreFails_ShowsTheErrorAndKeepsTheStar`. Fails: no error is shown.
- [x] T102 [A4] RED: Unit suite. `MainWindowViewModelTests.Save_SecondTime_DoesNotAskForAFolder`. Fails: `Save` does nothing.
- [x] T103 [A4] RED: Unit suite. `MainWindowViewModelTests.SaveCommand_CanExecuteOnlyWithUnsavedChanges`. Fails: it can always execute once a system is open.
- [x] T104 [A4] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/SaveTests.cs` → `FileSave_AfterNewSystem_WritesTheFolderClearsTheStarAndGreysOutSave` (scripted folder answer, real store, temp folder). Fails: `Save` does nothing.
- [x] T105 [A4] GREEN: Implement `MainWindowViewModel.Save` (first-save folder loop with `CheckFolder`, error handling) and `SaveCommand.CanExecute`; add `PickFolderToSave` and `ShowError` to `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`; wire `JsonSystemFolderStore` in `App.axaml.cs`. Keep `Startup/UnbuiltStorage.cs` only as the code location settings until A6.
  - _Changed:_ `MainWindowViewModel.SaveOpenSystem()` holds the save routine (A7's guard reuses it). The folder check goes through a new `SystemSessions.CheckFolder`. `FakeSystemFolderStore` queues folder-check answers. The headless UI project now also references `VizArchitect.Core.IntegrationTests` to share `TempFolder`; the headless suite's `architecture.md` says so, and how tests build the window. `JsonSystemFolderStore.Load` throws until A5.
- [x] T106 [A4] REFACTOR: Tidy; run the App unit and headless UI suites.

## Phase 7: A5 — Open a system

**Goal:** File → Open system loads a saved folder, unstarred, showing the last refresh state (flow
`open-system.md`; request 5, 5.4).
**Test on its own:** save a system, restart the app, File → Open system on that folder: the same
components show, no `*`, status "Never refreshed". Opening a folder that isn't a system shows an
error.

- [x] T107 [A5] RED: Integration suite. `JsonSystemFolderStoreTests.Load_AfterSave_RoundTripsTheSystemItsComponentsSharedCodeLocationAndLastRefreshed`. Fails: no `Load`.
- [x] T108 [A5] RED: Integration suite. `JsonSystemFolderStoreTests.Load_AFolderWithoutSystemJson_ThrowsNotASystemFolder`. Fails: no `Load`.
- [x] T109 [A5] RED: Integration suite. `JsonSystemFolderStoreTests.Load_UnreadableJson_ThrowsWithTheFileName`. Fails: no `Load`.
- [x] T110 [A5] GREEN: Add `Load` to `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`.
  - _Changed:_ also added `SoftwareSystem.Restore` (rebuilds a saved system under the same rules) and `Storage/SystemFolderException.cs` (a load problem, with a message for the user naming the file). A component file owned by another system is an error, not skipped.
- [x] T111 [A5] REFACTOR: Tidy; run the integration suite.
- [x] T112 [A5] RED: Unit suite. `SystemSessionsTests.Open_ReturnsTheLoadedSystemWithItsFolderAndNoPendingChanges`. Fails: no `Open`.
- [x] T113 [A5] GREEN: Add `Open` to `src/Core/VizArchitect.Core/Editing/SystemSessions.cs`.
- [x] T114 [A5] REFACTOR: Tidy; run the Core unit suite.
- [x] T115 [A5] RED: Unit suite. `MainWindowViewModelTests.OpenSystem_ShowsTheLoadedSystemWithoutAStar`. Fails: `OpenSystem` does nothing.
- [x] T116 [A5] RED: Unit suite. `MainWindowViewModelTests.OpenSystem_WhenTheFolderIsNotASystem_ShowsTheErrorAndKeepsWhatWasOpen`. Fails: no error is shown.
- [x] T117 [A5] RED: Unit suite. `MainWindowViewModelTests.OpenSystem_WhenPickingIsCancelled_ChangesNothing`. **Guard test**: passes today; keep it.
- [x] T118 [A5] RED: Unit suite. `SystemMapViewModelTests.StatusText_ShowsTheLastRefreshedTimeWhenThereIsOne`. Fails: it always says "Never refreshed".
- [x] T119 [A5] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/OpenTests.cs` → `FileOpenSystem_ShowsTheComponentsFromTheFolder` (folder written by the real store in a temp folder). Fails: `OpenSystem` does nothing.
- [x] T120 [A5] GREEN: Implement `MainWindowViewModel.OpenSystem`; finish `SystemMapViewModel.StatusText`; add `PickFolderToOpen` to `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`.
  - _Changed:_ `PickFolderToOpen` already existed from T045. `FakeSystemFolderStore` gained `LoadFailure`. The status reads "Last refreshed {time}" in local time (`MapText.LastRefreshedFormat`).
- [x] T121 [A5] REFACTOR: Tidy; run the App unit and headless UI suites.

## Phase 8: A6 — Set the code location

**Goal:** the code location can be kept on this machine (right away, keyed by folder path) or shared
in `system.json` (relative, at Save), with the user picking which is used (flow
`set-code-location.md`; request 2, 2.4 to 2.6.1; D4).
**Test on its own:** set a machine code location on a saved system: no `*`, and it's back after
reopening. Set a shared one: `*` appears, and after Save `system.json` holds a relative path.

- [x] T122 [A6] RED: Integration suite. `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonCodeLocationSettingsTests.cs` → `SetPath_ThenGet_ReturnsThePathForThatFolder`. Fails: `JsonCodeLocationSettings` doesn't exist.
- [x] T123 [A6] RED: Integration suite. `JsonCodeLocationSettingsTests.SetPickedSource_ThenGet_ReturnsThePick`. Fails: the class doesn't exist.
- [x] T124 [A6] RED: Integration suite. `JsonCodeLocationSettingsTests.Get_KeepsTwoSystemFoldersApart_AndReturnsNothingForAnUnknownOne`. Fails: the class doesn't exist.
- [x] T125 [A6] GREEN: Create `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs` (settings file path given in its constructor; the app passes `<app-data>/VizArchitect/code-locations.json`).
- [x] T126 [A6] REFACTOR: Tidy; run the integration suite.
- [x] T127 [A6] RED: Unit suite. `SoftwareSystemTests.SetSharedCodeLocation_StoresTheRelativePath`. Fails: no `SetSharedCodeLocation`.
- [x] T128 [A6] RED: Unit suite. `tests/Core/VizArchitect.Core.Tests/Editing/Changes/SetSharedCodeLocationChangeTests.cs` → `WritesOnlyTheSystemFile`. Fails: the change doesn't exist.
- [x] T129 [A6] GREEN: Add `SetSharedCodeLocation` to `SoftwareSystem.cs`; create `src/Core/VizArchitect.Core/Editing/Changes/SetSharedCodeLocationChange.cs`.
- [x] T130 [A6] REFACTOR: Tidy; run the Core unit suite.
- [x] T131 [A6] RED: Unit suite. `OpenSystemTests.SetMachineCodeLocation_OnASavedSystem_StoresItRightAwayByFolderAndStaysSaved`. Fails: no `SetMachineCodeLocation`.
- [x] T132 [A6] RED: Unit suite. `OpenSystemTests.SetMachineCodeLocation_OnANeverSavedSystem_IsStoredAtTheFirstSaveByTheNewFolder`. Fails: no `SetMachineCodeLocation`.
- [x] T133 [A6] RED: Unit suite. `OpenSystemTests.SetSharedCodeLocation_StoresItRelativeToTheFolderAndMarksUnsaved`. Fails: no `SetSharedCodeLocation` on `OpenSystem`.
- [x] T134 [A6] RED: Unit suite. `OpenSystemTests.SetSharedCodeLocation_OnANeverSavedSystem_IsRefused`. Fails: no `SetSharedCodeLocation` on `OpenSystem`.
- [x] T135 [A6] RED: Unit suite. `OpenSystemTests.PickCodeLocationSource_StoresThePickRightAway`. Fails: no `PickCodeLocationSource`.
- [x] T136 [A6] RED: Unit suite. `OpenSystemTests.CodeLocation_UsesThePickedSource_OrWhicheverExists_ResolvingSharedAgainstTheFolder` (theory). Fails: no `CodeLocation`.
- [x] T137 [A6] RED: Unit suite. `SystemSessionsTests.Open_LoadsThisMachinesCodeLocationForTheFolder`. Fails: `Open` doesn't read settings.
- [x] T138 [A6] GREEN: Add `CodeLocation`, `SetMachineCodeLocation`, `SetSharedCodeLocation` and `PickCodeLocationSource` to `src/Core/VizArchitect.Core/Editing/OpenSystem.cs` (setting either one makes it the picked one; a held machine path is stored at the first save); read settings in `SystemSessions.Open`.
  - _Changed:_ `OpenSystem` takes this machine's settings as an optional last constructor argument. With both code locations set and nothing picked, this machine's path is used first.
- [x] T139 [A6] REFACTOR: Tidy; run the Core unit suite.
- [x] T140 [A6] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLocationDialogViewModelTests.cs` → `ForANeverSavedSystem_OffersOnlyKeepOnThisMachine`. Fails: the view model doesn't exist.
- [x] T141 [A6] RED: Unit suite. `SystemMapViewModelTests.SetCodeLocation_KeptOnThisMachine_DoesNotMarkUnsaved`. Fails: no `SetCodeLocationCommand`.
- [x] T142 [A6] RED: Unit suite. `SystemMapViewModelTests.SetCodeLocation_KeptShared_MarksUnsaved`. Fails: no `SetCodeLocationCommand`.
- [x] T143 [A6] RED: Unit suite. `SystemMapViewModelTests.SetCodeLocation_SwitchingWhichIsUsed_ChangesTheCodeLocationShown`. Fails: no `SetCodeLocationCommand`.
- [x] T144 [A6] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/CodeLocationTests.cs` → `SetCodeLocationOnThisMachine_LeavesTheTitleUnstarred`. Fails: no dialog or command.
- [x] T145 [A6] GREEN: Create `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLocationDialogViewModel.cs` and `Views/CodeLocationDialog.axaml`; add `SetCodeLocationCommand` to `SystemMapViewModel` and its control to `Views/SystemMapView.axaml`; add `PickCodeFolder` to `AvaloniaDialogService.cs`; wire `JsonCodeLocationSettings` with the OS app-data folder in `App.axaml.cs`. Delete `Startup/UnbuiltStorage.cs`.
  - _Changed:_ the dialog only collects choices (new path, keep on machine or shared, which to use); `SystemMapViewModel.SetCodeLocation` applies them after OK, since they write the machine settings file. An empty path with both code locations set only switches which is used. The status bar also shows the code location in use (`CodeLocationText`). `OpenSystem` exposes `MachineCodeLocation` and the shared `SaveBeforeSharingReason`.
- [x] T146 [A6] REFACTOR: Tidy; run the App unit and headless UI suites.
  - _Changed:_ the open and save UI tests (T119, T104) sometimes checked before the real file I/O had finished; they now await the menu item's own command. The headless suite's `architecture.md` says to do this whenever an action touches real files.

## Phase 9: A7 — Leave with unsaved work

**Goal:** closing the app, File → Open system and File → New system ask save / discard / cancel when
there's unsaved work (flow `leave-with-unsaved-work.md`; request 6.2, 6.2.1).
**Test on its own:** with unsaved work, close the window: the prompt appears; Cancel keeps the window,
Discard closes it, Save closes it only if the save works.

- [x] T147 [A7] RED: Unit suite. `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/UnsavedWorkGuardTests.cs` → `ConfirmLeave_WithNoSystemOrNothingPending_GoesAheadWithoutAsking`. Fails: `UnsavedWorkGuard` doesn't exist.
- [x] T148 [A7] RED: Unit suite. `UnsavedWorkGuardTests.ConfirmLeave_Discard_GoesAhead`. Fails: the guard doesn't exist.
- [x] T149 [A7] RED: Unit suite. `UnsavedWorkGuardTests.ConfirmLeave_Cancel_Stays`. Fails: the guard doesn't exist.
- [x] T150 [A7] RED: Unit suite. `UnsavedWorkGuardTests.ConfirmLeave_Save_GoesAheadOnlyIfTheSaveFinishes` (theory: saved / failed / folder picking cancelled). Fails: the guard doesn't exist.
- [x] T151 [A7] GREEN: Create `src/Apps/VizArchitect.App.Desktop/ViewModels/UnsavedWorkGuard.cs` (uses `IDialogService.AskUnsaved` and the same save routine as `MainWindowViewModel.Save`).
- [x] T152 [A7] REFACTOR: Tidy; run the App unit suite.
- [x] T153 [A7] RED: Unit suite. `MainWindowViewModelTests.NewSystem_WithUnsavedWork_Cancel_KeepsTheCurrentSystem`. Fails: `NewSystem` doesn't ask.
- [x] T154 [A7] RED: Unit suite. `MainWindowViewModelTests.OpenSystem_WithUnsavedWork_Cancel_KeepsTheCurrentSystem`. Fails: `OpenSystem` doesn't ask.
- [x] T155 [A7] RED: Unit suite. `MainWindowViewModelTests.ConfirmClose_WithUnsavedWork_Cancel_ReturnsFalse`. Fails: no `ConfirmClose`.
- [x] T156 [A7] RED: Unit suite. `MainWindowViewModelTests.Exit_WithUnsavedWork_AsksBeforeClosing`. Fails: `ExitCommand` closes without asking.
- [x] T157 [A7] RED: Headless UI suite. `tests/Apps/VizArchitect.App.Desktop.UiTests/LeaveTests.cs` → `ClosingWithUnsavedWork_AsksAndCancelKeepsTheWindowOpen`. Fails: the window closes without asking.
- [x] T158 [A7] GREEN: Call the guard from `MainWindowViewModel.NewSystem`, `OpenSystem` and new `ConfirmClose`; `ExitCommand` closes through it; cancel `Closing` in `Views/MainWindow.axaml.cs` and close again when the guard goes ahead; add `AskUnsaved` and `Views/UnsavedChangesDialog.axaml` to `AvaloniaDialogService.cs`.
  - _Changed:_ `AskUnsaved` and its dialog already existed from T045. The guard is given `MainWindowViewModel.SaveOpenSystem` as its save routine. Switching systems unhooks the main window from the old one, so nothing keeps it in memory.
- [x] T159 [A7] REFACTOR: Tidy; run the App unit and headless UI suites.

## Phase 10: Polish

- [x] T160 Run `dotnet test VizArchitect.sln`; every suite passes.
- [x] T161 Start the app on this machine with the `run` skill and walk A1 to A7 by hand, including a real OS folder picker, which the tests script.
  - _Changed:_ only partly possible here: the app was built and started on this machine (Linux, Wayland) and ran without errors until stopped after 8 seconds. Clicking through A1 to A7 and using a real OS folder picker needs a person, so it's handed to the user in the report.
- [x] T162 [P] Search `src/` for print statements, `TODO:`, unused usings and dead code; remove any (`docs/conventions/code-style.md`, Code Hygiene).
  - _Changed:_ removed the unused `ComponentBoxViewModel.Description`.
- [x] T163 [P] Run `/mich-docs-init-module-architecture "VizArchitect.Core" src/Core/VizArchitect.Core` (`architecture/doc-changes.md`).
- [x] T164 [P] Run `/mich-docs-init-component-architecture "VizArchitect.App.Desktop" src/Apps/VizArchitect.App.Desktop` (`architecture/doc-changes.md`).
- [x] T165 [P] Run `/mich-docs-init-domain-concept` for each request domain change: `"System" Map`, `"Component" Map`, `"Actual State" Map`, `"System Folder" Storage`, `"Code Location" Storage` (request **Domain changes**).
- [x] T166 Point design notes D3 and D4 in `docs/product/design-notes.md` at the new component and module docs (`architecture/doc-changes.md`).
- [x] T167 RED: Integration suite. `JsonSystemFolderStoreTests.Load_ANewerFormatVersion_ThrowsSystemFolderException`. Fails: `Load` never reads `formatVersion`. _(Added: found while documenting Core in T163.)_
- [x] T168 GREEN: In `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, refuse a `system.json` whose `formatVersion` is newer than `FormatVersion`, with a message for the user.
- [x] T169 RED: Integration suite. `JsonCodeLocationSettingsTests.Get_AnUnreadableSettingsFile_ThrowsIOExceptionNamingTheFile`. Fails: a raw `JsonException` escapes, which nothing catches. _(Added: found in T164.)_
- [x] T170 GREEN: In `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs`, turn an unreadable settings file into an `IOException` whose message names the file.
- [x] T171 RED: Unit suite. `MainWindowViewModelTests.OpenSystem_WhenTheFolderCannotBeRead_ShowsTheErrorAndKeepsWhatWasOpen` (store throws `IOException`). Fails: `OpenSystem` only catches `SystemFolderException`, so the error escapes. _(Added: found in T164.)_
- [x] T172 GREEN: `MainWindowViewModel.OpenSystem` also shows `IOException` and `UnauthorizedAccessException` as errors.
- [x] T173 REFACTOR: Move `ItemRef` from `Editing/` to `Storage/` (Storage no longer depends on Editing); move `WindowText`, `MapText` and `DialogText` from `Views/` to a new `Text/` folder and namespace (view models no longer depend on views); use `OpenSystem.SaveBeforeSharingReason` for the code location dialog's hint instead of a second wording. Update `docs/architecture/modules/VizArchitect.Core.md` and `docs/architecture/components/vizarchitect-app-desktop/` for the moves, and drop the resolved items from that component's `open-questions.md`. Run every suite. _(Added: found in T163 and T164.)_
- [x] T174 [A2] RED: Unit suite. `SystemMapViewModelTests.RemoveComponent_AsksFirstNamingItAndWhatItOwns` (update `RemoveComponent_RemovesTheBox` to answer yes). Fails: remove doesn't ask. _(Added: request OQ15.)_
- [x] T175 [A2] RED: Unit suite. `SystemMapViewModelTests.RemoveComponent_WhenCancelled_KeepsTheBox`. Fails: remove doesn't ask, so the box goes. _(Added: request OQ15.)_
- [x] T176 [A2] RED: Headless UI suite. `ComponentTests.RemoveComponent_AsksThenRemovesTheBox`. Fails: remove doesn't ask. _(Added: request OQ15.)_
- [x] T177 [A2] GREEN: Add `Confirm(title, question, confirmText)` to `Dialogs/IDialogService.cs`, the scripted fake and `AvaloniaDialogService` (new `Views/ConfirmDialog.axaml`); `SystemMapViewModel.RemoveComponent` asks first, with text from `Text/DialogText.cs`.
- [x] T178 REFACTOR: Move the code location dialog's inline "Choose where the system's code is." into `Text/DialogText.cs`. _(Added: open question in the component docs.)_
- [x] T179 Update `docs/architecture/components/vizarchitect-app-desktop/open-questions.md`: drop the two resolved items, and mark packaging and CI as a separate request for later.
- [x] T180 Run `dotnet test VizArchitect.sln`; every suite passes.

## Dependencies

```mermaid
flowchart LR
  S[Setup] --> F[Foundational] --> A1[A1 New system]
  A1 --> A2[A2 Components]
  A1 --> A3[A3 System details]
  A1 --> A4[A4 Save]
  A2 --> A4
  A4 --> A5[A5 Open]
  A4 --> A7[A7 Leave with unsaved work]
  A5 --> A6[A6 Code location]
  A2 & A3 & A5 & A6 & A7 --> P[Polish]
```

- A2 before A4: save tests write component files.
- A3 can run alongside A2 once A1 is done.
- A6 after A5: the machine code location is keyed by folder path and loaded when opening.
- A7 after A4: its Save choice reuses the save routine.

## Parallel examples

| Action | Can run together |
|---|---|
| Setup | T010, T011, T012 (suite docs) |
| Foundational | T013, T014 (test helpers); the fakes task alongside the `OpenSystem` REDs |
| A1 | The Core REDs and the view-model REDs touch different projects |
| A2 | The `SoftwareSystem` REDs and the `BoxLayout` RED/GREEN |
| A2 and A3 | Whole phases, once A1 is done (both edit `SoftwareSystem.cs` and `SystemMapViewModel.cs`, so merge with care) |
| A4 | The integration REDs and the `OpenSystem.Save` REDs |
| A5 | The integration REDs and the `SystemSessions.Open` RED |
| A6 | The settings integration REDs and the `SoftwareSystem`/change REDs |
| A7 | The guard REDs and the headless UI RED |
| Polish | The search, the three doc tasks |

## Implementation strategy

1. **Smallest useful increment:** Setup, Foundational, A1, A2. The app starts, makes a new system,
   and shows components as boxes. Nothing is saved yet, but the whole stack (Core, view models,
   canvas, the three suites) is proven.
2. **Then A4 and A5:** work survives a restart. This is the first build worth handing to someone.
3. **Then A3, A6 and A7:** edit system details, code location, and the unsaved-work prompt. A7 is
   last because it guards actions that must already work.
4. Run the full suite at the end of every phase, not just in Polish.

## Summary

| Phase | Tasks |
|---|---|
| Setup | 12 |
| Foundational | 23 |
| A1 Start a new system | 11 |
| A2 Components | 23 |
| A3 System details | 13 |
| A4 Save | 24 |
| A5 Open | 15 |
| A6 Code location | 25 |
| A7 Leave with unsaved work | 13 |
| Polish | 21 |
| **Total** | **180** |

Guard tests (pass as soon as they're written; kept on purpose): T042, T100, T117.

## Completion checks

Rerun on 2026-11-24, against the list as it now stands (T167 to T180 added; T174 to T180 come
from request OQ15 and the component's open questions).

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question. T167 to
  T173 trace to the design's error handling (request OQ11: problems are shown, work is kept) and to
  findings from documenting the built code (T163, T164).
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it. T167 to T172 are RED/GREEN pairs; T173 refactors
  after them.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite. The suites' When to use sections now exist (T010 to T012). T167 and
  T169 change file-reading code (integration); T171 changes a view model (unit); no menu, dialog,
  title or map behavior changed, so no headless UI test is needed. T174 to T177 add a confirmation dialog to an
  action, so they have unit tests (view model) and a headless UI test (T176).

**Fixed while checking:**

- C2: `ItemRef`, `FolderCheck` and `MachineCodeLocation` had no task; added to the ports task.
- C4: the "cancelled" tests in A1, A4 and A5 pass before their GREEN tasks; marked as guard tests.
- C5: the headless UI suite needs the scripted dialog service too; the UI test project now reuses
  it from the App unit test project (T007, T014).

