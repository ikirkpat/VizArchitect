# Tasks: request 011, Open in Editor

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(decisions D1 Core machine settings, D2 on every box, D3 launcher interface).

**Test commands**
- Focused: `dotnet test <test project> --filter "FullyQualifiedName~<TestClass>.<TestName>"`, for example
  `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~CodeSpotFinderTests"`
- Full suite: `dotnet test VizArchitect.sln`

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Suites** (from each suite's **When to use**):
- **Unit**: new or changed logic in one class of Core or Domain.Common (`tests/Core/VizArchitect.Core.Tests`), a desktop view model (`tests/Apps/VizArchitect.App.Desktop.Tests`), or a CLI command or output mapping (`tests/Apps/VizArchitect.App.Cli.Tests`).
- **Integration**: Core code that reads or writes files (`Storage/`, `Settings/`, in `tests/Core/VizArchitect.Core.IntegrationTests`), and language adapter code that reads real code (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`).
- **Headless UI**: each user action that adds or changes a menu item, a dialog or what the map shows (`tests/Apps/VizArchitect.App.Desktop.UiTests`), one test per action.

**Actions** (from the flows):

| ID | Action | Flow |
|---|---|---|
| A1 | Note where code is written | [note-where-code-is-written.md](architecture/core/flows/note-where-code-is-written.md) |
| A2 | Work out each box's place | [work-out-box-spots.md](architecture/core/flows/work-out-box-spots.md) |
| A3 | Tell an agent where code is | [tell-agent-where-code-is.md](architecture/cli/flows/tell-agent-where-code-is.md) |
| A4 | Pick a code editor | [pick-code-editor.md](architecture/desktop/flows/pick-code-editor.md) |
| A5 | Open in Editor (command, Ctrl+G, hint) | [open-in-editor.md](architecture/desktop/flows/open-in-editor.md) |
| A6 | Offer Open in Editor on the right-click menu | [offer-open-in-editor.md](architecture/desktop/flows/offer-open-in-editor.md) |

---

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` on this branch (on top of `main`, request 009 merged) and confirm the suite is green before any change, so later failures are ours.

## Phase 2: Foundational

None. Each shared piece lands in the first action that needs it: A1 gives nodes a place, which A2 needs; A2 gives boxes a `Spot`, which A3, A5 and A6 need; A4 gives `IMachineSettings` and `CodeEditorPicker`, which A5 needs.

---

## Phase 3: A1, note where code is written

**Goal:** generating a build unit notes each type's and member's file (a path inside the code location) and line, and the system folder keeps them.
**Test on its own:** generate the sample projects through the adapter and Core with fakes; save and load a code file with places; no app needed.

- [x] T002 [A1] Add the port record `src/Core/VizArchitect.CodePort/CodeSpotInfo.cs` (`sealed record CodeSpotInfo(string FilePath, int Line)`, each `<param>` documented: full path, 1-based line of the name) and the defaulted last parameter `CodeSpotInfo? Spot = null` on `src/Core/VizArchitect.CodePort/CodeNodeInfo.cs`. Contract only; build the solution.
- [x] T003 [P] [A1] RED (Integration): `CSharpCodeAdapterTests.Read_TypesAndMembers_GivesEachTypeAndMemberItsFileAndLine` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs`, reading `TestProjects/TypesAndMembers`: a named type's `Spot.FilePath` is its `.cs` file's full path and `Spot.Line` is the line of its name; same for a method. Fails today: `SymbolReader` never sets `Spot`.
- [x] T004 [P] [A1] RED (Integration): `CSharpCodeAdapterTests.Read_PartialType_GivesTheTypeItsFirstFileAndEachMemberItsOwnFile` reading `TestProjects/PartialTypes`: the type's spot is the first file by path order (the same file as its `FolderParent`), and a member declared in the second file has that second file. Fails today: no spots.
- [x] T005 [P] [A1] RED (Integration), **guard test**: `CSharpCodeAdapterTests.Read_NamespacesFoldersAndFiles_HaveNoSpot`. Passes today (no node has a spot); guards that only types and members get one.
- [x] T006 [A1] GREEN: in `src/Adapters/VizArchitect.CodePort.Net/SymbolReader.cs`, give each type node the `Spot` of its first in-source location by path order (reuse the ordering in `FolderParentOf`) and each member node its own first in-source location; line = `GetLineSpan().StartLinePosition.Line + 1`. Package nodes (`TargetResolver`) stay without a spot.
- [x] T007 [A1] REFACTOR: share the "first location by path order" lookup between `FolderParentOf` and the spot code in `SymbolReader.cs`; re-run the adapter integration tests.
- [x] T008 [A1] Add `src/Core/VizArchitect.Core/Systems/CodeSpot.cs` (`sealed record CodeSpot(CodePath File, int Line)`, documented) and a `CodeSpot? Spot` constructor parameter and property on `src/Core/VizArchitect.Core/Systems/CodeNode.cs` (passed as null by every current caller: `ReadMapping.NodeOf`, `RunPackages`, `CodeFiles`). No behavior yet; build and run `dotnet test tests/Core/VizArchitect.Core.Tests`.
- [x] T009 [P] [A1] RED (Unit): `CodeGenerationTests.Run_KeepsEachNodesSpotAsAPathInsideTheCodeLocation` in `tests/Core/VizArchitect.Core.Tests/Generating/CodeGenerationTests.cs`: `FakeCodeAdapter` returns a type whose `Spot.FilePath` is `<code location>/src/App/Order.cs`, line 12; the generated node's `Spot` is `CodePath` `src/App/Order.cs`, line 12. Fails today: `ReadMapping.NodeOf` passes null.
- [x] T010 [P] [A1] RED (Unit): `CodeGenerationTests.Run_WhenANodesFileIsOutsideTheCodeLocation_KeepsNoSpot`. Fails today because T009's mapping doesn't exist yet; it must stay passing once it does.
  - *Changed:* it's a **guard test**: with no mapping every spot is null, so it passed before T011 and still passes after.
- [x] T011 [A1] GREEN: make `src/Core/VizArchitect.Core/Generating/ReadMapping.cs` take the code location (from `GenerationRun`, which already uses `openSystem.CodeLocation`) and turn `CodeSpotInfo` into `CodeSpot` with `CodePath.Parse` of the path relative to it, or null when it's outside; `NodeOf` stops being static if it needs the location.
- [x] T012 [A1] REFACTOR: reuse `GenerationRun`'s existing "inside the code location" check (`IsInsideCodeLocation`) rather than a second copy; re-run `CodeGenerationTests`.
  - *Changed:* the check moved into a new shared helper, `src/Core/VizArchitect.Core/Generating/CodeLocationPaths.cs` (`Inside(codeLocation, fullPath)`), used by both `GenerationRun.OwnerOfProject` and `ReadMapping`.
- [x] T013 [P] [A1] RED (Integration): `JsonSystemFolderStoreTests.SaveThenLoad_KeepsEachCodeNodesFileAndLine` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs`. Fails today: `CodeNodeFileDocument` has no `file` / `line`.
- [x] T014 [P] [A1] RED (Integration), **guard test**: `JsonSystemFolderStoreTests.Load_CodeFileWrittenWithoutFileAndLine_LoadsNodesWithNoSpot` (a hand-written format-5 `code/*.json` without the fields). Passes today; guards that older folders still open.
  - *Changed:* the test saves a code file, then removes `file` and `line` from its JSON, rather than writing the whole file by hand.
- [x] T015 [A1] GREEN: add `string? File` and `int? Line` to `src/Core/VizArchitect.Core/Storage/CodeNodeFileDocument.cs` and map them both ways in `src/Core/VizArchitect.Core/Storage/CodeFiles.cs` (a spot only when both are present); nulls left out of the JSON. `FormatVersion` stays 5.
  - *Changed:* nulls are written as `null`, like every other optional field in the system folder's files (the store doesn't leave nulls out), so the format stays consistent. A bad saved path becomes a `SystemFolderException` naming the file.
- [x] T016 [A1] REFACTOR: tidy `CodeFiles` mapping; run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`.

## Phase 4: A2, work out each box's place

**Goal:** every box of every code map carries a `Spot`: full path, path inside the code location, line, or a problem; null when there's nothing to open.
**Test on its own:** `CodeSpotFinder` with `FakeDiskProbe` and a system built in memory; `OpenSystemApi.CodeMapFor` with Core fakes; `FileSystemDiskProbe` against a temp folder.

- [x] T017 [A2] Contract: add `src/Core/VizArchitect.Core.Api/CodeSpotDto.cs` (`sealed record CodeSpotDto(string? FilePath, CodePath? Path, int? Line, string? Problem)`, documented) and the defaulted last parameter `CodeSpotDto? Spot = null` on `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs`; add the port `src/Core/VizArchitect.Core/Storage/IDiskProbe.cs` (`bool IsFile(string path)`, `bool IsFolder(string path)`) and `tests/Core/VizArchitect.Core.Tests/Fakes/FakeDiskProbe.cs` (files and folders given by full path). Build.
- [x] T018 [P] [A2] RED (Unit): in a new `tests/Core/VizArchitect.Core.Tests/CodeSpots/CodeSpotFinderTests.cs`: `WithSpots_ComponentPackageNamespaceAndFolderBoxes_GetNoSpot`. Fails today: `CodeSpotFinder` doesn't exist.
- [x] T019 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_BuildUnitWhoseCodePathIsAFile_GivesItsFullPathAndNoLine`. Fails today: no finder.
- [x] T020 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_BuildUnitWithNoCodePathOrAFolderCodePath_GetsNoSpot`. Fails today: no finder.
- [x] T021 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_BuildUnitWhoseCodePathIsMissing_GivesCodeNotFound` (offered, since a missing path can't be told from a folder). Fails today: no finder.
- [x] T022 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_CodeFile_GivesItsPathFromItsFoldersUnderTheProjectFolderAndNoLine` (project file `src/App/App.csproj`, folders `Orders/Domain`, file `Order.cs` → `src/App/Orders/Domain/Order.cs`). Fails today: no finder.
- [x] T023 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_TypeAndMemberWithNotedPlaces_GiveFullPathPathAndLine`. Fails today: no finder.
- [x] T024 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_TypeWithNoNotedPlace_GivesRefreshNeeded`. Fails today: no finder.
- [x] T025 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_WhenThisMachineHasNoCodeLocation_GivesNoCodeLocationSetOnOfferedBoxes`. Fails today: no finder.
- [x] T026 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_WhenAFileIsMissing_GivesCodeNotFound`. Fails today: no finder.
- [x] T027 [P] [A2] RED (Unit): `CodeSpotFinderTests.WithSpots_BoxesInsideExpandedAndContextBoxes_GetSpotsToo` (children, other owned build units' nodes). Fails today: no finder.
- [x] T028 [A2] GREEN: add `src/Core/VizArchitect.Core/CodeSpots/CodeSpotFinder.cs` (`WithSpots(CodeMapDto)` over the system, its code location and `IDiskProbe`), with `NoCodeLocationProblem`, `CodeNotFoundProblem` and `RefreshNeededProblem` as documented constants written for the user, following the table in [core/class-diagram.md](architecture/core/class-diagram.md).
  - *Changed:* "code not found" is `CodeNotFoundProblemFormat` (it names the missing path). The finder builds its own `CodeIndex`; `OpenSystemApi` keeps one finder until the next `Changed`, as it does its index. The RED tests T018–T027 failed by not compiling (no `CodeSpotFinder`), the expected reason.
- [x] T029 [A2] REFACTOR: split `CodeSpotFinder` into one small method per box kind; no long functions; re-run `CodeSpotFinderTests`.
- [x] T030 [P] [A2] RED (Unit): `OpenSystemApiTests.CodeMapFor_GivesEveryBoxItsSpot` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`. Fails today: `CodeMapFor` returns boxes with no spot.
- [x] T031 [P] [A2] RED (Unit): `ServiceCollectionExtensionsTests.AddVizArchitectCore_RegistersTheDiskProbe` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/ServiceCollectionExtensionsTests.cs`. Fails today: nothing registers `IDiskProbe`.
- [x] T032 [P] [A2] RED (Integration): new `tests/Core/VizArchitect.Core.IntegrationTests/Storage/FileSystemDiskProbeTests.cs`: `IsFile_FileInATempFolder_IsTrue`, `IsFolder_FolderInATempFolder_IsTrue`, `IsFile_MissingPath_IsFalse` (each in its own `TempFolder`). Fail today: no `FileSystemDiskProbe`.
- [x] T033 [A2] GREEN: add `src/Core/VizArchitect.Core/Storage/FileSystemDiskProbe.cs`; register it in `src/Core/VizArchitect.Core/ApiAdapters/ServiceCollectionExtensions.cs`; pass `IDiskProbe` into `OpenSystemApi` (through `SystemSessionsApi`) and have `OpenSystemApi.CodeMapFor` run `CodeSpotFinder.WithSpots` on `CodeMapBuilder`'s result. `CodeMapBuilder` doesn't change. Update the Core tests' construction helpers (`CorePorts` or wherever `OpenSystemApi` is built) to pass `FakeDiskProbe`.
  - *Changed:* `IDiskProbe` is a constructor parameter of `OpenSystemApi` and `SystemSessionsApi` (DI passes the registered one), not part of `CorePorts`; the tests that build them pass `new FakeDiskProbe()`.
- [x] T034 [A2] REFACTOR: tidy the constructor wiring; run `dotnet test tests/Core/VizArchitect.Core.Tests` and `tests/Core/VizArchitect.Core.IntegrationTests`.

## Phase 5: A3, tell an agent where code is

**Goal:** `map show` prints `code: { file, path, line | problem }` on each box that has something to open.
**Test on its own:** CLI tests against `FakeOpenSystem` with scripted boxes that carry a `Spot`.

- [x] T035 [P] [A3] RED (Unit): `MapCommandsTests.MapShow_BoxWithASpot_PrintsCodeWithFilePathAndLine` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/MapCommandsTests.cs` (script a box with `Spot` through `FakeOpenSystem.ScriptCodeMap`). Fails today: `BoxOutput` has no `code`.
- [x] T036 [P] [A3] RED (Unit): `MapCommandsTests.MapShow_BoxWithAProblem_PrintsOnlyTheProblem`. Fails today: no `code`.
- [x] T037 [P] [A3] RED (Unit), **guard test**: `MapCommandsTests.MapShow_BoxWithNoSpot_LeavesCodeOut`. Passes today; guards nulls left out.
- [x] T038 [P] [A3] RED (Unit): `DescribeCommandTests.Describe_MapShowResultFields_IncludeEachBoxsCode` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/DescribeCommandTests.cs`: `map show`'s described fields include `boxes.code`, `boxes.code.file`, `boxes.code.path`, `boxes.code.line` and `boxes.code.problem`, each with a meaning. Fails today: `ResultFields.Map` doesn't list them.
  - *Changed:* request 010 (now on `main`) made `describe` list each command's result fields from `ResultFields`, so the test targets those fields instead of a result shape text.
- [x] T039 [A3] GREEN: add `src/Apps/VizArchitect.App.Cli/Output/CodeOutput.cs` (`sealed record CodeOutput(string? File, string? Path, int? Line, string? Problem)`, documented); add `CodeOutput? Code` to `src/Apps/VizArchitect.App.Cli/Output/BoxOutput.cs`; map it in `OutputMapper.BoxOf` (`src/Apps/VizArchitect.App.Cli/Output/OutputMapper.cs`); add the five `boxes.code…` entries to `ResultFields.Map` (`src/Apps/VizArchitect.App.Cli/Commands/ResultFields.cs`) with their meanings as constants in `src/Apps/VizArchitect.App.Cli/Text/CliText.cs`; update `map show`'s result shape text in `CliText` if it lists box fields. `Describe_ResultFieldsAreFieldsOfTheResultShape` must still pass.
  - *Changed:* adds `ResultFields` and its `CliText` meanings, from request 010.
- [x] T040 [A3] REFACTOR: tidy `OutputMapper`; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.

## Phase 6: A4, pick a code editor

**Goal:** Edit → Code Editor… lets the architect pick VS Code, Rider, Visual Studio or Other… (a command containing `{file}`), kept per machine through Core (D1).
**Test on its own:** settings file integration tests, `MachineSettingsApi` and the dialog / picker view models with fakes, one headless UI test of the menu and dialog.

- [x] T041 [A4] Contract: add `src/Core/VizArchitect.Core.Api/IMachineSettings.cs` (`CodeEditor()`, `SetCodeEditor(CodeEditorDto)`, `HasShownEditorHint()`, `MarkEditorHintShown()`, exceptions in `<exception>` tags) and `src/Core/VizArchitect.Core.Api/CodeEditorDto.cs` (`sealed record CodeEditorDto(string EditorId, string? Command)`); add the port `src/Core/VizArchitect.Core/Settings/ICodeEditorSettings.cs` and `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeEditorSettings.cs`; add `tests/Apps/VizArchitect.App.Fakes/FakeMachineSettings.cs` (in memory; can fail the next write with an `IOException`). Build.
  - *Changed:* `ICodeEditorSettings` uses its own `CodeEditorChoice` record (`Settings/CodeEditorChoice.cs`), so Settings doesn't depend on Core.Api, as `ICodeLocationSettings` uses `MachineCodeLocation`.
- [x] T042 [P] [A4] RED (Integration): new `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonCodeEditorSettingsTests.cs`: `SetCodeEditor_ThenRead_GivesItBack`, `Read_WhenThereIsNoFile_GivesNoEditorAndHintNotShown`, `MarkHintShown_ThenRead_IsShown`, `Read_WhenTheFileIsNotJson_ThrowsIOExceptionNamingTheFile`. Fail today: no `JsonCodeEditorSettings`.
- [x] T043 [A4] GREEN: add `src/Core/VizArchitect.Core/Settings/JsonCodeEditorSettings.cs` (its own `code-editor.json`, written through `SafeFileWriter`, `JsonSerializerDefaults.Web`, indented), following `JsonCodeLocationSettings`.
- [x] T044 [A4] REFACTOR: share the JSON options / unreadable-file handling with `JsonCodeLocationSettings` if it repeats; run the `Settings/` integration tests.
  - *Changed:* nothing shared: the code location file needs an enum converter and this one doesn't, so sharing the options wouldn't simplify anything.
- [x] T045 [P] [A4] RED (Unit): new `tests/Core/VizArchitect.Core.Tests/ApiAdapters/MachineSettingsApiTests.cs`: `SetCodeEditor_SendsTheEditorToTheSettings`, `CodeEditor_GivesTheSettingsPick`, `MarkEditorHintShown_SendsItToTheSettings`. Fail today: no `MachineSettingsApi`.
- [x] T046 [P] [A4] RED (Unit): `VizArchitectCoreOptionsTests.DefaultCodeEditorSettingsFilePath_IsCodeEditorJsonNextToTheCodeLocationsFile` and `ServiceCollectionExtensionsTests.AddVizArchitectCore_RegistersMachineSettings` (`tests/Core/VizArchitect.Core.Tests/ApiAdapters/`). Fail today: no option, no registration.
- [x] T047 [P] [A4] RED (Integration): `AddVizArchitectCoreTests.AddVizArchitectCore_WritesTheCodeEditorToTheConfiguredFile` in `tests/Core/VizArchitect.Core.IntegrationTests/ApiAdapters/AddVizArchitectCoreTests.cs`. Fails today: nothing registered.
  - *Changed:* named `AddVizArchitectCore_WritesTheCodeEditorNextToTheCodeLocationSettingsFile`: with only the code location settings file set, the code editor file goes beside it.
- [x] T048 [A4] GREEN: add `src/Core/VizArchitect.Core/ApiAdapters/MachineSettingsApi.cs`; add `CodeEditorSettingsFilePath` and `DefaultCodeEditorSettingsFilePath()` to `VizArchitectCoreOptions.cs`; register both in `ServiceCollectionExtensions.AddVizArchitectCore`.
  - *Changed:* `CodeEditorSettingsFilePath` is optional: when it isn't set, `CodeEditorSettingsFilePathInUse()` puts `code-editor.json` beside the code location settings file, so neither app's startup changes and tests never write to the real app-data folder.
- [x] T049 [A4] REFACTOR: run `dotnet test tests/Core/VizArchitect.Core.Tests` and the integration suite.
- [x] T050 [P] [A4] RED (Unit): new `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeEditorDialogViewModelTests.cs`: `Editors_ListVsCodeRiderVisualStudioAndOther`, `ForCurrent_PreselectsTheCurrentPick`, `Confirm_KnownEditor_GivesItAsPicked`, `Confirm_OtherWithoutFilePlaceholder_ShowsTheReasonAndStaysOpen`, `Confirm_OtherWithFilePlaceholder_GivesTheCommandAsPicked`. Fail today: no view model.
- [x] T051 [A4] GREEN: add `src/Apps/VizArchitect.App.Desktop/Launching/KnownCodeEditors.cs` (IDs, names, and an `Other` ID; start commands come in A5) and `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeEditorDialogViewModel.cs` (derives from `RuleCheckedDialogViewModel`, collects only; `Picked`), with its text in `src/Apps/VizArchitect.App.Desktop/Text/DialogText.cs`.
  - *Changed:* `KnownCodeEditors` holds the IDs (`VsCodeId`, `RiderId`, `VisualStudioId`, `OtherId`) and `All` (each a `KnownCodeEditor(Id, Name)` record in `Launching/KnownCodeEditor.cs`). Other…'s command check throws `DomainRuleException(DialogText.CodeEditorCommandNeedsFile)`, which `RuleCheckedDialogViewModel.Confirm` shows under the fields.
- [x] T052 [P] [A4] RED (Unit): new `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeEditorPickerTests.cs`: `Pick_WhenConfirmed_SavesThePick` (asserts on `FakeMachineSettings`), `Pick_WhenSavingFails_ShowsTheError` (`ScriptedDialogService`). Fail today: no `CodeEditorPicker`.
  - *Changed:* also `Pick_ShowsTheCurrentPickInTheDialog`.
- [x] T053 [P] [A4] RED (Unit): `MainWindowViewModelTests.PickCodeEditorCommand_WithNoSystemOpen_CanRunAndOpensTheDialog` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs`. Fails today: no command.
- [x] T054 [A4] GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeEditorPicker.cs` (reads the current pick, shows the dialog, saves after OK, catches `IOException` / `UnauthorizedAccessException` into `ShowError`); give `MainWindowViewModel` an `IMachineSettings` constructor parameter and `PickCodeEditorCommand`; in `App.axaml.cs` get `IMachineSettings` from the container and pass it in; update the desktop tests' construction of `MainWindowViewModel`.
  - *Changed:* `MainWindowViewModel` takes `IMachineSettings` as a third constructor argument and builds its `CodeEditorPicker`; it keeps no field for the settings until A5 needs one. Every window test that builds `MainWindowViewModel` passes `new FakeMachineSettings()`.
- [x] T055 [A4] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
- [x] T056 [A4] RED (Headless UI): new `tests/Apps/VizArchitect.App.Desktop.UiTests/CodeEditorTests.cs`: `EditCodeEditor_PickVsCodeAndOk_SavesThePick`. Fails today: no Edit → Code Editor… item or dialog.
- [x] T057 [A4] GREEN: add the Edit → Code Editor… item to `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml` (text in `WindowText`, named control exposed as a constant); add `src/Apps/VizArchitect.App.Desktop/Views/CodeEditorDialog.axaml(.cs)` (a `RuleCheckedDialog`, compiled bindings) and its branch in `AvaloniaDialogService.CreateDialogFor`; pass `FakeMachineSettings` in `TestAppBuilder.cs`.
  - *Changed:* the window tests build `MainWindowViewModel` themselves, so `TestAppBuilder.cs` didn't change. The menu item sits under a separator after Refresh All Code, with the access key on the d (`Code E_ditor…`), since c is taken.
- [x] T058 [A4] REFACTOR: run the headless UI suite.

## Phase 7: A5, Open in Editor (command, Ctrl+G, hint)

**Goal:** on the selected box, Open in Editor shows its problem, or opens its file at its line in the picked editor (or the default app at the file), offers the "pick an editor" hint once per machine, and reports a failed start. It works while read-only. Ctrl+G / Cmd+G runs it.
**Test on its own:** level view models with `FakeOpenSystem` (boxes with spots), `FakeMachineSettings` and `ScriptedCodeEditorLauncher`; `KnownCodeEditors` / launcher start info as pure logic; one headless UI test for Ctrl+G.

- [x] T059 [A5] Contract: add `src/Apps/VizArchitect.App.Desktop/Launching/ICodeEditorLauncher.cs` (`Task Open(CodeSpotDto spot, CodeEditorDto? editor)`, documents that a start failure is an `IOException`) and `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedCodeEditorLauncher.cs` (records opens; can fail the next one). Build.
- [x] T060 [P] [A5] RED (Unit): new `tests/Apps/VizArchitect.App.Desktop.Tests/Launching/ProcessCodeEditorLauncherTests.cs`: `StartInfoFor_VsCode_GoesToTheFileAndLine`, `StartInfoFor_Rider_GoesToTheFileAndLine`, `StartInfoFor_VisualStudio_OpensTheFile`, `StartInfoFor_OtherCommand_ReplacesFileAndLine`, `StartInfoFor_NoLine_LeavesTheLineOut`, `StartInfoFor_NoEditorPicked_OpensTheFileThroughTheShell`. Fail today: no launcher. (The unit suite's When to use names view models; this pure start-info logic is a single class with no I/O, so it's unit tested here; see the report.)
- [x] T061 [A5] GREEN: give `KnownCodeEditors` each editor's start command (`code --goto "{file}:{line}"`, `rider --line {line} "{file}"`, `devenv /Edit "{file}"`), and add `src/Apps/VizArchitect.App.Desktop/Launching/ProcessCodeEditorLauncher.cs` with a public `StartInfoFor(spot, editor)` and `Open`, which starts `Process.Start(StartInfoFor(...))` and turns `Win32Exception` / a null process into an `IOException` with a `MapText` message pointing to Edit → Code Editor….
  - *Changed:* `KnownCodeEditor` gained `CommandWithLine` / `CommandWithoutLine` templates (null for Other…), so known editors and Other… share one path: split the command at spaces outside double quotes, then fill in `{file}` and `{line}` (an Other… command with `{line}` and no line uses 1). An editor ID the app doesn't know, or an empty command, falls back to the default app. The `MapText` for this action (Open in Editor, the shortcut key, the start failure and the hint) was added here.
- [x] T062 [A5] REFACTOR: keep `StartInfoFor` short (one method per editor kind if needed); run the launcher tests.
- [x] T063 [P] [A5] RED (Unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeLevelViewModelTests.cs`: `OpenInEditor_TypeWithSpotAndPickedEditor_OpensItsFileAtItsLineInThatEditor`. Fails today: no `OpenInEditorCommand`.
- [x] T064 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_BoxWithAProblem_ShowsTheProblemAndOpensNothing`. Fails today: no command.
- [x] T065 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_NoEditorPicked_OpensWithTheDefaultAppAndOffersTheHintOnce` (second run shows no hint; `FakeMachineSettings` marked shown). Fails today: no command.
- [x] T066 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_HintAccepted_OpensTheCodeEditorDialog`. Fails today: no command.
- [x] T067 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_WhenTheEditorCannotStart_ShowsTheError`. Fails today: no command.
- [x] T068 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_WhileAnotherAppHoldsTheEditLock_StillOpens` (`FakeOpenSystem.LockBy`). Fails today: no command.
- [x] T069 [P] [A5] RED (Unit): `CodeLevelViewModelTests.OpenInEditor_SelectedBoxWithNoSpot_CannotRun` and `OpenInEditor_NothingSelected_CannotRun`. Fail today: no command.
- [x] T070 [P] [A5] RED (Unit): `ComponentLevelViewModelTests.OpenInEditor_BuildUnitWithAProjectFile_OpensThatFile` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`. Fails today: no command, and the build unit box doesn't keep its spot.
- [x] T071 [A5] GREEN: add `CodeSpotDto? Spot` to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapBoxViewModel.cs` (set by `ForCode` and `WithCode`); add `OpenInEditorCommand` (async, `CanExecute` = selected box has a spot, not tied to `CanEdit()`) to `MapLevelViewModel.cs`, using `IMachineSettings`, `ICodeEditorLauncher` and `CodeEditorPicker` passed through `SystemMapViewModel` (and `MainWindowViewModel`, which creates it) to the levels; hint text in `MapText`. Update the tests' construction helpers.
  - *Changed:* the steps live in a new `ViewModels/CodeEditorOpener.cs` (show the problem; else start the editor; offer the hint once; show start failures). `MainWindowViewModel` takes `ICodeEditorLauncher` as a fourth argument and builds the opener; `SystemMapViewModel` and the code and component levels take its `Open` as a `Func<CodeSpotDto, Task>`, as they already take `generateCode` and `openCode`. `MapLevelViewModel` has a second constructor with that delegate (world and system levels don't use it). Tests that don't open code pass `NoCodeEditor.Open` (`tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/NoCodeEditor.cs`).
- [x] T072 [A5] REFACTOR: break `OpenInEditor` into "show problem", "open", "offer hint" methods; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
- [x] T073 [A5] RED (Headless UI): `KeyboardTests.CtrlG_OnASelectedType_OpensItInTheEditor` in `tests/Apps/VizArchitect.App.Desktop.UiTests/KeyboardTests.cs` (asserts on the scripted launcher). Fails today: no key binding.
- [x] T074 [A5] GREEN: add `<KeyBinding Gesture="Ctrl+G" Command="{Binding Level.OpenInEditorCommand}" />` to `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml` and `UseCommandKey(Key.G)` in `SystemMapView.axaml.cs`; build `ProcessCodeEditorLauncher` with `new` in `App.axaml.cs`; pass `ScriptedCodeEditorLauncher` in `TestAppBuilder.cs`.
  - *Changed:* `App.axaml.cs`'s `new ProcessCodeEditorLauncher()` was added in T071, since `MainWindowViewModel` needed it to build. The window tests build `MainWindowViewModel` themselves (with a `ScriptedCodeEditorLauncher`), so `TestAppBuilder.cs` didn't change.
- [x] T075 [A5] REFACTOR: run the headless UI suite.

## Phase 8: A6, offer Open in Editor on the right-click menu

**Goal:** the box menu shows Open in Editor, with Ctrl+G / Cmd+G next to it, only on boxes with a spot (problems included), before Hide.
**Test on its own:** level view model menu tests with scripted boxes; one headless UI test.

- [x] T076 [P] [A6] RED (Unit): `CodeLevelViewModelTests.BoxMenuItems_TypeWithASpot_IncludeOpenInEditorBeforeHideWithShortcutG`. Fails today: no such item.
- [x] T077 [P] [A6] RED (Unit), **guard test**: `CodeLevelViewModelTests.BoxMenuItems_NamespaceWithNoSpot_LeaveOutOpenInEditor`. Passes today; guards the hide rule.
  - *Changed:* with `MapMenuItemViewModel.ShortcutKey` missing, the test file didn't compile until T080; once it did, the guard passed as expected.
- [x] T078 [P] [A6] RED (Unit): `CodeLevelViewModelTests.BoxMenuItems_TypeWithAProblem_StillIncludeOpenInEditor`. Fails today: no item.
- [x] T079 [P] [A6] RED (Unit): `ComponentLevelViewModelTests.BoxMenuItems_BuildUnitWithAFileCodePath_IncludeOpenInEditor` and, as a **guard test**, `BoxMenuItems_BuildUnitWithAFolderCodePath_LeaveOutOpenInEditor`. The first fails today: no item.
- [x] T080 [A6] GREEN: add `string? ShortcutKey` to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapMenuItemViewModel.cs`; add the protected `OpenInEditorMenuItem()` (yields the item only when the selected box has a spot) to `MapLevelViewModel.cs`; add it before Hide in `CodeLevelViewModel.BoxMenuItems` and `ComponentLevelViewModel.BoxMenuItems`; `MapText.OpenInEditor`.
  - *Changed:* the item comes from `MapLevelViewModel.OpenInEditorMenuItems()` (yields it only while `OpenInEditorCommand` can run), and both levels now build their box menu as a list so it can be added before Hide.
- [x] T081 [A6] REFACTOR: run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
- [x] T082 [A6] RED (Headless UI): `MapMenuTests.RightClickType_ShowsOpenInEditorWithItsShortcut` in `tests/Apps/VizArchitect.App.Desktop.UiTests/MapMenuTests.cs`. Fails today: the menu shows no shortcut and no item.
- [x] T083 [A6] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`'s `ContextMenu > MenuItem` style, bind `InputGesture` to `ShortcutKey` through a new `src/Apps/VizArchitect.App.Desktop/Views/ShortcutKeyConverter.cs`, which makes a `KeyGesture` with `PlatformKeys.CommandModifiers()`.
  - *Changed:* `ShortcutKeyConverter` (the app's first value converter) is used through its static `Instance` in the `ContextMenu > MenuItem` style's `InputGesture` setter.
- [x] T084 [A6] REFACTOR: run the headless UI suite.

---

## Final phase: Polish

- [x] T085 [P] Domain docs, from `request.md`'s Domain changes: run `/mich-docs-init-domain-concept "Code Editor" Tools`, then update `docs/domain/map/code/type.md`, `member.md`, `code-file.md`, `docs/domain/map/build-unit.md`, `docs/domain/adapters/language-adapter.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl` (`:codeFileHasMembers`, the Language Adapter comment) as it says.
  - *Changed:* added `docs/domain/tools/code-editor.md` (new Tools area) and applied all five Redefines. The Code Editor's links are drawn once, from Code Editor (`:opensBuildUnit`, `:opensCodeFile`, `:opensMember`, `:opensType`, each "opens"), with `:codeFileHasMembers` and the Language Adapter comment updated. No Turtle parser is installed here (no rdflib), so `ontology.ttl` was checked by eye against the format rules.
- [x] T086 [P] Architecture docs, from [architecture/doc-changes.md](architecture/doc-changes.md): `docs/architecture/services.md`, `service-level-diagram.md`, `external-dependencies.md`, the four module docs, `components/vizarchitect-app-desktop/{conventions,components,component-diagram,README}.md` and `components/vizarchitect-app-cli/components.md`.
  - *Changed:* written to match the built code where it differs from doc-changes.md (see the *Changed* notes above). The code editor settings path is documented as `CodeEditorSettingsFilePathInUse()` (beside the code location settings file). service-level-diagram.md's intro now lists starting the code editor as a dashed-arrow kind, and the desktop component diagram shows the Launching box and the `IMachineSettings` arrow, with `CodeSpotFinder` and `code-editor.json` left to a caveat to keep it readable.
- [x] T087 [P] Update the command-line app's shipped docs from request 010 (now on `main`) for `map show`'s new `code` field: in `docs/cli/answers-and-failures.md` › Map level, add `code?: { file?, path?, line?, problem? }` to the box shape and a row per `boxes.code…` field (same meanings as `ResultFields.Map`); in `docs/cli/commands.md` › `map show`, mention that boxes with code to open carry `code`; in `docs/cli/guides/read-code.md` (or `look-around-the-map.md`), show one type box with `code` and say how an agent uses it (open the file at the line; `problem` says why not); in the man page `docs/cli/vizarchitect.1`, add a sentence to `map show`'s entry. Run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` (its `ShippedDocsTests` check the docs ship).
  - *Changed:* the new step is "6. Find a box's code" in `docs/cli/guides/read-code.md`, and `docs/cli/README.md`'s row for that guide mentions it too. The man page renders with `man -l`. `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`: 70 passed.
  - *Changed:* request 010's docs landed on `main` during this work (merged in at 6b38c9d), so this is no longer conditional.
- [x] T088 Try Open in Editor by hand on this machine (`dotnet run --project src/Apps/VizArchitect.App.Desktop`), against a real C# build unit: VS Code and Rider land on the line; Visual Studio and the default app open the file; Other… with `{file}`/`{line}`; a missing file and no code location show their messages. Fix any wrong start command in `KnownCodeEditors` test-first (add a RED case to `ProcessCodeEditorLauncherTests`).
  - *Changed:* checked without a desktop session. The command-line app, run end to end on the real `PartialTypes` sample (generate, then `map show`), gave the split class `Customer` its first file at line 3, `Name` line 5 in `Customer.Names.cs`, `OrderCount` line 5 in its own `Customer.Orders.cs`, the build unit its project file, a namespace no `code`, a code file (grouped by folder) its path and no line, and, with the code location pointed where the code isn't, "Code not found: PartialTypes/PartialTypes.csproj isn't in the code location on this machine." This machine's VS Code accepts `--goto <file:line>`, the command `KnownCodeEditors` uses. Rider and Visual Studio aren't installed here, and clicking Open in Editor in the running desktop app (default app, picked editor, hint) needs a person at the desktop: still to try by hand.
- [x] T089 Run `dotnet test VizArchitect.sln`; every suite passes.

---

## Dependencies (action completion order)

```text
Setup → A1 → A2 → A3
              └─→ A5 → A6
A4 ──────────────→ A5
```

- A2 needs A1's noted places (`CodeNode.Spot`).
- A3, A5 and A6 need A2's `CodeBoxDto.Spot`.
- A5 needs A4's `IMachineSettings` and `CodeEditorPicker` (for the hint).
- A6 binds to A5's `OpenInEditorCommand`.
- A4 doesn't depend on A1–A3, so it can be built alongside them.

## Parallel examples

- **A1:** T003, T004 and T005 (adapter tests) together; T009 and T010 together; T013 and T014 together.
- **A2:** T018–T027 (all in `CodeSpotFinderTests.cs`, written as one batch) while T032 (`FileSystemDiskProbeTests`) is written alongside; T030 and T031 together.
- **A3:** T035–T038 together (two test files).
- **A4:** T042 alongside T045–T047; T050, T052 and T053 together. A4 as a whole can run in parallel with A1–A3.
- **A5:** T060 alongside T063–T070.
- **A6:** T076–T079 together.
- **Polish:** T085, T086 and T087 together.

## Implementation strategy

1. **First increment: A1 + A2 + A3.** Core notes and works out every box's place, and an agent can see it in `map show`. That's useful on its own and proves the hardest part (lines and paths) with no UI.
2. **Second: A4.** Picking an editor stands alone and can land in any order with step 1.
3. **Third: A5.** Ctrl+G opens the editor. A usable feature for keyboard users.
4. **Fourth: A6.** The menu item with its shortcut finishes the request.
5. **Polish** after the behavior is done; T088 is the real-machine check for the editor commands.

## Report

- **Tasks:** 89 in total: Setup 1, A1 15, A2 18, A3 6, A4 18, A5 17, A6 9, Polish 5.
- **Test suites with a missing or TBD When to use:** none. One gap to note: the unit suite's When to use names Core classes, desktop view models and CLI commands, but not other single desktop classes such as `ProcessCodeEditorLauncher`. T060 puts its pure start-info logic in the unit suite as the closest fit; consider adding "or a single class in the desktop app with no I/O" to that suite's **When to use**.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking:**
- C2: `ShortcutKeyConverter` (needed to show Cmd+G vs Ctrl+G without Avalonia types in view models) had no task; added T083. `FakeMachineSettings` and `FakeDiskProbe` were folded into contract tasks T041 and T017.
- C4: `ProcessCodeEditorLauncher` started a process with no test; split out the pure `StartInfoFor` and gave it RED tasks (T060).
- C5: the Edit → Code Editor… menu item and dialog had no headless UI test; added T056. Ctrl+G got T073 and the menu item T082, one per action.
- Ordering: the menu action (A6) was moved after Open in Editor (A5), so the menu item binds to a finished command instead of a placeholder.

**Re-checked after implementing (2026-12-01):** all five still pass against the list as it now
stands, including the tasks changed along the way (T038, T039, T087 for request 010's
`ResultFields` and shipped docs; T010, now a guard test). Classes added while building are covered
by the tasks they're noted under: `CodeLocationPaths` (T012, tested through T009/T010),
`CodeEditorChoice` (T041, through T042/T045), `KnownCodeEditor` (T051/T061, through T050/T060),
`CodeEditorOpener` and `NoCodeEditor` (T071, through T063–T070). Full suite: 1,128 tests pass.
