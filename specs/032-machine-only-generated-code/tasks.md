# Tasks: Keep code artifacts on this machine only (032)

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)
(D1: second folder on the store; D2: `LocalApplicationData`; D3: `code-artifacts.json` in the
artifacts folder; D4: always format version 11).

Written as the work goes (`/mich-implement`, incremental mode).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test <test project> --filter "FullyQualifiedName~<Class>[.<Test>]"` |
| Core unit suite | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Core integration suite | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests` |
| Desktop view model units | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| CLI units | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Headless UI | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites (from each suite's **When to use**): **unit** (Core classes, Domain.Common, desktop view
models, CLI output mapping), **integration** (Core `Storage/` and `Settings/` file I/O), **headless
UI** (new or changed dialogs, menu items, what the map shows). **Performance** isn't needed: opening
still reads no code, and the extra work per save is one small file. **Release** isn't needed: no
dependency changes.

---

## Phase 1: Setup

- [x] T001 Run the full suite before any change (`dotnet test VizArchitect.sln`) and note any test that
  already fails, so it isn't blamed on this work.
  - Note: all green (Core 1212, Core integration 150, desktop 1080, headless UI 340, CLI 254,
    adapters 105, desktop integration 2).

## Phase 2: Foundational (blocks every action)

The choice itself: two shared values, and the system holding one.

- [x] T002 Add `CodeArtifactsStorage` (`Machine`, `SystemFiles`) and `CodeArtifactsCarryOver` (`Move`,
  `Delete`, `Leave`) to `src/Core/VizArchitect.Domain.Common/` (no behavior yet; build only).
- [x] T003 RED (unit): in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCodeArtifactsTests.cs`,
  `New_StartsWithThisMachineOnly`, `SetCodeArtifactsStorage_ChangesTheChoice`,
  `Restore_KeepsTheSavedChoice` and `Copy_KeepsTheChoice`. Fails today: `SoftwareSystem` has no
  `CodeArtifactsStorage`, so the tests don't build.
- [x] T004 GREEN: add `CodeArtifactsStorage` (starts `Machine`), `SetCodeArtifactsStorage`, a
  `codeArtifactsStorage` parameter on `Restore` (default `SystemFiles`, for systems saved before the
  choice) and copy it in `Copy` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`,
  `SoftwareSystem.Plans.cs`).
- [x] T005 REFACTOR: tidy T004's code; re-run the Core unit suite.
  - Note: nothing to tidy (one property, one setter, one parameter).

## Phase 3: A1 The store reads and writes code artifacts in their own place (breakdown 3, 4, 4.3; D1, D3, D4)

**Goal:** `JsonSystemFolderStore` takes a `SystemPlaces` (system folder + code artifacts folder) and
routes code, flows, external packages, package groups and the last refreshed time to the code
artifacts folder. The system file records `codeArtifacts` and is written as format version 11.

**Test on its own:** the Core integration suite, with a temporary system folder and a separate
temporary code artifacts folder.

- [x] T006 Add `SystemPlaces` (`src/Core/VizArchitect.Core/Storage/SystemPlaces.cs`:
  `SystemFolder`, `ArtifactsFolder`, `IsShared`, factories `Shared(folder)` and
  `Apart(systemFolder, artifactsFolder)`), `ItemRef.TheLastRefresh`, `SystemFileDocument.CodeArtifacts`
  and `CodeArtifactsFileDocument`. Change `ISystemFolderStore.Load`, `Save` and `StampOf` to take a
  `SystemPlaces`, and move every caller and test to `SystemPlaces.Shared(folder)`, which behaves as
  today (`JsonSystemFolderStore`, `FakeSystemFolderStore`, `OpenSystem`, `SystemSessions`, the
  integration and performance tests). No behavior change; re-run the Core unit and integration
  suites.
- [x] T007 RED (integration): in
  `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreCodeArtifactsTests.cs`:
  `Save_ApartPlaces_WritesCodeFlowsPackagesAndGroupsToTheArtifactsFolderOnly`,
  `Save_ApartPlaces_WritesTheLastRefreshToCodeArtifactsJsonAndLeavesItOutOfTheSystemFile`,
  `Save_SharedPlaces_WritesTheLastRefreshIntoTheSystemFile`,
  `Save_WritesCodeArtifactsAndFormatVersion11IntoTheSystemFile`,
  `Load_ApartPlaces_ReadsCodeArtifactsFromTheArtifactsFolderAndIgnoresLeftoversInTheSystemFolder`,
  `Load_Version10SystemFile_IsThisSystemsFiles`, `StampOf_ApartPlaces_ChangesWhenTheArtifactsFolderChanges`.
  Fails today: the store routes every file to the system folder, and doesn't know `codeArtifacts`.
- [x] T008 GREEN: in `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, route code,
  flow, package, package group and `TheLastRefresh` files by `SystemPlaces`; read them from
  `ArtifactsFolder` on load; write `code-artifacts.json` (format version, system ID, last refreshed
  time) whenever an apart save writes any code artifact; write `codeArtifacts` and leave
  `lastRefreshedAt` out of the system file when apart; stamp both folders; `FormatVersion = 11`.
  - Note: `Load_Version10SystemFile_IsThisSystemsFiles` is a guard test: it already passed, since
    `Restore` defaults to This system's files. Added
    `Load_ApartPlacesWithAnEmptyArtifactsFolder_ShowsNothingGeneratedAndNeverRefreshed` (breakdown
    4.1, 4.3).
- [x] T009 REFACTOR: tidy the store's routing; re-run the Core integration suite.
  - Note: renamed the outside-file stamp helper's parameter. The three existing tests that pinned
    format version 10 now expect 11 (D4); `Save_WritesFormatVersion10` is `Save_WritesFormatVersion11`.

## Phase 4: A2 A system gets its code artifacts folder on this machine (breakdown 2, 2.1, 2.6; D2)

**Goal:** this machine keeps a list from each system file's full path to its code artifacts
folder (`code-artifacts-folders.json`), and `CodeArtifactsPlaces` works out a system's
`SystemPlaces`, picking and recording a default folder (`<root>/<id>`, then `<id>-2`, …) when a
This machine only system has none. The store can read the choice alone from a system file.

**Test on its own:** `JsonCodeArtifactsFolders` against a temporary file (integration);
`CodeArtifactsPlaces` with a fake list and disk probe (unit).

- [x] T010 RED (integration): `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonCodeArtifactsFoldersTests.cs`:
  `Get_WithNoFile_IsNull`, `Set_ThenGet_GivesTheFolder`, `Rename_MovesTheEntryToTheNewSystemFile`,
  `Remove_DropsTheEntry`, `All_ListsEveryEntry`, `Get_UnreadableFile_ThrowsIOExceptionNamingTheFile`.
  Fails today: there's no `JsonCodeArtifactsFolders`.
- [x] T011 GREEN: add `ICodeArtifactsFolders` and `JsonCodeArtifactsFolders`
  (`src/Core/VizArchitect.Core/Settings/`), `{ "folders": { "<system file>": "<folder>" } }`, written
  through `SafeFileWriter`.
- [x] T012 RED (integration): in `JsonSystemFolderStoreCodeArtifactsTests`,
  `CodeArtifactsStorageIn_ReadsTheChoiceFromTheSystemFileAlone` and
  `CodeArtifactsStorageIn_Version10File_IsThisSystemsFiles`. Fails today: the store has no
  `CodeArtifactsStorageIn`.
- [x] T013 GREEN: add `ISystemFolderStore.CodeArtifactsStorageIn(folder)` to the port, the JSON
  store and `FakeSystemFolderStore` (which answers the system put in the folder's choice).
- [x] T014 RED (unit): `tests/Core/VizArchitect.Core.Tests/Editing/CodeArtifactsPlacesTests.cs`:
  `PlacesFor_ThisSystemsFiles_IsTheSystemFolderAlone`, `PlacesFor_MachineWithAnEntry_UsesIt`,
  `PlacesFor_MachineWithNoEntry_PicksTheDefaultAndRecordsIt`,
  `ProposedFolderFor_TakenOnDiskOrInTheList_AddsANumber`, `FollowRename_MovesTheEntry`. Add
  `FakeCodeArtifactsFolders` (`tests/Core/VizArchitect.Core.Tests/Fakes/`). Fails today: there's
  no `CodeArtifactsPlaces`.
- [x] T015 GREEN: add `CodeArtifactsPlaces` (`src/Core/VizArchitect.Core/Editing/`) over
  `ICodeArtifactsFolders`, `IDiskProbe` and a root folder.
- [x] T016 RED (unit): in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/VizArchitectCoreOptionsTests.cs`,
  `CodeArtifactsFoldersFilePathInUse_IsBesideTheCodeLocationSettings`,
  `DefaultCodeArtifactsRoot_IsCodeArtifactsInLocalApplicationDataVizArchitect` and
  `CodeArtifactsRootInUse_IsTheOneSetOrTheDefault`. Fails today: the options have none of them.
- [x] T017 GREEN: `VizArchitectCoreOptions.CodeArtifactsRoot` (settable; `CodeArtifactsRootInUse()`
  falls back to `DefaultCodeArtifactsRoot()`, `<LocalApplicationData>/VizArchitect/code-artifacts`)
  and `CodeArtifactsFoldersFilePathInUse()`; `AddVizArchitectCore` registers
  `ICodeArtifactsFolders` and passes `CodeArtifactsPlaces` to the ports (`OpenSystemPorts`,
  `CorePorts.With`).
- [x] T018 REFACTOR: tidy A2's code; re-run the Core unit and integration suites.
  - Note: dropped an unused `Folders` property from `CodeArtifactsPlaces`. The
    `AddVizArchitectCoreTests` test that saves a new system now sets `CodeArtifactsRoot` to its
    temporary folder, so it never writes into the real per-user data folder.

## Phase 5: A3 Opening, reloading and saving use the system's real places (breakdown 2.2–2.5, 3.1; D1, D2)

**Goal:** a system opens with its code artifacts read from where its choice says; a reload picks
up a choice another app saved; the system folder and an apart code artifacts folder are both
watched; a new system's first save records its default folder; a save that renames the system file
moves its entry; a Refresh All writes its time with the code artifacts.

**Test on its own:** `SystemSessions` and `OpenSystem` over the fake store, list and watcher (unit).

- [x] T019 REFACTOR: the store's `CodeArtifactsStorageIn` becomes `CodeArtifactsChoiceIn`, giving
  a `CodeArtifactsChoice(SystemId, Storage)` record (`src/Core/VizArchitect.Core/Storage/`), since
  a default folder is named after the system's ID. Same tests, renamed; fake updated.
- [x] T020 RED (unit): in `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs`,
  `Open_AMachineOnlySystem_UsesItsCodeArtifactsFolderOnThisMachine`,
  `Open_AThisSystemsFilesSystem_KeepsEverythingInTheSystemFolder` and
  `CreateNew_StartsAsThisMachineOnly` (guard: already true from T004). Fails today: Open always
  uses the system folder alone.
- [x] T021 GREEN: `SystemSessions.PlacesIn(store, codeArtifactsPlaces, folder)` works out the
  places; `LoadSteady` takes the system folder and works them out on each read, and
  `StampedSystem` carries them, so a reload follows a choice another app saved. `Open` passes them
  to `OpenSystem`; `OpenSystem.UseReloaded` keeps the reloaded places.
- [x] T022 RED (unit): in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemCodeArtifactsTests.cs`,
  `New_WithAnApartArtifactsFolder_WatchesItToo`, `Save_FirstSaveOfAMachineOnlySystem_RecordsItsDefaultFolder`,
  `Save_FirstSaveOfAThisSystemsFilesSystem_KeepsEverythingInTheSystemFolder`,
  `Save_AfterTheIdChanged_MovesTheEntryToTheNewSystemFile` and
  `Reload_AfterAnotherAppSwitchedTheChoice_UsesTheNewPlaces`. `FakeSystemFolderStore.SaveCall`
  gains the places it was sent. Fails today: a first save is always shared, only the system folder
  is watched, and nothing follows a rename.
- [x] T023 GREEN: `OpenSystem` watches `Places.ArtifactsFolder` when apart; `TargetPlacesFor`
  works out a new folder's places through `CodeArtifactsPlaces`; `Save` follows a system file
  rename with `FollowRename`.
  - Note: at RED, `Reload_AfterAnotherAppSwitchedTheChoice_UsesTheNewPlaces` already passed (T021
    built it) and so did the This system's files first save (the old behavior); the other three
    failed as stated. The fake store now keeps each folder's system file name until a save
    writes the system file, as the real store does.
- [x] T024 RED (unit): `GenerateCodeChangeTests` / `CodeGenerationTests.RunAll_SetsLastRefreshedAt`
  expect `ItemRef.TheLastRefresh`, not `TheSystem`; `OpenSystemCodeArtifactsTests.Save_AfterRefreshAll_WritesTheLastRefresh`
  checks the save sends it. Fails today: a Refresh All writes the system file.
- [x] T025 GREEN: `GenerateCodeChange` writes `ItemRef.TheLastRefresh`; `OpenSystem.ExistsNow`
  treats it as always there.
- [x] T026 REFACTOR: tidy A3's code; run the Core unit and integration suites.
  - Note: moved the "watch again after a save" comment to where `Save` restarts the watch. Core
    unit 1234, Core integration 166, CLI 254 and desktop 1080 all pass; no test wrote to this
    machine's real settings folder.

## Phase 6: A1 (rest) The store checks, sizes, moves and deletes code artifacts (breakdown 1.4, 3.2, 6, 6.2)

**Goal:** the store can say whether a folder holds code artifacts (and for which system), add up
their size, move them from one folder to another, and delete them, touching only code artifact
files (`code/`, `flows/`, `external-packages/`, `package-groups/`, `code-artifacts.json`) and
removing a folder that's left empty.

**Test on its own:** the JSON store against temporary folders (integration).

- [x] T027 RED (integration): in `JsonSystemFolderStoreCodeArtifactsTests`,
  `CodeArtifactsHeldIn_AMissingOrEmptyFolder_HoldsNothing`,
  `CodeArtifactsHeldIn_AFolderWithCodeArtifacts_HoldsDataAndNamesItsSystem`,
  `CodeArtifactsSize_AddsUpOnlyTheCodeArtifactFiles`,
  `MoveCodeArtifacts_MovesEveryKindAndRemovesTheEmptiedFolder`,
  `MoveCodeArtifacts_IntoTheSystemFolder_LeavesNoCodeArtifactsJson`,
  `DeleteCodeArtifacts_AFolderApart_RemovesIt` and
  `DeleteCodeArtifacts_TheSystemFolder_KeepsTheSystemsOwnFiles`. Fails today: the store has none
  of these.
- [x] T028 GREEN: add `CodeArtifactsHeldIn`, `CodeArtifactsSize`, `MoveCodeArtifacts` and
  `DeleteCodeArtifacts` to `ISystemFolderStore`, `JsonSystemFolderStore` and
  `FakeSystemFolderStore` (which records the calls), with a `CodeArtifactsHeld(HasData,
  SavedForSystem)` record.
- [x] T029 REFACTOR: tidy; run the Core integration suite.

## Phase 7: A4 Set where a system's code artifacts are saved (breakdown 1, 1.3, 1.4, 2.2)

**Goal:** a person (or agent) can choose This machine only, with a folder, or This system's files;
the choice is unsaved work, always on the actual state (never in a plan); the API shows the
choice, this machine's folder and whether any code has been generated, says what a folder already
holds, and says what the next save would move.

**Test on its own:** the change, `OpenSystem` and `OpenSystemApi` over fakes (unit).

- [x] T030 RED (unit): `tests/Core/VizArchitect.Core.Tests/Editing/Changes/SetCodeArtifactsPlaceChangeTests.cs`:
  `ApplyTo_AnotherStorage_SetsItAndWritesTheSystemFile`, `ApplyTo_TheSameStorage_WritesNothing`,
  `New_MachineWithoutAFullPath_ThrowsDomainRuleException`; add the change to
  `ChangeSummaryCoverageTests`. Fails today: there's no `SetCodeArtifactsPlaceChange`.
- [x] T031 GREEN: add `SetCodeArtifactsPlaceChange` (`src/Core/VizArchitect.Core/Editing/Changes/`),
  summarized as the system edited.
- [x] T032 RED (unit): in `OpenSystemCodeArtifactsTests`, `CodeArtifactsFolder_NewMachineOnlySystem_IsTheDefault`,
  `CodeArtifactsFolder_AfterSetCodeArtifactsPlace_IsThePickedFolder`,
  `CodeArtifactsFolder_ThisSystemsFiles_IsNull`, `PendingCodeArtifactsMove_NothingChanged_IsNull`,
  `PendingCodeArtifactsMove_AnotherFolderPicked_GivesFromToAndWhetherFromHasData`,
  `PendingCodeArtifactsMove_ToThisSystemsFiles_MovesIntoTheSystemFolder` and
  `PendingCodeArtifactsMove_NeverSaved_IsNull`. Fails today: `OpenSystem` has none of these.
- [x] T033 GREEN: `OpenSystem.SetCodeArtifactsPlace`, `CodeArtifactsFolder`,
  `PendingCodeArtifactsMove()` (a `CodeArtifactsMove(From, To, FromHasData)` record) and
  `CodeArtifactsFolderHolds`; `CodeArtifactsPlaces.DefaultFolderFor(id)`.
- [x] T034 RED (unit): in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiCodeArtifactsTests.cs`,
  `Current_GivesTheChoiceThisMachinesFolderAndWhetherAnyCodeIsThere`,
  `SetCodeArtifactsPlace_WithAPlanOpen_ChangesTheSystemNotThePlan`,
  `CodeArtifactsFolderHolds_GivesWhatTheFolderHolds` and
  `PendingCodeArtifactsMove_GivesTheMoveTheNextSaveMakes`. Fails today: the API has none of these.
- [x] T035 GREEN: `IOpenSystem.SetCodeArtifactsPlace`, `CodeArtifactsFolderHolds`
  (`CodeArtifactsFolderCheckDto`), `PendingCodeArtifactsMove` (`CodeArtifactsMoveDto`);
  `SystemDto` gains `CodeArtifacts`, `CodeArtifactsFolder` and `HasNoCodeArtifacts`, filled by
  `SystemMapper` and `ReadSnapshot`; `FakeOpenSystem` (`tests/Apps/VizArchitect.App.Fakes`) gains them.
- [x] T036 REFACTOR: tidy A4; run the Core, CLI and desktop unit suites.
  - Note: at GREEN, `SetCodeArtifactsPlace_WithAPlanOpen_ChangesTheSystemNotThePlan` checked that
    the plan status was null, which is wrong with a plan open (the system always has a status
    then); it now checks the plan has no entries. Core unit 1251, Core integration 173, CLI 254
    and desktop 1080 pass.

## Phase 8: A5 Saving carries code artifacts over to their new place (breakdown 2.4, 2.5, 3, 3.1, 3.2, 5)

**Goal:** a save after the place changed moves, deletes or leaves the code artifacts already
there, as the person chose, before writing anything; records the new folder on this machine; and
reads the system again from the new place. A failed carry-over writes nothing.

**Test on its own:** `OpenSystem` and `OpenSystemApi` over the fake store and list (unit).

- [x] T037 RED (unit): in `OpenSystemCodeArtifactsTests`,
  `Save_MoveToAnotherFolder_MovesThemAndRemembersTheFolder`, `Save_Delete_DeletesTheOldOnes`,
  `Save_Leave_TouchesNeitherAndReadsTheNewPlace`,
  `Save_MoveToThisSystemsFiles_MovesThemIntoTheSystemFolderAndDropsTheEntry`,
  `Save_LeaveToThisSystemsFiles_KeepsTheEntry`, `Save_FirstSaveWithAPickedFolder_UsesAndRemembersIt`
  and `Save_WhenTheCarryOverFails_WritesNothing`; in `OpenSystemApiCodeArtifactsTests`,
  `Save_PassesTheCarryOver`. `FakeSystemFolderStore` gains a `MoveFailure`. Fails today: `Save`
  takes no carry-over and keeps the old places.
- [x] T038 GREEN: `OpenSystem.Save(folderPath, carryOver = Leave)` and `IOpenSystem.Save` (and
  `FakeOpenSystem`, which records the carry-over); `CodeArtifactsPlaces.Forget`.
- [x] T039 REFACTOR: tidy; run the Core unit and integration suites.
  - Note: added `tests/Core/VizArchitect.Core.IntegrationTests/ApiAdapters/CodeArtifactsPlaceFlowTests.cs`
    (real store and settings files through `AddVizArchitectCore`): a new system's first save keeps
    its code artifacts folder on this machine, and switching to This system's files with Move
    puts them in the system folder and drops the entry. Core unit 1259, Core integration 175,
    CLI and desktop unit pass.

## Phase 9: A6 Clear code artifacts off this machine (breakdown 6, 6.1, 6.2)

**Goal:** a person can see every code artifacts folder this machine keeps (system file, folder,
size, whether the system file is still there) and delete one: its code artifact files go, the
folder goes if that empties it, and the entry is dropped. A system still there is locked while
it's deleted; the open system can clear its own and is read again with a fresh default folder.

**Test on its own:** `MachineCodeArtifacts`, `MachineSettingsApi`, `OpenSystem` and
`OpenSystemApi` over fakes (unit).

- [x] T040 RED (unit): `tests/Core/VizArchitect.Core.Tests/Editing/MachineCodeArtifactsTests.cs`:
  `All_ListsEachEntryWithItsSizeAndWhetherItsSystemFileIsThere`,
  `Delete_DeletesTheCodeArtifactsAndDropsTheEntry`,
  `Delete_WhenAnotherAppHoldsTheEditLock_ThrowsAndKeepsBoth`,
  `Delete_ASystemFileThatsGone_TakesNoLock` and `Delete_NoEntry_DoesNothing`. Fails today: there's
  no `MachineCodeArtifacts`.
- [x] T041 GREEN: add `MachineCodeArtifacts` and its `MachineCodeArtifactsEntry` record
  (`src/Core/VizArchitect.Core/Editing/`).
- [x] T042 RED (unit): `MachineSettingsApiTests.CodeArtifactsFolders_GivesEachEntry` and
  `DeleteCodeArtifacts_DeletesThroughTheMachinesCodeArtifacts`; in `OpenSystemCodeArtifactsTests`,
  `DeleteMachineCodeArtifacts_DeletesThemAndStartsAFreshDefault`,
  `DeleteMachineCodeArtifacts_ThisSystemsFiles_Throws` and
  `DeleteMachineCodeArtifacts_WithUnsavedWork_Throws`; in `OpenSystemApiCodeArtifactsTests`,
  `DeleteMachineCodeArtifacts_DeletesTheOpenSystemsOwn`. Fails today: none of these exist.
- [x] T043 GREEN: `IMachineSettings.CodeArtifactsFolders` (`CodeArtifactsFolderDto`) and
  `DeleteCodeArtifacts`; `MachineSettingsApi` takes a `MachineCodeArtifacts` (registered in
  `AddVizArchitectCore` with the app's editor); `OpenSystem.DeleteMachineCodeArtifacts` and
  `IOpenSystem.DeleteMachineCodeArtifacts`; `FakeMachineSettings` and `FakeOpenSystem` gain them.
- [x] T044 REFACTOR: tidy; run the Core, CLI and desktop unit suites.
  - Note: two choices the design left open. Clearing deletes only the code artifact files, then
    the folder if that empties it, so a folder a person picked that holds other files keeps them.
    `DeleteMachineCodeArtifacts` refuses while there's unsaved work, since the system is read
    again afterwards and that work would be lost. Core unit 1270, Core integration 175, CLI 254
    and desktop 1080 pass.

## Phase 10: A7 The command line shows where code artifacts are saved (breakdown 1.2, 4)

**Goal:** `system show`, `system create` and `system edit` print `codeArtifacts` (`machine` or
`systemFiles`) and, for This machine only, `codeArtifactsFolder`; `describe` explains both.

**Test on its own:** the CLI's output mapping and `describe` over the app fakes (unit).

- [x] T045 RED (unit): `tests/Apps/VizArchitect.App.Cli.Tests/Output/OutputMapperSystemTests.cs`:
  `SystemOf_MachineOnly_PrintsTheChoiceAndThisMachinesFolder` and
  `SystemOf_ThisSystemsFiles_LeavesTheFolderOut`; in `DescribeCommandTests`,
  `Describe_SystemShowResultFields_IncludeWhereCodeArtifactsAreSaved`. Fails today:
  `SystemOutput` has neither field.
- [x] T046 GREEN: `SystemOutput`, `OutputMapper.SystemOf`, `ResultFields.System` and `CliText`
  (`SystemResult`, `CodeArtifactsField`, `CodeArtifactsFolderField`).
- [x] T047 REFACTOR: tidy; run the CLI unit suite.

## Phase 11: A8 Edit System picks where code artifacts are saved (breakdown 1, 1.1, 1.3, 2.2, 2.3)

**Goal:** Edit → Edit System… shows "Save code artifacts to..." with This machine only (and its
folder, with Browse…) or This system's files; OK sets the choice, warning first when the folder
picked already holds code artifacts.

**Test on its own:** the dialog view model over `FakeOpenSystem` and `ScriptedDialogService`
(unit); the dialog window through `AvaloniaDialogService` (headless UI).

- [x] T048 RED (unit): `OpenSystemApiCodeArtifactsTests.Current_ThisSystemsFiles_StillProposesAMachineFolder`.
  Fails today: the dialog has no folder to start with when the system is This system's files,
  since `CodeArtifactsFolder` is null then.
- [x] T049 GREEN: `SystemDto.ProposedCodeArtifactsFolder` (this machine's folder, or the default
  it would get), from `OpenSystem.ProposedCodeArtifactsFolder` through `ReadSnapshot` and
  `SystemMapper`; `FakeOpenSystem` keeps it.
  - Note: an addition to the API contract, which had no folder to fill the dialog with for This
    system's files; the design's flow says the field is always filled in.
- [x] T050 RED (unit): `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemDetailsDialogViewModelTests.cs`:
  `New_MachineOnly_StartsWithThisMachineOnlyAndItsFolder`,
  `New_ThisSystemsFiles_HidesTheFolderButFillsItIn`, `BrowseFolder_PutsThePickedFolderIn`,
  `BrowseFolder_BackingOut_KeepsTheFolder`, `Confirm_ChoiceChanged_SetsThePlace`,
  `Confirm_OnlyDetailsChanged_LeavesThePlaceAlone`, `Confirm_OnlyThePlaceChanged_LeavesTheDetailsAlone`,
  `Confirm_FolderHoldsCodeArtifacts_AsksAndStaysOpenWhenRefused` and
  `Confirm_FolderHoldsCodeArtifacts_GoesAheadWhenConfirmed`. Fails today: the dialog has none of this.
- [x] T051 GREEN: `SystemDetailsDialogViewModel` (takes `IDialogService`; `IsMachineOnly`,
  `IsSystemFiles`, `ArtifactsFolder`, `ShowsFolder`, `BrowseFolderCommand`, a check before
  `Accept`); `RuleCheckedDialogViewModel` gets an overridable check run before `Accept`;
  `IDialogService.PickCodeArtifactsFolder` (and `ScriptedDialogService`); `SystemMapViewModel`
  passes its dialogs; text in `DialogText`.
- [x] T052 RED (headless UI): in `tests/Apps/VizArchitect.App.Desktop.UiTests/SystemDetailsTests.cs`,
  `EditSystem_ShowsWhereCodeArtifactsAreSavedAndSetsTheChoice`. Fails today: Edit System opens
  the plain `ItemDetailsDialog`.
- [x] T053 GREEN: `Views/SystemDetailsDialog` (ID, name, description, the two choices, the folder
  with Browse…), mapped in `AvaloniaDialogService.CreateDialogFor` before
  `ItemDetailsDialogViewModel`; `AvaloniaDialogService.PickCodeArtifactsFolder`.
  - Note: this first skipped the warning for this system's own data; T074 and T075 put it back.
- [x] T054 REFACTOR: tidy; run the desktop unit and UI suites.

## Phase 12: A9 Save asks what happens to code artifacts that move (breakdown 2.4, 5, 5.1)

**Goal:** when a save would move the system's code artifacts and the old place holds some, File →
Save asks Move, Delete or Leave (or Cancel), naming both places, and saves with the answer.

**Test on its own:** `AppSessionViewModel` over `FakeOpenSystem` and `ScriptedDialogService`
(unit); the question window through `AvaloniaDialogService` (headless UI).

- [x] T055 RED (unit): in `AppSessionViewModelTests`, `Save_CodeArtifactsMoving_AsksAndSavesWithTheAnswer`,
  `Save_CodeArtifactsMoving_CancelKeepsTheUnsavedWork`, `Save_CodeArtifactsMovingFromAnEmptyPlace_DoesNotAsk`
  and `Save_NothingMoving_DoesNotAsk`. Fails today: Save never asks.
- [x] T056 GREEN: `IDialogService.AskCodeArtifactsCarryOver(move)` (null for Cancel, and
  `ScriptedDialogService`); `AppSessionViewModel.SaveOpenSystem` asks when the pending move's old
  place holds data; text in `DialogText`.
  - Note: the dialog service takes a `CodeArtifactsCarryOverQuestion` (both places already named
    for the user) rather than the move itself, since only the view model knows the system's
    folder, which the question calls "this system's files". The plan tests that list every call
    now list `PendingCodeArtifactsMove` before `Save`.
- [x] T057 RED (headless UI): `tests/Apps/VizArchitect.App.Desktop.UiTests/CodeArtifactsCarryOverTests.cs`,
  `AskCodeArtifactsCarryOver_NamesBothPlacesAndReturnsTheChoice` and
  `AskCodeArtifactsCarryOver_Cancel_ReturnsNull`. Fails today: there is no such window.
- [x] T058 GREEN: `Views/CodeArtifactsCarryOverDialog` and `AvaloniaDialogService.AskCodeArtifactsCarryOver`.
- [x] T059 REFACTOR: tidy; run the desktop unit and UI suites.

## Phase 13: A10 The map says when this machine has no code artifacts yet (breakdown 4.1)

**Goal:** a This machine only system with build units but no code artifacts here shows a hint
above the map with a Refresh All Code button (no button when read only).

**Test on its own:** `SystemMapViewModel` over `FakeOpenSystem` (unit); the hint bar in the
map view (headless UI).

- [x] T060 RED (unit): in `SystemMapViewModelTests`, `ShowsNoCodeArtifactsHint_MachineOnlyBuildUnitsWithoutCode_IsShown`,
  `ShowsNoCodeArtifactsHint_ThisSystemsFiles_IsHidden`, `ShowsNoCodeArtifactsHint_NoBuildUnits_IsHidden`,
  `ShowsNoCodeArtifactsHint_AfterRefreshAll_IsHidden` and
  `ShowsNoCodeArtifactsHint_ReadOnly_IsShownWithoutTheButton`. Fails today: the map has no such hint.
- [x] T061 GREEN: `SystemMapViewModel.ShowsNoCodeArtifactsHint` and `IsNoCodeArtifactsRefreshShown`,
  raised on `Changed`; `FakeOpenSystem.Current` works out `HasNoCodeArtifacts` as Core does;
  text in `MapText`.
- [x] T062 RED (headless UI): `tests/Apps/VizArchitect.App.Desktop.UiTests/NoCodeArtifactsHintTests.cs`,
  `MachineOnlySystemWithoutCode_ShowsTheHintAndItsButtonRefreshesAll`. Fails today: the map view
  has no hint bar.
- [x] T063 GREEN: the hint bar in `Views/SystemMapView.axaml`, named in `SystemMapView`.
- [x] T064 REFACTOR: tidy; run the desktop unit and UI suites.

## Phase 14: A11 Edit → Code Artifacts on This Machine… lists and clears folders (breakdown 6, 6.1, 6.2)

**Goal:** a window lists every code artifacts folder this machine keeps (system file, folder,
size, whether the system file is missing) and deletes one after asking, with or without a system
open.

**Test on its own:** `CodeArtifactsDialogViewModel` over `FakeMachineSettings` and
`FakeOpenSystem` (unit); the menu item and window (headless UI).

- [x] T065 RED (unit): `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/CodeArtifactsDialogViewModelTests.cs`:
  `Load_ListsEveryFolderWithItsSizeAndWhetherItsSystemIsMissing`, `Delete_Confirmed_DeletesAndDropsTheEntry`,
  `Delete_BackingOut_DeletesNothing`, `Delete_OpenSystem_DeletesThroughTheOpenSystem`,
  `Delete_OpenSystemWithUnsavedWork_SaysToSaveFirst`,
  `Delete_OpenSystemNowInItsFiles_DeletesTheLeftoverFolder` and
  `Delete_LockedByAnotherApp_ShowsWhyAndKeepsTheEntry`; and in `AppSessionViewModelTests`,
  `ShowCodeArtifacts_NoSystemOpen_ShowsTheDialog` and
  `ShowCodeArtifacts_ListCannotBeRead_ShowsWhy`. Fails today: there is no such dialog or command.
- [x] T066 GREEN: `CodeArtifactsDialogViewModel`, `CodeArtifactsEntryViewModel`,
  `AppSessionViewModel.ShowCodeArtifactsCommand`; text in `DialogText` and `WindowText`; `FakeMachineSettings`
  records deletes and can fail reading the list.
- [x] T067 RED (headless UI): `tests/Apps/VizArchitect.App.Desktop.UiTests/CodeArtifactsDialogTests.cs`,
  `CodeArtifactsMenuItem_WorksWithNoSystemOpen` and `CodeArtifactsDialog_ListsFoldersAndDeletesOne`.
  Fails today: no menu item, no window.
- [x] T068 GREEN: the Edit menu item, `Views/CodeArtifactsDialog`, and its mapping in
  `AvaloniaDialogService.CreateDialogFor`.
- [x] T069 REFACTOR: tidy; run the desktop unit and UI suites.

## Phase 15: Polish

- [x] T070 Run the whole build and every default test suite; fix anything that fails.
- [x] T071 Update `docs/architecture/` per `architecture/doc-changes.md`, adjusted where the built
  code differs from it.
- [x] T072 Update `docs/cli/commands.md` and `docs/cli/vizarchitect.1` for `system show`.
- [x] T073 Update `docs/domain/`: the new concepts Code Artifacts Storage and Code Artifacts Folder,
  the six redefined concepts, `README.md` and `ontology.ttl`.
- [x] T074 RED (unit): `SystemDetailsDialogViewModelTests.Confirm_FolderHoldsThisSystemsOwnCodeArtifacts_StillAsks`.
  Fails today: the dialog skips the warning for this system's own data, but breakdown 2.3 and 2.6
  warn for any folder that holds data, and Move replaces what's there.
- [x] T075 GREEN: `SystemDetailsDialogViewModel.IsReadyToAccept` always asks; the question says the
  data is read as this system's, and replaced by Move.
- [x] T076 RED (unit): in `SystemDetailsDialogViewModelTests`, `Confirm_DetailsRefused_LeavesThePlaceAlone`
  and `Confirm_FolderIsNotAFullPath_ChangesNothing`. The first fails today: the place is set before
  the details are refused, and stays after Cancel.
- [x] T077 GREEN: `Accept` checks the folder first, then edits the details, then sets the place.
- [x] T078 RED (unit): `VizArchitectCoreOptionsTests.DefaultPaths_WhenThePerUserFoldersDoNotExistYet_AreStillFullPaths`.
  Fails today: on Linux with no `~/.local/share`, the default folder is a relative path, so code
  artifacts land wherever the app was started from.
- [x] T079 GREEN: `VizArchitectCoreOptions` asks for the per-user folders without checking they exist.
- [x] T080 The release tests run the published app with its per-user folders in the test's own
  temporary folder, since `system create` now records a default folder on the machine.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite.

**Fixed while checking:**

- C3: Edit System skipped the warning for a folder holding this system's own code artifacts, which
  breakdown 2.3 and 2.6 don't allow (T074, T075).
- C4: a refused ID or name left the place change behind (T076, T077), and the default folder was a
  relative path on a Linux machine without `~/.local/share` (T078, T079). None needed a refactor
  after its GREEN.
- C5: no new release or performance test is called for. The release tests were isolated from the
  machine's own folders (T080).
