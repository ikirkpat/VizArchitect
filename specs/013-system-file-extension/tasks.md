# Tasks: a `.vas` system file, and open a system by its file (request 013)

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(D1: the Api takes the file; D2: the store clears the old file).

**Test commands**

| Suite | Focused | Whole suite |
|---|---|---|
| Unit (Core) | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Unit (CLI) | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~<Class>.<Test>"` | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Unit (desktop) | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Integration | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~<Class>.<Test>"` | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests` |
| Headless UI | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Everything | | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Before writing code, load the `mich-write-code` skill. Tests follow each suite's docs in
`docs/architecture/test-suites/` (names `Method_WhatHappens`, `// Given`, `// When`, `// Then`;
integration tests each in their own `TempFolder`).

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` on `main` and note any test that already fails, so later failures can be told apart from it.

## Phase 2: Foundational

- [x] T002 Add `src/Core/VizArchitect.Core.Api/SystemFileFormat.cs`: a `public static class SystemFileFormat` with `public const string Extension = ".vas";` and a `///` comment ("the system file's extension, short for VizArchitect System"). No behavior yet; build with `dotnet build VizArchitect.sln` (D1, Core contract).
- [x] T003 In `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, add `private const string SystemFileExtension = SystemFileFormat.Extension;` beside the other name constants (keep `SystemFileName` for now; it's removed in A1). Re-run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`.

## Phase 3: A1, a saved system's file is named after its ID (request 1.1, 1.2, 2, 4)

**Goal:** every save writes the system's file as `<system-id>.vas`, with the same contents as
`system.json` had; other files keep their names.
**Test on its own:** save a new system to a `TempFolder` with `JsonSystemFolderStore` and list the
folder.

- [x] T004 [A1] RED (integration): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` add `Save_NewSystem_WritesTheSystemFileNamedAfterItsId`: save a new `orders-api` system with `ItemRef.TheSystem` and one component; assert `orders-api.vas` and `components/<id>.json` exist and `system.json` doesn't. Fails today: the store writes `system.json`.
- [x] T005 [A1] RED (integration): in the same file add `Save_NewSystem_SystemFileHoldsTheSystemDocument`: read `orders-api.vas` back as JSON and assert `formatVersion` is 5 and `id`, `name`, `description` match. Fails today: there's no `.vas` file to read.
- [x] T006 [A1] GREEN: in `JsonSystemFolderStore.FilePathOf`, take the `SoftwareSystem` being saved and map `ItemRef.TheSystem` to `Path.Combine(folderPath, system.Id.Value + SystemFileExtension)`; pass the system in from `Save`. Leave `Load` alone for now (A4).
- [x] T007 [A1] REFACTOR: update the `<summary>` of `JsonSystemFolderStore`, `ISystemFolderStore`, `ItemRef.TheSystem` and `SystemFileDocument` to say "the system file, `<id>.vas`" instead of `system.json`. Re-run the integration suite. Existing round-trip tests fail until A4 makes `Load` read the `.vas` file; note them and carry on.

## Phase 4: A4, a folder's system file is found and checked (request 5.3, 5.4, 6)

Comes before A2 and A3 because their tests load the folder back.

**Goal:** `SystemFileIn` gives a folder's one `.vas` file; `Load` reads it; `FolderOf` turns a
system file into its folder or says why it can't.
**Test on its own:** integration tests over `TempFolder`s holding none, one or two `.vas` files.

- [x] T008 [P] [A4] RED (integration): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` add `SystemFileIn_FolderWithOneVasFile_GivesItsFullPath` (file named `anything.vas`, per OQ3). Fails today: `ISystemFolderStore.SystemFileIn` doesn't exist (doesn't compile).
- [x] T009 [P] [A4] RED (integration): add `SystemFileIn_FolderWithNoVasFile_ThrowsSystemFolderExceptionSayingSo`, with only a `system.json` in the folder (5.4). Fails today: the method doesn't exist.
- [x] T010 [P] [A4] RED (integration): add `SystemFileIn_FolderWithTwoVasFiles_ThrowsSystemFolderExceptionNamingThem`. Fails today: the method doesn't exist.
- [x] T011 [A4] GREEN: add `string SystemFileIn(string folderPath)` to `src/Core/VizArchitect.Core/Storage/ISystemFolderStore.cs` (with `///` docs and `<exception>`) and implement it in `JsonSystemFolderStore`: list `*` + `SystemFileExtension` at the top only, ignoring case; none or several (or no folder) throws `SystemFolderException` with messages kept as constants (`NoSystemFileMessage`, `SeveralSystemFilesMessageFormat`). Add a scripted `SystemFileIn` to `tests/Core/VizArchitect.Core.Tests/Fakes/FakeSystemFolderStore.cs` so the unit tests compile.
- [x] T012 [A4] REFACTOR: tidy the new member; re-run the integration and Core unit suites.
- [x] T013 [A4] RED (integration): add `Load_FolderWithAHandNamedVasFile_LoadsTheSystem`: write a system with the store, rename its file to `my-system.vas`, load. Fails today: `Load` looks for `system.json`.
- [x] T014 [A4] RED (integration): change the existing missing-file test (the one loading a folder with no `system.json`) to `Load_FolderWithOnlySystemJson_ThrowsNoVasFileMessage`, asserting the new message. Fails today: the message names `system.json`.
- [x] T015 [A4] GREEN: make `JsonSystemFolderStore.Load` use `SystemFileIn(folderPath)` for the system file path, and delete `SystemFileName`. Re-run the round-trip tests noted in T007; they pass again.
  - *Changed:* `SystemFileName` is still used by `CheckFolder`, so it's deleted in T024 (A2) instead. The store tests that wrote `system.json` by hand now write `shop.vas`.
- [x] T016 [A4] REFACTOR: tidy `Load`; re-run the integration suite.
- [x] T017 [P] [A4] RED (integration): add `FolderOf_TheFoldersOnlyVasFile_GivesTheFolder`. Fails today: `FolderOf` doesn't exist.
- [x] T018 [P] [A4] RED (integration): add `FolderOf_AFileNotEndingInVas_ThrowsNotASystemFileMessage` (for example `system.json`). Fails today: the method doesn't exist.
- [x] T019 [P] [A4] RED (integration): add `FolderOf_AVasFileThatIsntThere_ThrowsNoSuchFileMessage` (the folder holds another `.vas` file). Fails today: the method doesn't exist.
- [x] T020 [P] [A4] RED (integration): add `FolderOf_AVasFileBesideAnother_ThrowsSeveralFilesMessage`. Fails today: the method doesn't exist.
- [x] T021 [A4] GREEN: add `string FolderOf(string systemFilePath)` to `ISystemFolderStore` (`///` docs and `<exception>`) and implement it in `JsonSystemFolderStore`, using guard clauses in this order: extension (ignoring case), file exists, `SystemFileIn(folder)` is this file. Messages as constants (`NotASystemFileMessageFormat`, `NoSuchSystemFileMessageFormat`). Add a scripted `FolderOf` to `FakeSystemFolderStore`.
- [x] T022 [A4] REFACTOR: share the "list the top `.vas` files" step between `SystemFileIn` and `FolderOf`; re-run the integration suite.

## Phase 5: A2, a folder holding a `.vas` file can't take a new system (request 7)

**Goal:** `CheckFolder` refuses a folder with any `.vas` file as "already holds a system".
**Test on its own:** `FolderCheckTests` over `TempFolder`s.

- [x] T023 [A2] RED (integration): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/FolderCheckTests.cs` change the "already holds a system" test to `CheckFolder_FolderWithAVasFile_IsNotUsableBecauseItHoldsASystem`, with the folder holding `shop.vas`, and assert the "already holds a system" reason. Fails today: it gets the "isn't empty" reason, since only `system.json` is recognized.
- [x] T024 [A2] GREEN: in `JsonSystemFolderStore.CheckFolder`, replace the `system.json` check with "any top-level `*.vas` file", reusing the listing from T022.
- [x] T025 [A2] REFACTOR: tidy; re-run `FolderCheckTests` and the integration suite.

## Phase 6: A3, the file is renamed when the system's ID changes (request 3, D2)

**Goal:** a save that writes the system's file leaves `<current-id>.vas` as the folder's only `.vas`
file, writing the new one before deleting the old.
**Test on its own:** store integration tests that save twice with different IDs.

- [x] T026 [P] [A3] RED (integration): in `JsonSystemFolderStoreTests.cs` add `Save_AfterTheIdChanged_RenamesTheSystemFile`: save `shop`, then `EditDetails` to `store` and save `ItemRef.TheSystem` again; assert `store.vas` exists, `shop.vas` doesn't, and `Load` gives ID `store`. Fails today: `shop.vas` stays, so the folder has two `.vas` files.
- [x] T027 [P] [A3] RED (integration): add `Save_WithAHandNamedSystemFile_RenamesItToTheId`: save `shop`, rename the file to `my-system.vas`, save `ItemRef.TheSystem` again; assert only `shop.vas` is left. Fails today: `my-system.vas` stays.
- [x] T028 [A3] GREEN: in `JsonSystemFolderStore.Save`, after writing `ItemRef.TheSystem` (and only when it's in `filesToWrite`), call a new `ClearOtherSystemFiles(folderPath, keptPath)` that deletes every other top-level `.vas` file. Update `ISystemFolderStore.Save`'s `///` docs to say so.
- [x] T029 [A3] REFACTOR: tidy; re-run the integration suite.
- [x] T030 [A3] RED (unit, guard test): in `tests/Core/VizArchitect.Core.Tests/Editing/Changes/` (the file holding the `EditSystemDetailsChange` tests) add or confirm `ApplyTo_WithANewId_WritesTheSystemFile`, asserting `FilesToWrite` holds `ItemRef.TheSystem`. **Guard test**: this already works; it protects the rename D2 relies on. If a test like it already exists, keep that one and skip this task.
  - *Done by an existing test:* `EditSystemDetailsChangeTests.WhenTheIdChanges_WritesTheSystemFileAndEveryComponentFile` already guards this, so no new test was added.

## Phase 7: A5, Core opens a system by its file (request 5.1, 5.2, 6; D1)

**Goal:** `ISystemSessions.Open`, `StartEditSession` and `EndEditSession` take a system file's
path, and `SystemFileIn` finds a folder's; inside Core everything stays keyed by the folder.
**Test on its own:** `SystemSessionsTests` with `FakeSystemFolderStore` scripted for `FolderOf` and
`SystemFileIn`.

- [x] T031 [P] [A5] RED (unit): in `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs` add `Open_ASystemFile_OpensTheSystemInItsFolder`: script `FolderOf("/s/shop.vas")` → `"/s"`; assert the `OpenSystem.FolderPath` is `"/s"` and the store loaded `"/s"`. Fails today: `Open` passes the path straight to `Load` as a folder.
- [x] T032 [P] [A5] RED (unit): add `Open_WhenFolderOfRefusesTheFile_ThrowsItsSystemFolderException`. Fails today: `FolderOf` is never called.
- [x] T033 [P] [A5] RED (unit): add `StartEditSession_ASystemFile_TakesTheLockInItsFolder` (assert on `FakeEditLockStore`'s record for `"/s"`). Fails today: the lock is taken at the file's path.
- [x] T034 [P] [A5] RED (unit): add `EndEditSession_ASystemFile_LetsGoOfTheLockInItsFolder`. Fails today: the lock is looked for at the file's path.
- [x] T035 [P] [A5] RED (unit): add `SystemFileIn_AFolder_GivesTheStoresAnswer`. Fails today: `SystemSessions.SystemFileIn` doesn't exist.
- [x] T036 [A5] GREEN: in `src/Core/VizArchitect.Core/Editing/SystemSessions.cs`, rename the parameters to `systemFilePath`, turn it into the folder with `ports.Store.FolderOf` at the top of `Open`, `StartEditSession` and `EndEditSession`, and add `SystemFileIn(folderPath)` → `ports.Store.SystemFileIn`. Update the `///` docs.
- [x] T037 [A5] GREEN: change the contract in `src/Core/VizArchitect.Core.Api/ISystemSessions.cs` to `Open(string systemFilePath, string? editorId)`, `StartEditSession(string systemFilePath)`, `EndEditSession(string systemFilePath, string sessionId)` and add `string SystemFileIn(string folderPath)`, with `///` docs and `<exception>` tags as in `architecture/core/api-contract.md`. Pass them through in `src/Core/VizArchitect.Core/ApiAdapters/SystemSessionsApi.cs`.
- [x] T038 [A5] GREEN: update `tests/Apps/VizArchitect.App.Fakes/FakeSystemSessions.cs`: systems are put and opened by system file path; add `SystemFileIn` (scripted per folder, with a way to make it fail with a `SystemFolderException`). Rename the parameters at the call sites in `SystemFolderRunner`, `LockCommands` and `MainWindowViewModel` so the solution builds; the apps' behavior changes in A6 and A7.
  - *Changed:* the app call sites still built (they pass plain strings), so their renames moved to A6 (T046–T048) and A7 (T055). `FakeSystemSessions.SessionsByFolder` became `SessionsBySystemFile`, and its `SystemFileIn` finds the one system file put in a folder, as Core does. `AddVizArchitectCoreTests` and `SystemSessionsApiTests` now open by `shop.vas`.
- [x] T039 [A5] REFACTOR: tidy; run `dotnet test VizArchitect.sln`. App tests that put systems by folder may now need their fake setup updated to file paths; update the setup only, not what's asserted.

## Phase 8: A6, the command-line app works on `--system <file>` (request 1.2, 3, 5.2, 6)

**Goal:** every command takes `--system` (default: the one `.vas` file in the current folder);
`--folder` is gone; failures are `folder`; `system create <folder>` is unchanged.
**Test on its own:** CLI unit tests through `CliRun` over `FakeSystemSessions`.

- [x] T040 [P] [A6] RED (unit): in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs` rename `Read_WithoutFolder_OpensTheCurrentFolder` to `Read_WithoutSystem_OpensTheCurrentFoldersSystemFile`: script `SystemFileIn("/work/shop")` → `"/work/shop/shop.vas"` and put the system there. Fails today: the runner opens the working folder's path.
- [x] T041 [P] [A6] RED (unit): add `Read_WithSystem_OpensThatFileFromTheWorkingFolder` (`--system ../other/other.vas` → full path). Fails today: there's no `--system` option.
  - *Changed:* written as `CommandTreeTests.Run_WithSystem_OpensThatFileFromTheWorkingFolder`, through the whole command tree, since the runner alone already resolves a relative path; only the tree lacked `--system`.
- [x] T042 [P] [A6] RED (unit): add `Read_WithoutSystemWhenTheFolderHasNoSystemFile_FailsWithKindFolder` (`SystemFileIn` throws). Fails today: `SystemFileIn` is never called.
- [x] T043 [P] [A6] RED (unit): in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/LockCommandsTests.cs` add `Lock_WithoutSystemWhenTheFolderHasTwoSystemFiles_FailsWithKindFolder` and `Unlock_WithoutSystemWhenTheFolderHasNoSystemFile_FailsWithKindFolder`. Fail today: the folder is read before `runner.Run`, so the exception isn't turned into a `folder` answer.
- [x] T044 [P] [A6] RED (unit): in `tests/Apps/VizArchitect.App.Cli.Tests/CommandTreeTests.cs` add `Run_WithTheOldFolderOption_FailsWithKindUsage`. Fails today: `--folder` is still accepted.
- [x] T045 [P] [A6] RED (unit): in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/DescribeCommandTests.cs` change the global option assertion to expect `--system` with `CliText.SystemOption`. Fails today: `describe` lists `--folder`.
- [x] T046 [A6] GREEN: in `src/Apps/VizArchitect.App.Cli/Commands/CliOptions.cs` replace `FolderName`/`Folder` with `SystemName = "--system"`/`System`; in `Running/CommandCall.cs` rename `FolderPath` to `SystemFilePath` (doc: "the system file named with `--system`, or null for the current folder's"); in `Text/CliText.cs` replace `FolderOption` with `SystemOption` ("The system file (.vas) to work on. Defaults to the one .vas file in the current folder.") and update `FolderFailureWhen` and `NewSystemFolderArgument` (add "the system file is named after the system's ID").
- [x] T047 [A6] GREEN: in `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs` replace `FolderPathOf` with `SystemFilePathOf(call)`: `--system` given → `FullPathOf(it)`; otherwise `sessions.SystemFileIn(workingFolder)`. Call it inside `Run` in `Open`.
- [x] T048 [A6] GREEN: in `src/Apps/VizArchitect.App.Cli/Commands/LockCommands.cs` move the `SystemFilePathOf(call)` call inside the `runner.Run` lambda for `lock` and `unlock`.
- [x] T049 [A6] REFACTOR: tidy the runner and options; remove anything left unused by the rename (code hygiene); re-run the CLI unit suite.
  - *Changed:* `CliRun.DefaultSystemFile` (`/work/shop/shop.vas`) added; `SampleSystem.PutIn` and the tests that put a system in the working folder now put it there (setup only).
- [x] T050 [A6] RED (unit, guard test): in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/SystemCommandsTests.cs` confirm `system create <folder>` still checks the folder and saves into it (`CheckFolder` then `Save(folder)`), with no `--system`. **Guard test**: already works.
  - *Done by an existing test:* `SystemCommandsTests.Create_StartsTheSystemAndSavesItInTheFolder` already guards this, so no new test was added.
- [x] T051 [A6] Update the shipped reference docs in `docs/cli/`: `commands.md` (the "Every command also takes" note, the `shop` example note, `system create` saving `<id>.vas`, `system edit --id` renaming the file), `answers-and-failures.md` (the `folder` failure kind's meaning and fix: "Check `--system`, or run the command in the system folder"), `vizarchitect.1` (options and examples), `guides/create-a-system.md` and any other guide using `--folder`. Then run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~ShippedDocsTests"`.

## Phase 9: A7, the desktop opens a system by its file (request 5.1, 6)

**Goal:** File → Open system shows a file picker for `.vas` files and opens the picked file.
**Test on its own:** `MainWindowViewModelTests` and the headless `OpenTests` over the fakes.

- [x] T052 [P] [A7] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs` add `OpenSystem_PickedSystemFile_OpensThatFile`: `ScriptedDialogService` answers `PickSystemFileToOpen` with `/s/shop.vas`, and the fake has a system at that path. Fails today: `IDialogService.PickSystemFileToOpen` doesn't exist.
- [x] T053 [P] [A7] RED (unit): add `OpenSystem_WhenTheFileIsntASystemFile_ShowsCoresMessage` (the fake's `Open` throws `SystemFolderException`). Fails today: the method doesn't exist.
- [x] T054 [P] [A7] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/OpenTests.cs` change `FileOpenSystem_ShowsTheComponentsFromTheFolder` to `FileOpenSystem_PickingASystemFile_ShowsItsComponents`, answering the system file picker. Fails today: the dialog service has no system file picker.
- [x] T055 [A7] GREEN: in `src/Apps/VizArchitect.App.Desktop/Dialogs/IDialogService.cs` replace `PickFolderToOpen` with `PickSystemFileToOpen()` ("Asks which system file to open. Returns null if the user backs out."); implement it in `AvaloniaDialogService.cs` with `OpenFilePickerAsync`, one `FilePickerFileType` named `DialogText.SystemFileTypeName` with pattern `"*" + SystemFileFormat.Extension`; in `Text/DialogText.cs` replace `PickFolderToOpenTitle` with `PickSystemFileToOpenTitle` ("Open a system file") and add `SystemFileTypeName` ("VizArchitect system"); in `ViewModels/MainWindowViewModel.cs` `OpenSystem` calls it and passes the file to `sessions.Open`. Update `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs` (`AnswerSystemFileToOpen`).
  - *Changed:* the other desktop tests that answered the folder picker now call `AnswerSystemFileToOpen` (a rename; their values are unchanged). The picker's `*.vas` pattern is built into a local first, per the code style rule on parameter lists.
- [x] T056 [A7] REFACTOR: tidy; remove anything left unused; re-run the desktop unit and headless UI suites.

## Phase 10: A8, other apps notice a renamed system file (request 8)

**Goal:** confirm a rename moves the folder's stamp, so the other app reloads.
**Test on its own:** one integration test.

- [x] T057 [A8] RED (integration, guard test): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreStampTests.cs` add `StampOf_AfterTheSystemFileIsRenamed_Changes`: save `shop`, take a stamp, save with ID `store`, assert the stamps differ. **Guard test**: should already pass, since stamps cover every file.

## Phase 11: Polish

- [x] T058 [P] Replace the leftover `system.json` test data with `.vas` names where it stands for the system file: `FolderStampEntry("system.json", …)` in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs` and `SystemSessionsTests.cs`, the messages in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs`, and `tests/Core/VizArchitect.Core.IntegrationTests/Storage/FileSystemFolderWatcherTests.cs`. Search `grep -rn "system.json" src tests --include='*.cs'` and leave only intentional uses (the A4 "only `system.json`" test). Re-run the affected suites.
- [x] T059 [P] Apply every change in [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/` (services, service-level diagram, external dependencies, Core and Core.Api module docs, desktop and CLI component docs, integration test suite docs).
- [x] T060 [P] Domain docs from request.md's **Domain changes**: run `/mich-docs-init-domain-concept "System File" Storage`, then apply the listed edits to `docs/domain/storage/system-folder.md`, `docs/domain/map/system.md`, `docs/domain/README.md`, and the System/Actual State/Code Location docs that name `system.json`.
- [x] T061 Run `dotnet test VizArchitect.sln`; every suite passes (apart from anything that was failing in T001).

## Phase 12: A9, the desktop opens the system file it's started with (request 5.5, OQ7; added after the first build)

**Goal:** started with a system file as its first argument (`dotnet run --project src/Apps/VizArchitect.App.Desktop -- shop.vas`, or an "open with"), the desktop opens it when its window shows; a file that can't be opened shows Core's message and the app starts empty.
**Test on its own:** `MainWindowViewModelTests` and one headless `OpenTests` test over the fakes.

- [x] T062 [P] [A9] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs` add `OpenStartupSystemFile_WithASystemFile_ShowsThatSystem`: build the view model with `startupSystemFile: "/s/shop.vas"` and the fake holding a system there; assert the map shows it. Fails today: the constructor has no `startupSystemFile` and there's no `OpenStartupSystemFile` (doesn't compile).
- [x] T063 [P] [A9] RED (unit): add `OpenStartupSystemFile_WhenCoreRefuses_ShowsTheErrorAndStaysEmpty` (the fake's `Open` throws `SystemFolderException`). Fails today: the method doesn't exist.
- [x] T064 [P] [A9] RED (unit): add `OpenStartupSystemFile_WithoutOne_OpensNothing` (no start-up file; assert `Map` is null and no picker was asked). Fails today: the method doesn't exist.
- [x] T065 [P] [A9] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/OpenTests.cs` add `Starting_WithASystemFile_ShowsItsComponentsWhenTheWindowOpens`: build the view model with a start-up file, show `MainWindow`, and assert the map's boxes and title. Fails today: there's no start-up file to give.
- [x] T066 [A9] GREEN: in `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs` add an optional last constructor parameter `string? startupSystemFile = null` (kept in a `private readonly` field), a public `Task OpenStartupSystemFile()` that does nothing without one, and a private `OpenSystemFile(string systemFilePath)` holding the open-and-show-errors code that `OpenSystem` now calls after the picker.
- [x] T067 [A9] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml.cs` subscribe to `Opened` and call `viewModel.OpenStartupSystemFile()`; in `src/Apps/VizArchitect.App.Desktop/App.axaml.cs` pass the first of `desktop.Args` (or null) as `startupSystemFile`.
- [x] T068 [A9] REFACTOR: tidy; re-run the desktop unit and headless UI suites.
- [x] T069 [A9] Apply the request 5.5 entries in [architecture/doc-changes.md](architecture/doc-changes.md) (`services.md`, the desktop `components.md` rows), then run `dotnet test VizArchitect.sln`.

## Phase 13: A10, "Opening {name}…" while a system opens (request 5.6, OQ8; added after the first build)

**Goal:** while the desktop opens a system (File → Open system or the start-up file), an overlay over the window reads "Opening {system name}…", with the name read from the system file first; it goes away when the system shows or the error box appears.
**Test on its own:** store integration test, `SystemSessionsTests`, `MainWindowViewModelTests` (with `FakeSystemSessions` holding an open), and one headless `OpenTests` test.

- [x] T070 [P] [A10] RED (integration): in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` add `SystemNameIn_FolderWithASystem_GivesItsName`: save a system named "Online Shop", then ask for its name. Fails today: `ISystemFolderStore.SystemNameIn` doesn't exist.
- [x] T071 [A10] GREEN: add `Task<string> SystemNameIn(string folderPath)` to `src/Core/VizArchitect.Core/Storage/ISystemFolderStore.cs` and implement it in `JsonSystemFolderStore` (read `SystemFileIn(folderPath)` as a `SystemFileDocument` through `ReadDocument`, give its `Name`); add a fake in `tests/Core/VizArchitect.Core.Tests/Fakes/FakeSystemFolderStore.cs` (the put system's name).
- [x] T072 [A10] REFACTOR: tidy; re-run the integration suite.
- [x] T073 [A10] RED (unit): in `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs` add `SystemNameIn_ASystemFile_GivesTheNameFromItsFolder`. Fails today: `SystemSessions.SystemNameIn` doesn't exist.
- [x] T074 [A10] GREEN: add `SystemNameIn(systemFilePath)` to `SystemSessions` (`FolderOf`, then `store.SystemNameIn`), to `src/Core/VizArchitect.Core.Api/ISystemSessions.cs` (with `///` docs and `<exception>` tags as in `architecture/core/api-contract.md`), to `SystemSessionsApi`, and to `tests/Apps/VizArchitect.App.Fakes/FakeSystemSessions.cs` (the put system's `Current.Name`, failing like `Open` when told to).
- [x] T075 [A10] REFACTOR: tidy; re-run the Core unit suite.
- [x] T076 [P] [A10] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs` add `OpenSystem_WhileItOpens_ShowsOpeningWithTheSystemsName`: hold the fake's open (`FakeSystemSessions.HoldOpens`), start File → Open system, assert `IsOpening` and `OpeningText` = "Opening Online Shop…", let it finish, assert `IsOpening` is false. Fails today: there's no `IsOpening` or `OpeningText`.
- [x] T077 [P] [A10] RED (unit): add `OpenSystem_WhenItFails_EndsTheOpeningState` (the fake's `Open` throws). Fails today: the properties don't exist.
- [x] T078 [P] [A10] RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/OpenTests.cs` add `FileOpenSystem_WhileItOpens_ShowsTheOpeningOverlay`: hold the open, run the command, assert `MainWindow.OpeningOverlayName` is visible with the text, let it finish, assert it's hidden. Fails today: there's no overlay.
- [x] T079 [A10] GREEN: in `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs` add `OpeningSystemFormat = "Opening {0}…"`; in `MainWindowViewModel` add `[ObservableProperty]` `isOpening` and `openingText`, and in `OpenSystemFile` read the name with `sessions.SystemNameIn` (inside the same `try`), set them, and clear `IsOpening` in a `finally`; add `HoldOpens`/`ReleaseOpens` to `FakeSystemSessions`.
  - *Changed:* `IsOpening` is cleared before the error box and after the map is shown, not in a `finally`, so the error never appears under the overlay. The window's content is also disabled while it opens (`IsEnabled="{Binding !IsOpening}"`), as the map is while code generates.
- [x] T080 [A10] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml` wrap the window's content in a `Panel` with an `OpeningOverlay` `Border` on top (same look as the map's `BusyOverlay`: `#80FFFFFF`, centered text, size 18) bound to `IsOpening` and `OpeningText`; add `OpeningOverlayName` to `MainWindow.axaml.cs`.
- [x] T081 [A10] REFACTOR: tidy; re-run the desktop unit and headless UI suites.
- [x] T082 [A10] Apply the request 5.6 entries in [architecture/doc-changes.md](architecture/doc-changes.md) (desktop `components.md` rows, `VizArchitect.Core.Api.md`, `VizArchitect.Core.md`), then run `dotnet test VizArchitect.sln`.

## Dependencies (action completion order)

```text
Setup → Foundational → A1 → A4 → { A2, A3, A8 } → A5 → { A6, A7 } → Polish → A9 (needs A7's open flow) → A10 (needs A9's shared `OpenSystemFile`)
```

- A4 needs A1: its load tests need files the store names `<id>.vas`.
- A2, A3 and A8 need A4's listing of `.vas` files (and A3's and A8's tests load or save folders again).
- A5 needs `FolderOf` and `SystemFileIn` from A4.
- A6 and A7 need A5's contract and `FakeSystemSessions`; they touch different apps and can go in parallel.

## Parallel examples

- **A4:** T008, T009, T010 together (three tests, one new method), then T017 to T020 together.
- **A3:** T026 and T027 together.
- **A5:** T031 to T035 together, all in `SystemSessionsTests.cs`, each its own test.
- **A6:** T040 to T045 together (runner, lock, tree and describe tests are different files).
- **A7:** T052, T053 and T054 together (unit and headless UI).
- **After A5:** A6 (CLI) and A7 (desktop) side by side.
- **Polish:** T058, T059, T060 together.

## Implementation strategy

1. **Smallest useful increment: A1 + A4.** Core saves `<id>.vas` and loads a folder by its one
   `.vas` file. The apps still work (both pass folders), and the new file format is on disk.
2. **A2, A3, A8:** the folder check, the rename on an ID change, and the stamp guard: Core's storage
   is then done.
3. **A5:** the Api speaks files.
4. **A6, A7:** each app switches to the file; each can ship on its own once A5 is in.
5. **Polish:** test data, architecture and domain docs, full run.

## Report

- **Total tasks:** 61.
- **Per action:** A1: 4 · A4: 15 · A2: 3 · A3: 5 · A5: 9 · A6: 12 · A7: 5 · A8: 1 · Setup/Foundational: 3 · Polish: 4.
- **Tested on its own:** A1, A2, A3, A4 and A8 through integration tests on `TempFolder`s; A5 through
  Core unit tests with `FakeSystemFolderStore`; A6 through CLI unit tests with `FakeSystemSessions`; A7
  through desktop unit tests and one headless UI test.
- **Test suites with a missing or `TBD` When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:**

- C1: the flows "save-system-file" (A1, A3), "open-by-system-file" (A4, A5), "check-folder" (A2),
  "notice-saves" (A8), the three CLI flows (A6) and the two desktop flows (A7, plus "first-save",
  which has no desktop code change and is covered by A1/A2/A3). Moved A4 ahead of A2 and A3 because
  their tests load the folder back.
- C2: `SystemSessionsApi` and `ISystemSessions` got their own GREEN task (T037), and
  `SystemFileFormat` its setup task (T002); `CliText.NewSystemFolderArgument` is folded into T046's
  text updates.
- C4: T039 and T049 were missing as REFACTOR steps after the contract and CLI GREEN tasks; added.
  The `docs/cli/` update (T051) changes no behavior, so it has no RED task and ends by re-running
  `ShippedDocsTests`.
- C5: the desktop open change counts as a changed dialog, so it needs a headless UI test (T054) as
  well as a view model unit test.
