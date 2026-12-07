# Tasks: Request 017, Keep plans outside the system folder

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md)
(D1: plans keyed by their file place; D2: Core records recent plans; D3: named pipe handover;
D4: a `plan` command group).

## Test commands

Run from the repository root.

| What | Command |
|---|---|
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Core integration tests | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Desktop integration tests (new) | `dotnet test tests/Apps/VizArchitect.App.Desktop.IntegrationTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| CLI unit tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Suites used (from each suite's **When to use**):

- **Unit:** domain rules, changes, `OpenSystem`, `SystemSessions` and the API adapters in Core;
  desktop view models; CLI commands, options and output mapping.
- **Integration:** the store's plan file reads and writes, `JsonRecentPlans`, the folder watcher
  and the stamp (Core `Storage/` and `Settings/`); the named pipe, in a new desktop integration
  project.
- **Headless UI:** one test per user action that adds or changes a menu item or a dialog: Save
  As, New Plan's Save to…, Open Plan's Browse… and recent plans, and the which-system dialog.
- **Performance:** not used. Opening a system reads at most 10 more small files, and no map read
  changes.

---

## Phase 1: Setup

- [x] T001 Create the test project `tests/Apps/VizArchitect.App.Desktop.IntegrationTests/VizArchitect.App.Desktop.IntegrationTests.csproj` (xUnit, referencing `src/Apps/VizArchitect.App.Desktop`), modeled on `tests/Core/VizArchitect.Core.IntegrationTests/*.csproj`, and add it to `VizArchitect.sln`. Run `dotnet build VizArchitect.sln`.

## Phase 2: Foundational: plans keyed by their place (D1)

Every action names plans by place. This phase changes the key without changing where files go:
every plan is still in the plans folder as `<id>.vap`.

### Core.Api shapes

- [x] T002 [P] Add `PlanRef` (`src/Core/VizArchitect.Core.Api/PlanRef.cs`): `readonly record struct PlanRef(string? PlansFolderFileName, string? FilePath)` with `ForPlansFolder(string fileName)` and `ForFile(string fullPath)`, documented.
- [x] T003 [P] RED (unit): `PlanFileFormatTests.FileFor_APathEndingInVap_IsThatFile` and `FileFor_AnyOtherPath_IsIdVapInThatFolder` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/PlanFileFormatTests.cs`. They should fail today because `PlanFileFormat.FileFor` doesn't exist (compile error).
- [x] T004 GREEN: Add `FileFor(string place, ItemId id)` and `IsPlanFile(string path)` to `src/Core/VizArchitect.Core.Api/PlanFileFormat.cs` (request OQ5, OQ20).
- [x] T005 Add `Ref PlanRef`, `FilePath string?` and `IsRecent bool = false` to `PlanDto` (`src/Core/VizArchitect.Core.Api/PlanDto.cs`), documented. Re-key `IOpenSystem` (`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`): `OpenPlan(PlanRef)`, `EditPlan(PlanRef, …)`, `DeletePlan(PlanRef)`, add `PlanRef? OpenPlanRef`, and `string? filePath = null` on `StartPlan`. Keep `OpenPlanId`. Update the docs on each member.

### Domain and Core

- [x] T006 [P] RED (unit): `PlanPlaceTests.InPlansFolder_EqualsTheSameFileName` and `AtFile_IsNotInThePlansFolder` in `tests/Core/VizArchitect.Core.Tests/Planning/PlanPlaceTests.cs`. They should fail today because `PlanPlace` doesn't exist (compile error).
- [x] T007 GREEN: Add `PlanPlace` (`src/Core/VizArchitect.Core/Planning/PlanPlace.cs`): `InPlansFolder(fileName)`, `AtFile(fullPath)`, `FileName`, `FilePath`, `IsInPlansFolder`, value equality. Add `Place` and `WithPlace` to `Plan` (`src/Core/VizArchitect.Core/Planning/Plan.cs`).
- [x] T008 RED (unit): `SoftwareSystemPlanTests.AddPlan_SameIdAtAFileOutsideThePlansFolder_IsAllowed` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemPlanTests.cs`. It should fail today because IDs must be unique among all of a system's plans.
- [x] T009 [P] RED (unit): `SoftwareSystemPlanTests.AddPlan_SameIdInThePlansFolder_IsRefusedNamingThePlan`. Guard test: today's rule already refuses it. Write it to keep that behavior.
- [x] T010 GREEN: In `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs`, find plans by place (`PlanAt`), take a place in `AddPlan`, `EditPlan`, `RemovePlan` and `SetPlanEntries`, and check ID uniqueness only among plans whose place is in the plans folder (request OQ16, OQ24). `PlanIdTakenReasonFormat` names the other plan's file.
- [x] T011 RED (unit): `PlanChangeTests.EditPlanChange_FileNamedAfterTheOldId_IsRenamed` and `EditPlanChange_FileNamedSomethingElse_KeepsItsName` in `tests/Core/VizArchitect.Core.Tests/Editing/Changes/PlanChangeTests.cs`. The second should fail today because an ID change always deletes `<old id>.vap` and writes `<new id>.vap`.
- [x] T012 GREEN: Key `StartPlanChange`, `EditPlanChange`, `DeletePlanChange`, `SetPlanEntryChange` and `RevertPlanItemChange` (`src/Core/VizArchitect.Core/Editing/Changes/`) by `PlanPlace`. Change `ItemRef.ForPlan` (`src/Core/VizArchitect.Core/Storage/ItemRef.cs`) to take a `PlanPlace`. `EditPlanChange` renames the file only if its name is `<old id>.vap` (request OQ15).
- [x] T013 Key `OpenSystem`'s open plan by place (`OpenPlanPlace`, `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`: `OpenPlan`, `FollowOpenPlan`, `RaiseChanged`, `ExistsNow`). Map `PlanRef` ↔ `PlanPlace` in `PlanMapper` (`src/Core/VizArchitect.Core/ApiAdapters/PlanMapper.cs`) and re-key `OpenSystemApi` (`src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`). Update `FakeSystemFolderStore` (`tests/Core/VizArchitect.Core.Tests/Fakes/FakeSystemFolderStore.cs`) and the existing Core unit tests to the new keys.
- [x] T014 RED (integration): `JsonSystemFolderStorePlanTests.Load_APlanFileNamedOtherThanItsId_LoadsWithThatName` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStorePlanTests.cs`, replacing `Load_APlanFileWhoseNameDoesNotMatchItsId_*`. It should fail today because `LoadPlans` refuses a name that isn't `<id>.vap`.
- [x] T015 GREEN: In `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, `LoadPlans` gives each plan `PlanPlace.InPlansFolder(fileName)` and accepts any name; `FilePathOf` uses the plan's place.
- [x] T016 REFACTOR: Tidy the place handling in `SoftwareSystem.Plans.cs`, the plan changes and `JsonSystemFolderStore.cs` (no duplicated "plans folder or file" branching; one helper on `PlanPlace`). Run the Core unit and integration suites.

### Apps and fakes move to `PlanRef`

- [x] T017 Re-key the app fakes: `FakeOpenSystem.Plans.cs` (`tests/Apps/VizArchitect.App.Fakes/`), with `Plans` giving each plan a `Ref` (plans folder, `<id>.vap`) and `OpenPlanRef`, and `OpenPlan`, `EditPlan` and `DeletePlan` taking `PlanRef`.
- [x] T018 [P] Move the desktop app to `PlanRef`: `MainWindowViewModel.cs`, `SystemMapViewModel.cs`, `PlanDialogViewModel.cs`, `PlanChangesViewModel.cs`, `PlanItemDetailsViewModel.cs`, `PaletteViewModel.cs`, `MapLevelViewModel.cs`, `CodeLevelViewModel.cs`, `ComponentLevelViewModel.cs`, `MethodFlowLevelViewModel.cs`, `BuildUnitDialogViewModel.cs` (`src/Apps/VizArchitect.App.Desktop/ViewModels/`), and their tests in `tests/Apps/VizArchitect.App.Desktop.Tests/` and `.UiTests/`.
- [x] T019 [P] Move the CLI to `PlanRef`: `SystemFolderRunner.cs` (`OpenPlan` with the plans-folder plan whose ID matches), `PlanEdit.cs`, `OutputMapper.cs` (`src/Apps/VizArchitect.App.Cli/`), and their tests.
- [x] T020 Run the full suite (`dotnet test VizArchitect.sln`). Apart from the new tests above, nothing should change.

---

## Phase 3: A1, write a plan file anywhere (Core) [core/flows/write-plan-file.md]

**Goal:** a plan can be started at a file anywhere, its pointer is always relative to its file and
names the saving system, and renaming the system rewrites every loaded plan (request 1.1, 1.3,
1.5, 2, 4.1–4.3).

**Test on its own:** Core unit tests on `OpenSystem` with `FakeSystemFolderStore`, plus
integration tests on `JsonSystemFolderStore` in a temp folder.

- [x] T021 [A1] RED (unit): `OpenSystemPlanTests.StartPlan_WithAFilePath_SavesThePlanAtThatFile` in `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemPlanTests.cs`. It should fail today because `StartPlan` ignores `filePath` and always uses the plans folder.
- [x] T022 [A1] GREEN: Pass `filePath` through `OpenSystemApi.StartPlan` into `StartPlanChange`: `PlanPlace.AtFile(full path)` when given, else `InPlansFolder(id + ".vap")`.
- [x] T023 [P] [A1] RED (integration): `JsonSystemFolderStorePlanTests.Save_APlanAtAFileElsewhere_WritesThereWithARelativePointer`. It should fail today because `SerializeItem` always writes `"../<id>.vas"`.
- [x] T024 [P] [A1] RED (integration): `JsonSystemFolderStorePlanTests.Save_APlanOpenedFromAnotherSystem_PointsToTheSavingSystem` (request OQ10). It should fail today for the same reason, since the pointer isn't worked out from the plan file's place.
- [x] T025 [A1] GREEN: In `JsonSystemFolderStore.SerializeItem`, write the pointer as `Path.GetRelativePath(planFileFolder, this system's .vas path)`.
- [x] T026 [A1] RED (integration): `JsonSystemFolderStorePlanTests.Save_TheSystemUnderANewId_RewritesAPlanFileElsewhere`. It should fail today because `RewritePlanFiles` only reaches plans in `plans/`.
- [x] T027 [A1] GREEN: `RewritePlanFiles` rewrites every plan in the system, at its place.
- [x] T028 [P] [A1] RED (unit): `OpenSystemPlanTests.StartPlan_SameIdInThePlansFolder_IsRefused` (request OQ24). Guard test, if T010 already refuses it; write it to pin the message.
- [x] T029 [A1] REFACTOR: Tidy `JsonSystemFolderStore` (pointer and path helpers in one place). Run the Core unit and integration suites.

## Phase 4: A2, read a plan file and open it against a system (Core) [core/flows/open-plan-file.md]

**Goal:** `PlanFileOf` reports a missing system instead of throwing, and `OpenPlanFile` loads a
`.vap` against the open system and opens it (request 3.1, 3.2, 3.4).

**Test on its own:** Core unit tests on `OpenSystemApi` and `SystemSessionsApi` with
`FakeSystemFolderStore`, and integration tests for `LoadPlanFile` and `PlanFileOf`.

- [x] T030 [A2] RED (integration): `JsonSystemFolderStorePlanTests.PlanFileOf_SystemFileMissing_SaysNotFoundWithItsPath`, replacing the test that expects a throw. It should fail today because `PlanFileOf` throws `NoSuchSystemFileMessageFormat`.
- [x] T031 [A2] GREEN: `SavedPlanFile` and `PlanFileDto` (`src/Core/VizArchitect.Core/Storage/SavedPlanFile.cs`, `src/Core/VizArchitect.Core.Api/PlanFileDto.cs`) gain `Title` and `IsSystemFileFound`. `PlanFileOf` fills them in and no longer throws for a missing `.vas`. Update `SystemSessionsApi` and `FakeSystemSessions.PutPlanFile` (`tests/Apps/VizArchitect.App.Fakes/FakeSystemSessions.cs`).
- [x] T032 [P] [A2] RED (integration): `JsonSystemFolderStorePlanTests.LoadPlanFile_AFileElsewhere_GivesThePlanAtThatPlace`. It should fail today because `LoadPlanFile` doesn't exist (compile error).
- [x] T033 [A2] GREEN: Add `Task<Plan> LoadPlanFile(string path)` to `ISystemFolderStore` and `JsonSystemFolderStore`, and to `FakeSystemFolderStore`.
- [x] T034 [A2] RED (unit): `OpenSystemApiPlanTests.OpenPlanFile_AFileElsewhere_AttachesAndOpensIt` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`. It should fail today because `OpenPlanFile` doesn't exist (compile error).
- [x] T035 [P] [A2] RED (unit): `OpenSystemApiPlanTests.OpenPlanFile_AFileInThisSystemsPlansFolder_OpensThatPlan` and `OpenPlanFile_SameIdAsAFolderPlan_ListsBoth`. They should fail for the same reason.
- [x] T036 [A2] GREEN: Add `SoftwareSystem.AttachPlan(plan)` (no ID check) and `OpenSystem.OpenPlanFile(path)` per the flow (plans folder → `OpenPlan`; already listed → `OpenPlan`; else `LoadPlanFile` + attach). Expose it as `IOpenSystem.OpenPlanFile`, and add it to `FakeOpenSystem.Plans.cs`.
- [x] T037 [A2] REFACTOR: Tidy `OpenSystem.OpenPlanFile` and the "is this in the plans folder" check (one helper). Run the Core unit and integration suites.

## Phase 5: A3, recent plans (Core) [core/flows/load-plans-and-recents.md]

**Goal:** Core notes a plan file outside a plans folder in `recent-plans.json` when it's opened,
started or saved there, lists the 10 newest that exist after the folder's plans, and drops gone
or unreadable ones (D2; request 3.3, OQ13, OQ21, OQ22).

**Test on its own:** integration tests on `JsonRecentPlans` in a temp folder, and Core unit tests
on `SystemSessions` / `OpenSystem` with a `FakeRecentPlans`.

- [x] T038 [A3] RED (integration): `JsonRecentPlansTests.Note_KeepsTheTenNewestPerSystem` and `Note_AFileAlreadyListed_MovesItToTheFront` in `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonRecentPlansTests.cs`. They should fail today because `JsonRecentPlans` doesn't exist (compile error).
- [x] T039 [P] [A3] RED (integration): `JsonRecentPlansTests.For_AMissingSettingsFile_IsEmpty` and `Forget_RemovesTheFile`.
- [x] T040 [A3] GREEN: Add `IRecentPlans` (`src/Core/VizArchitect.Core/Settings/IRecentPlans.cs`) and `JsonRecentPlans` (`src/Core/VizArchitect.Core/Settings/JsonRecentPlans.cs`), keyed by full system file path, written with `SafeFileWriter`, as `JsonCodeEditorSettings` is. Add `RecentPlansFilePath` to `VizArchitectCoreOptions` (`recent-plans.json` beside `code-editor.json`), register it in `ServiceCollectionExtensions`, and add it to `OpenSystemPorts`.
- [x] T041 [A3] REFACTOR: Share the read-modify-write code of `JsonRecentPlans` and `JsonCodeEditorSettings` only if it removes real duplication. Run the integration suite.
- [x] T042 [A3] RED (unit): `SystemSessionsTests.Open_AttachesTheRecentPlansThatExist_AfterTheFolderPlans` in `tests/Core/VizArchitect.Core.Tests/Editing/SystemSessionsTests.cs`, with a new `FakeRecentPlans` (`tests/Core/VizArchitect.Core.Tests/Fakes/FakeRecentPlans.cs`). It should fail today because `Open` doesn't read recent plans.
- [x] T043 [P] [A3] RED (unit): `SystemSessionsTests.Open_ARecentPlanThatCantBeRead_IsForgotten`. It should fail for the same reason.
- [x] T044 [A3] GREEN: `SystemSessions.Open` (and `LoadSteady`'s reloads) attach each recent plan that loads, and `Forget` the ones that don't. `PlanMapper` sets `PlanDto.IsRecent` for attached plans outside a plans folder; `Plans` lists folder plans by created date, then recent newest first.
- [x] T045 [A3] RED (unit): `OpenSystemPlanTests.OpenPlanFile_Elsewhere_IsNotedAsRecent` and `Save_APlanStartedElsewhere_IsNotedAsRecent`. They should fail today because nothing calls `IRecentPlans.Note`.
- [x] T046 [A3] GREEN: `OpenSystem` calls `Note` after `OpenPlanFile` and after each save that writes a plan outside a plans folder.
- [x] T047 [A3] RED (unit): `OpenSystemPlanTests.SettingsFolderTouched_RecentPlansChanged_ReloadsTheList`. It should fail today because only the code location is reread when the settings folder changes.
- [x] T048 [A3] GREEN: `OnSettingsTouched` also rereads the recent list and, when it changed and `CanReload`, reloads steady.
- [x] T049 [A3] REFACTOR: Tidy the recent-plan code in `SystemSessions` and `OpenSystem`. Run the Core unit suite.

## Phase 6: A4, delete a plan wherever it is (Core) [core/flows/delete-plan.md]

**Goal:** deleting a plan deletes its file at its place and forgets it from the recent list
(request 4.4, OQ17).

**Test on its own:** a Core integration test on the store and a unit test on `OpenSystem`.

- [x] T050 [A4] RED (integration): `JsonSystemFolderStorePlanTests.Save_DeleteAPlanElsewhere_RemovesThatFileOnly`. It should fail today if `FilesToDelete` for a plan still resolves to `plans/<id>.vap`. If T012 and T015 already handle it, this is a guard test.
- [x] T051 [A4] RED (unit): `OpenSystemPlanTests.DeletePlan_Elsewhere_ForgetsItFromRecent`. It should fail today because nothing calls `IRecentPlans.Forget`.
- [x] T052 [A4] GREEN: `OpenSystem` calls `Forget` after a save that deleted a plan outside a plans folder.
- [x] T053 [A4] REFACTOR: Fold the note and forget calls after a save into one step. Run the Core unit suite.

## Phase 7: A5, Save As (Core, then desktop) [core/flows/write-plan-file.md, desktop/flows/save-plan-as.md]

**Goal:** File → Save As… (Cmd+Alt+S, only while a plan is open) writes all unsaved work, with
the open plan at a picked file. The old file stays as last saved (request 1.2, OQ3, OQ4).

**Test on its own:** Core unit tests for `SavePlanAs`, desktop view model tests with
`ScriptedDialogService`, and one headless UI test for the menu and shortcut.

- [x] T054 [A5] RED (unit): `OpenSystemPlanTests.SavePlanAs_WritesThePlanAtTheNewFile_AndKeepsTheOldFile`. It should fail today because `SavePlanAs` doesn't exist (compile error).
- [x] T055 [P] [A5] RED (unit): `OpenSystemPlanTests.SavePlanAs_IntoThePlansFolderNextToTheSameId_IsRefused`. It should fail for the same reason.
- [x] T056 [A5] GREEN: Add `MovePlanChange` (`src/Core/VizArchitect.Core/Editing/Changes/MovePlanChange.cs`: plan → new place, writes the new place, deletes nothing) and `SoftwareSystem.MovePlan`. Add `OpenSystem.SavePlanAs(path, folderPath)`: apply the move, `Save(folderPath)`, then reload steady with the moved plan open. Expose it as `IOpenSystem.SavePlanAs`, and add it to `FakeOpenSystem` (recording the path in `SavedPlanAs`).
- [x] T057 [A5] REFACTOR: Tidy `SavePlanAs` alongside `Save`. Run the Core unit suite.
- [x] T058 [A5] RED (unit): `MainWindowViewModelPlanTests.SavePlanAs_PicksAFileThenSavesThere` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelPlanTests.cs`. It should fail today because `SavePlanAsCommand` and `PickPlanFileToSave` don't exist (compile error).
- [x] T059 [P] [A5] RED (unit): `MainWindowViewModelPlanTests.SavePlanAs_BackedOut_SavesNothing`, `SavePlanAs_NeverSavedSystem_AsksForAFolderFirst`, `SavePlanAs_OnlyWithAPlanOpen` and `SavePlanAs_Refused_ShowsTheMessageAndKeepsUnsavedWork`.
- [x] T060 [A5] GREEN: Add `PickPlanFileToSave(string suggestedName, string? startFolder)` to `IDialogService`, `AvaloniaDialogService` (`SaveFilePickerAsync`, `.vap` filter, `DialogText.PickPlanFileToSaveTitle`, `PlanFileTypeName`) and `ScriptedDialogService` (`AnswerPlanFileToSave`). Add `SavePlanAsCommand` to `MainWindowViewModel` (CanExecute: a plan is open, not generating, not read only; listed in the `Map` property's `NotifyCanExecuteChangedFor`), following the flow.
- [x] T061 [A5] RED (headless UI): `KeyboardTests.CommandAltS_WithAPlanOpen_SavesThePlanAs` in `tests/Apps/VizArchitect.App.Desktop.UiTests/KeyboardTests.cs` (use `PressCommandKey` with `RawInputModifiers.Alt`), and `PlanTests.FileMenu_SaveAs_ShowsOnlyWhileAPlanIsOpen` in `PlanTests.cs`. They should fail today because the menu item doesn't exist.
- [x] T062 [A5] GREEN: Add `SavePlanAsMenuItem` to the File menu in `Views/MainWindow.axaml` (`WindowText.SavePlanAs` = "Save _As…", visible while a plan is open), expose `SavePlanAsMenuItemName`, and set Command+Alt+S in `SetMenuShortcuts` (`Views/MainWindow.axaml.cs`).
- [x] T063 [A5] REFACTOR: Share the "pick a folder if never saved" step between Save and Save As in `MainWindowViewModel`. Run the desktop unit and headless UI suites.

## Phase 8: A6, reload when another app changes the open plan's file (Core) [core/flows/reload-plan-file.md]

**Goal:** the open plan's file outside the folder is watched and stamped, and a change by another
app reloads under the usual rule (request 4.6, OQ18).

**Test on its own:** integration tests on the watcher and the stamp, and a Core unit test with
`FakeFolderWatcher`.

- [x] T064 [A6] RED (integration): `FileSystemFolderWatcherTests.WatchFile_TheFileChanges_CallsBackOnce` and `WatchFile_AnotherFileInTheFolderChanges_DoesNotCallBack` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/FileSystemFolderWatcherTests.cs`. They should fail today because `WatchFile` doesn't exist (compile error).
- [x] T065 [A6] GREEN: Add `IDisposable WatchFile(string filePath, Action touched)` to `IFolderWatcher` and `FileSystemFolderWatcher` (filter on the file name, no subfolders, same 300 ms quiet period). Add it to `FakeFolderWatcher` (`tests/Core/VizArchitect.Core.Tests/Fakes/FakeFolderWatcher.cs`).
- [x] T066 [P] [A6] RED (integration): `JsonSystemFolderStoreStampTests.StampOf_WithAPlanFileElsewhere_ChangesWhenThatFileChanges` in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreStampTests.cs`. It should fail today because `StampOf` takes only a folder.
- [x] T067 [A6] GREEN: `StampOf(folderPath, IReadOnlyCollection<string> planFiles)` in `ISystemFolderStore` / `JsonSystemFolderStore` / `FakeSystemFolderStore`.
- [x] T068 [A6] RED (unit): `OpenSystemPlanTests.OpenPlanFileElsewhere_FileTouchedByAnotherApp_Reloads` and `OpenAnotherPlan_StopsWatchingTheOldFile`. They should fail today because `OpenSystem` watches only its folder.
- [x] T069 [A6] GREEN: `OpenSystem` watches the open plan's file when it's outside the folder (moving the watch on each open), and passes it to `StampOf` in `ReloadIfFolderChanged` and `Save`.
- [x] T070 [A6] REFACTOR: Tidy the watch handling in `OpenSystem` (one place that starts and stops both watches). Run the Core unit and integration suites.

## Phase 9: A7, copy a plan (Core) [core/flows/copy-plan.md]

**Goal:** `CopyPlan` writes a copy with the same ID whose pointer still finds the same system. It
refuses an existing file without `overwrite`, or a same-ID clash in that system's plans folder,
and never takes the edit lock (request 1.4, 1.5, OQ6–OQ8, OQ24).

**Test on its own:** integration tests on the store, and a Core unit test on
`SystemSessionsApi.CopyPlan` with `FakeSystemFolderStore` and `FakeRecentPlans`.

- [x] T071 [A7] RED (integration): `JsonSystemFolderStorePlanTests.CopyPlanFile_ToAnotherFolder_RewritesThePointerAndKeepsTheId`. It should fail today because `CopyPlanFile` doesn't exist (compile error).
- [x] T072 [P] [A7] RED (integration): `JsonSystemFolderStorePlanTests.CopyPlanFile_FileAlreadyThere_IsRefusedWithoutOverwrite` and `CopyPlanFile_WithOverwrite_ReplacesIt`, and `PlanIdsIn_ListsTheIdsAndFilesInAPlansFolder`.
- [x] T073 [A7] GREEN: Add `CopyPlanFile(source, target, overwrite)` and `PlanIdsIn(plansFolder)` to `ISystemFolderStore`, `JsonSystemFolderStore` (through `SafeFileWriter`) and `FakeSystemFolderStore`.
- [x] T074 [A7] RED (unit): `SystemSessionsApiTests.CopyPlan_IntoThePlansFolderNextToTheSameId_IsRefused`, `CopyPlan_ToAFolder_NamesTheFileAfterTheId` and `CopyPlan_Elsewhere_IsNotedAsRecent` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/SystemSessionsApiTests.cs`. They should fail today because `CopyPlan` doesn't exist (compile error).
- [x] T075 [A7] GREEN: Add `SystemSessions.CopyPlan` per the flow, exposed as `ISystemSessions.CopyPlan` through `SystemSessionsApi`, and add it to `FakeSystemSessions` (recording copies).
- [x] T076 [A7] REFACTOR: Tidy `CopyPlan` (target and clash checks as named steps). Run the Core unit and integration suites.

## Phase 10: A8, run a CLI command under a plan named by ID or file [cli/flows/run-under-plan-file.md]

**Goal:** `--plan` and `VIZARCHITECT_PLAN` take an ID or a `.vap` path. With a path and no
`--system`, the system is the plan's pointer. Answers carry `planFile` (request 3.4, OQ14).

**Test on its own:** CLI unit tests with `FakeSystemSessions` and `FakeOpenSystem`.

- [x] T077 [A8] RED (unit): `PlanChoiceTests.From_AValueEndingInVap_IsAFile` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/PlanChoiceTests.cs`. It should fail today because `PlanChoice.From` returns a string, not a `PlanArgument`.
- [x] T078 [A8] GREEN: Add `PlanArgument` (`src/Apps/VizArchitect.App.Cli/Running/PlanArgument.cs`: `Text`, `IsFile`, `FullPath(workingFolder)`, `Id`). `PlanChoice.From` returns it, and `CommandCall.PlanId` becomes `Plan`.
- [x] T079 [A8] RED (unit): `SystemFolderRunnerTests.Read_WithAPlanFileAndNoSystem_OpensThePlansSystemThenThePlanFile` and `Read_WithAPlanFileWhoseSystemIsMissing_FailsAsFolder` in `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs`. They should fail today because a plan is always an ID.
- [x] T080 [P] [A8] RED (unit): `SystemFolderRunnerTests.Read_WithAPlanId_OpensThePlansFolderPlanWithThatId` (guard test after T019) and `Read_UnderAPlan_AnswersWithPlanFile`. The second should fail because the answer has no `planFile`.
- [x] T081 [A8] GREEN: `SystemFolderRunner.SystemFilePathOf` uses `PlanFileOf` for a file plan with no `--system` (refusing a missing system as `folder`). Add `OpenPlanIn` (`OpenPlanFile`, or `OpenPlan` with the plans-folder plan's `PlanRef`). Add `planFile` to the answer (`AnswerWriter` / the answer record) and to `ResultFields.PlanFields`, with the texts in `CliText`.
- [x] T082 [A8] REFACTOR: Tidy `SystemFolderRunner` (one place that turns a `PlanArgument` into an open plan). Run the CLI unit suite.

## Phase 11: A9, the CLI `plan` group (D4) [cli/flows/plan-list-and-show.md, plan-start.md, plan-edit-remove-revert.md, plan-copy.md]

**Goal:** `plan list`, `plan show`, `plan start` (`--path`), `plan edit`, `plan remove`,
`plan copy` and `plan revert` replace the plan options of `system edit`, the plan parts of
`system show`, and `system revert` (request 5, OQ26).

**Test on its own:** CLI unit tests in a new `PlanCommandsTests`, run through `CliRun`.

- [x] T083 [A9] RED (unit): `PlanCommandsTests.List_GivesFolderPlansThenRecentWithFileAndRecent` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/PlanCommandsTests.cs`. It should fail today because there's no `plan` group (usage failure).
- [x] T084 [A9] GREEN: Add `PlanCommands` (`src/Apps/VizArchitect.App.Cli/Commands/PlanCommands.cs`) with `list`, added in `CommandTree`. Add `PlanListOutput` (`src/Apps/VizArchitect.App.Cli/Output/PlanListOutput.cs`, replacing `PlanSummaryOutput`), `OutputMapper.PlanListOf`, the `CliText` texts and `ResultFields`.
- [x] T085 [A9] RED (unit): `PlanCommandsTests.Show_APlanByIdOrFile_GivesItsDetailsAndChangeTree` and `Show_WithPlanOptionToo_IsAUsageError`. They should fail today because there's no `plan show`.
- [x] T086 [A9] GREEN: Add `plan show` with `PlanShowOutput` (`src/Apps/VizArchitect.App.Cli/Output/PlanShowOutput.cs`) and `OutputMapper.PlanShowOf` (moving the change tree mapping from `SystemShowOf`). The group's first argument becomes `CommandCall.Plan`, and `CliOptions.MisuseOf` reports `--plan` given as well.
- [x] T087 [A9] RED (unit): `PlanCommandsTests.Start_WithAPathFolder_WritesIdVapThere`, `Start_WithAPathVap_WritesThatFile`, `Start_WithoutPath_UsesThePlansFolder` and `Start_IgnoresVizarchitectPlan`. They should fail today because there's no `plan start`.
- [x] T088 [A9] GREEN: Add `plan start` (`--title`, `--description`, `--link`, `--path`, `--session`) through `runner.Change` with no plan open first. Make `PlanOptions` and `PlanEdit` unprefixed, with `PlanEdit.Start` passing `PlanFileFormat.FileFor(full path, id)`. Add `Title`, `NewId` and `Path` to `OptionNames`.
- [x] T089 [A9] RED (unit): `PlanCommandsTests.Edit_NewIdAndTitle_EditsThePlan`, `Edit_WithNoOption_IsAUsageError`, `Remove_DeletesThePlan` and `Revert_DropsEveryChange`. They should fail today because there's no `plan edit`, `remove` or `revert`.
- [x] T090 [A9] GREEN: Add `plan edit`, `plan remove` and `plan revert` through `runner.Change` with the plan from the first argument (`EditPlan` / `DeletePlan` with `OpenPlanRef`; revert as `system revert` did).
- [x] T091 [A9] RED (unit): `PlanCommandsTests.Copy_ByIdToAFolder_CopiesAndAnswersWithTheCopy`, `Copy_ByFile_NeedsNoSystem`, `Copy_FileExists_FailsAsRuleUnlessOverwrite` and `Copy_TakesNoEditLock`. They should fail today because there's no `plan copy`.
- [x] T092 [A9] GREEN: Add `plan copy <plan> <target> [--overwrite]` per the flow (`runner.Run` for a file, `runner.Read` to find an ID's file), with `CopiedPlanOutput` (`src/Apps/VizArchitect.App.Cli/Output/CopiedPlanOutput.cs`) and `OptionNames.Overwrite`.
- [x] T093 [A9] RED (unit): `SystemCommandsTests.Edit_StartPlanOption_IsNoLongerKnown` and `Show_HasNoPlansPlanOrChanges` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/SystemCommandsTests.cs`, and `Revert_IsNoLongerKnown`. They should fail today because the old forms still exist.
- [x] T094 [A9] GREEN: Remove the plan options from `system edit`, the plan parts from `SystemShowOf` / `SystemOutput`, and `system revert` (`SystemCommands.cs`, `OutputMapper.cs`, `SystemOutput.cs`, `CliText.cs`, `ResultFields.cs`). Move or delete `SystemCommandsPlanTests.cs`, and remove the plan option names no longer used (`OptionNames.StartPlan`, …).
- [x] T095 [A9] RED (unit): `DescribeCommandTests.Describe_ListsThePlanGroup` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/DescribeCommandTests.cs`. It should fail until each `plan` command's result, result fields and failures are declared.
- [x] T096 [A9] GREEN: Fill in each `plan` command's `CliCommand` result text, `ResultFields` and failures (`Read` for list/show; `Change` for start/edit/remove/revert; `Usage`, `Folder`, `Disk`, `Rule` for copy).
- [x] T097 [A9] REFACTOR: Tidy `PlanCommands` (shared plan-argument building, as `SystemCommands` does). Run the CLI unit suite.

## Phase 12: A10, start a plan in a chosen place (desktop) [desktop/flows/start-plan-in-place.md]

**Goal:** New Plan… shows "Save to:" (the plans folder by default) and a Save to… button. A
picked file becomes the plan's file (request 1.1, OQ1, OQ2).

**Test on its own:** desktop view model tests with `ScriptedDialogService`, and one headless UI
test.

- [x] T098 [A10] RED (unit): `PlanDialogViewModelTests.ForNew_SaveTo_PicksAFileAndStartsThePlanThere` and `ForNew_SaveToBackedOut_KeepsThePlansFolder` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanDialogViewModelTests.cs`. They should fail today because `SaveToPath` and `BrowseSaveToCommand` don't exist (compile error).
- [x] T099 [A10] GREEN: Add `SaveToPath` and `BrowseSaveToCommand` to `PlanDialogViewModel` (new plans only; it takes `IDialogService`), and pass `filePath` to `StartPlan` in `Accept`. Update `MainWindowViewModel.NewPlan` to pass the dialogs.
- [x] T100 [A10] RED (headless UI): `PlanTests.NewPlan_SaveTo_ShowsThePickedPath` in `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanTests.cs`. It should fail today because the dialog has no Save to… line.
- [x] T101 [A10] GREEN: Add the "Save to:" line and Save to… button to `Views/PlanDialog.axaml` (only for new plans), with `SaveToButtonName` in the code-behind and texts in `DialogText`.
- [x] T102 [A10] REFACTOR: Tidy `PlanDialogViewModel`. Run the desktop unit and headless UI suites.

## Phase 13: A11, open a plan with a system open: list, recent, Browse… (desktop) [desktop/flows/open-plan-with-system.md]

**Goal:** Open Plan… lists the folder's plans, then recent plans with their path, and Browse…
opens any `.vap` against the open system (request 3.2, 3.3, OQ12).

**Test on its own:** desktop view model tests, and one headless UI test.

- [x] T103 [A11] RED (unit): `OpenPlanDialogViewModelTests.Plans_ShowRecentOnesWithTheirPath` and `Browse_PicksAFile` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/OpenPlanDialogViewModelTests.cs`. They should fail today because the dialog takes only `PlanDto`s, with no Browse.
- [x] T104 [A11] GREEN: `OpenPlanDialogViewModel` shows each plan's path when `IsRecent`, and gains `BrowseCommand` (`IDialogService.PickPlanFileToOpen`) and `PickedFile`. Add `PickPlanFileToOpen` to `IDialogService`, `AvaloniaDialogService` (`.vap` filter, `DialogText.PickPlanFileToOpenTitle`) and `ScriptedDialogService` (`AnswerPlanFileToOpen`).
- [x] T105 [A11] RED (unit): `MainWindowViewModelPlanTests.OpenPlan_Browse_GuardsThenOpensThePlanFile` and `OpenPlan_WithNoPlansInTheFolder_IsStillEnabled`. They should fail today because `OpenPlan` only calls `OpenPlan(id)` and needs at least one plan.
- [x] T106 [A11] GREEN: `MainWindowViewModel.OpenPlan` opens `PickedFile` with `OpenPlanFile` (showing `SystemFolderException` / `IOException`), and `CanOpenAPlan` no longer needs plans.
- [x] T107 [A11] RED (headless UI): `PlanTests.OpenPlan_ListsRecentPlansAndBrowse` in `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanTests.cs`. It should fail today because there's no Browse… button.
- [x] T108 [A11] GREEN: Update `Views/OpenPlanDialog.axaml` (path line for recent plans, Browse… button with `BrowseButtonName`).
- [x] T109 [A11] REFACTOR: Tidy the open-plan code in `MainWindowViewModel`. Run the desktop unit and headless UI suites.

## Phase 14: A12, open a plan file with no system open (desktop) [desktop/flows/open-plan-file-no-system.md]

**Goal:** opening a `.vap` with no system open asks which system to use: its own (path shown),
or one picked. Only picking is offered when its system isn't found (request 3.1, OQ11).

**Test on its own:** desktop view model tests with `FakeSystemSessions.PutPlanFile`, and one
headless UI test.

- [x] T110 [A12] RED (unit): `PlanSystemDialogViewModelTests.SystemFound_OffersItAndChooseAnother`, `SystemMissing_OffersOnlyChooseAnother` and `ChooseAnother_BackedOut_StaysOpen` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanSystemDialogViewModelTests.cs`. They should fail today because the view model doesn't exist (compile error).
- [x] T111 [A12] GREEN: Add `PlanSystemDialogViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanSystemDialogViewModel.cs`): `PlanTitle`, `SystemFilePath`, `IsSystemFileFound`, `UsePlansSystemCommand`, `ChooseAnotherCommand` (`PickSystemFileToOpen`), `Chosen`.
- [x] T112 [A12] RED (unit): `MainWindowViewModelTests.OpenStartupFile_APlanFile_AsksWhichSystemThenOpensThePlanFile` and `OpenStartupFile_APlanFile_Cancelled_OpensNothing` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs`, replacing today's plan-file startup test. They should fail today because the plan's system opens without asking.
- [x] T113 [A12] GREEN: `MainWindowViewModel.OpenPlanFile` with no map shows `PlanSystemDialogViewModel`, opens the chosen system, then calls `OpenPlanFile`. Add the dialog's branch to `AvaloniaDialogService.CreateDialogFor`.
- [x] T114 [A12] RED (headless UI): `OpenTests.Starting_WithAPlanFile_ShowsWhichSystemDialog` in `tests/Apps/VizArchitect.App.Desktop.UiTests/OpenTests.cs`. It should fail today because no dialog shows.
- [x] T115 [A12] GREEN: Add `Views/PlanSystemDialog.axaml` (+ code-behind with named-control constants): plan title, system path or "not found at …", Open with This System, Choose Another System…, Cancel. Texts in `DialogText`.
- [x] T116 [A12] REFACTOR: Tidy the plan-file opening in `MainWindowViewModel`, shared with A11. Run the desktop unit and headless UI suites.

## Phase 15: A13, hand a plan file to the running app (desktop, D3) [desktop/flows/hand-over-plan-file.md]

**Goal:** a launch with a `.vap` hands it to a running app over a per-user named pipe and exits;
the running app guards unsaved work and opens it. With no app running, the launch starts as
today (request 3.2.2, OQ23).

**Test on its own:** integration tests on `PipeRunningApp` (two instances in one test), and
desktop view model tests with a `ScriptedRunningApp`.

- [x] T117 [A13] RED (integration): `PipeRunningAppTests.HandOver_WithAListener_DeliversThePathAndReturnsTrue` and `HandOver_WithNoListener_ReturnsFalseWithinASecond` in `tests/Apps/VizArchitect.App.Desktop.IntegrationTests/Launching/PipeRunningAppTests.cs` (a unique pipe name per test). They should fail today because `PipeRunningApp` doesn't exist (compile error).
- [x] T118 [A13] GREEN: Add `IRunningApp` (`src/Apps/VizArchitect.App.Desktop/Launching/IRunningApp.cs`) and `PipeRunningApp` (`Launching/PipeRunningApp.cs`; pipe name from the user name, overridable for tests; one line in, "ok" back; `FileHandedOver` raised through a given `SynchronizationContext`).
- [x] T119 [A13] RED (unit): `MainWindowViewModelPlanTests.FileHandedOver_WithASystemOpen_GuardsThenOpensThePlanFile` and `FileHandedOver_WithNoSystem_AsksWhichSystem`, using a new `ScriptedRunningApp` (`tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedRunningApp.cs`). They should fail today because the view model doesn't take an `IRunningApp`.
- [x] T120 [A13] GREEN: `MainWindowViewModel` takes `IRunningApp` (optional, like `toasts`) and handles `FileHandedOver` per the flow. `MainWindow` brings itself to the front on it.
- [x] T121 [A13] Wire it up (startup, no behavior to unit test): `Program.cs` tries `HandOver` for a `.vap` first argument and exits when it's taken; `App.axaml.cs` creates `PipeRunningApp`, starts `Listen()` and passes it to the view model. Run the app by hand (`/run`): start it, then launch it again with a `.vap`.
- [x] T122 [A13] REFACTOR: Tidy `PipeRunningApp` (timeouts and names as constants). Run the desktop integration and unit suites.

---

## Final phase: Polish

- [x] T123 [P] Domain docs (request **Domain changes**): run `/mich-docs-init-domain-concept "Plan File" Storage` and `/mich-docs-init-domain-concept "Recent Plans" Planning`, then update `docs/domain/planning/plan.md`, `docs/domain/storage/system-folder.md`, `docs/domain/map/system.md`, `docs/domain/README.md` and `docs/domain/ontology.ttl` as listed.
- [x] T124 [P] Architecture docs: apply every change in [architecture/doc-changes.md](architecture/doc-changes.md) (`services.md`, `external-dependencies.md`, the Core and Core.Api module docs, both component docs, the CLI convention rewrite, the integration test suite).
- [x] T125 CLI reference docs: rewrite the plan parts of `docs/cli/commands.md`, `docs/cli/guides/plans.md`, `docs/cli/vizarchitect.1` and `docs/cli/answers-and-failures.md` for the `plan` group, `--plan <id|path>` and `planFile`. Run `ShippedDocsTests` in the CLI unit suite.
- [x] T126 Run the full suite (`dotnet test VizArchitect.sln`).

---

## Dependencies

```text
Setup (T001) ─┐
Foundational (T002–T020) ──► A1 write anywhere ──► A2 open plan file ──► A3 recent ──► A4 delete
                                   │                    │                   │
                                   │                    ├──► A6 reload       │
                                   ├──► A5 Save As (needs A1, A3)            │
                                   └──► A7 copy (needs A1, A3) ◄─────────────┘
A2 ──► A8 CLI --plan file ──► A9 CLI plan group (needs A7 for copy)
A1 ──► A10 desktop Save to…
A2, A3 ──► A11 desktop Open Plan / Browse
A2 ──► A12 which-system dialog ──► A13 handover (needs T001)
All ──► Polish
```

## Parallel examples

- **Foundational:** T002 and T003 (Core.Api); T018 (desktop) and T019 (CLI) after T017.
- **A1:** T023 and T024 (integration REDs) alongside T021.
- **A3:** T038/T039 (store) alongside T042/T043 (sessions, with the fake).
- **A6 and A7** can run side by side once A3 is done.
- **Desktop (A10–A12) and CLI (A8–A9)** can run side by side once A3 is done.
- **Polish:** T123 and T124.

## Implementation strategy

1. **Smallest useful increment:** Foundational + A1 + A2 + A8. Agents can start a plan anywhere
   (through Core) and work under it with `--plan <file>`. That proves the plan-place model end to
   end.
2. Then A3 (recent) and A4 (delete), so listed and deleted plans behave.
3. Then the CLI `plan` group (A7, A9), which completes the command line.
4. Then the desktop actions: A5 Save As, A10, A11, A12, then A13 handover last, since it's the
   most separate piece.
5. Polish (docs) and the full suite.

## Completion checks

Rerun by `/mich-implement` against the task list as built.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking (from the original task-list run):

- Added T061/T062 (headless UI) for Save As. Its menu item and shortcut need a UI test, not only
  view model tests (C5).
- Added T095/T096 so `describe` lists the `plan` commands with their results and failures (C2).
- Added T047/T048: the recent list rereads when the settings folder changes, from
  `core/flows/load-plans-and-recents.md` (C1, C2).
- Marked T009, T028, T050 and T080 as guard tests where earlier tasks may already cover them (C4).
- T121 (startup wiring) has no RED task: it changes how the process starts, which no suite
  covers, so it's checked by running the app by hand (C4, noted).

Changed during implementation (still passing the checks above):

- T095 turned out to be a guard test: each `plan` command's results and failures were declared as
  it was built, so T096 needed no further code.
- Extra tests beyond the plan: `SavePlanAs_WriteFails_KeepsThePlanOpenAtItsOldFile` (A5) and
  `FileHandedOver_WhileASystemOpens_WaitsThenOpensIt` (A13), for behavior the flows describe.
- The `PlanSystemDialog` branch of `AvaloniaDialogService.CreateDialogFor` moved from T113 to T115,
  where the view exists.
- T121 was checked by hand under `xvfb`: a second launch with a `.vap` hands it over and exits in
  about 0.1 s; with no app running it starts normally; a stale pipe file doesn't block listening.
