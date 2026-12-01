# Tasks: Plans on the map (request 012)

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)

**Test commands**

| What | Command |
|---|---|
| One test | `dotnet test <project> --filter "FullyQualifiedName~<TestClass>.<TestName>"` |
| One test class | `dotnet test <project> --filter "FullyQualifiedName~<TestClass>"` |
| Unit suite | `dotnet test tests/Core/VizArchitect.Core.Tests`, `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`, `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Integration suite | `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`, `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` |
| Headless UI suite | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Suites** (from each suite's *When to use*): **unit** for logic in one Core / Domain.Common class,
a desktop view model, or a CLI command or output mapping; **integration** for Core's `Storage/`
and `Settings/` and adapters reading real code; **headless UI** for each user action that adds or
changes a menu item, a dialog, the window title, or what the map shows (one test per action, main
path).

**Paths used below:** `Core` = `src/Core/VizArchitect.Core`, `Api` = `src/Core/VizArchitect.Core.Api`,
`Common` = `src/Core/VizArchitect.Domain.Common`, `Port` = `src/Core/VizArchitect.CodePort`,
`PortNet` = `src/Adapters/VizArchitect.CodePort.Net`, `Cli` = `src/Apps/VizArchitect.App.Cli`,
`Desk` = `src/Apps/VizArchitect.App.Desktop`, `CoreT` = `tests/Core/VizArchitect.Core.Tests`,
`CoreIT` = `tests/Core/VizArchitect.Core.IntegrationTests`, `PortNetIT` =
`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`, `CliT` =
`tests/Apps/VizArchitect.App.Cli.Tests`, `DeskT` = `tests/Apps/VizArchitect.App.Desktop.Tests`,
`UiT` = `tests/Apps/VizArchitect.App.Desktop.UiTests`, `Fakes` = `tests/Apps/VizArchitect.App.Fakes`.

---

## Phase 1: Setup

Shared types with no behavior of their own, and the test fakes every later phase uses.

- [ ] T001 [P] Add `PlanStatus` enum (`New`, `Removed`, `Modified`, `Renamed`, `Moved`, `Unchanged`) with XML docs in `Common/PlanStatus.cs`
- [ ] T002 [P] Add Api DTOs with `<param>` docs: `PlanStatusDto` (`readonly record struct`: `Statuses`, `Problem`), `PlanDto`, `PlanChangeDto`, `PlanItemRef` (struct with `ForSystem`, `ForComponent`, `ForBuildUnit`, `ForExternalSystem`, `ForBox`, `ForLink`), `PlanningHelpDto`, `PlanningKindDto`, `PlanningDetailDto` in `Api/`
- [ ] T003 Add `PlanStatusDto? PlanStatus = null` as the last optional parameter on `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto`, and `Description` / `Details` (optional) on `CodeBoxDto`, in `Api/*.cs`
- [ ] T004 Add the new `IOpenSystem` members from `architecture/core/api-contract.md` (signatures and `<exception>` docs only) to `Api/IOpenSystem.cs`; add throwing `NotImplementedException` stubs to `Core/ApiAdapters/OpenSystemApi.cs` so the solution builds
- [ ] T005 Add the same members to `Fakes/FakeOpenSystem.cs`, recording calls and returning settable values (`Plans`, `OpenPlanId`, `PlanChanges`, `PlanningHelpFor`)
- [ ] T006 [P] Add `ICodePlanningHelp`, `CodePlanningInfo`, `CodeKindHelp`, `CodeDetailField` (records, XML docs) in `Port/`
- [ ] T007 [P] Add `FakeCodePlanningHelp` (scripted help and keys per adapter ID) in `CoreT/Fakes/FakeCodePlanningHelp.cs`
- [ ] T008 Run `dotnet test VizArchitect.sln`; every existing test still passes

## Phase 2: Foundational

The plan item reference and plan file name every action uses.

- [ ] T009 [P] RED [unit]: `PlanItemRefTests.IsInside_ATypeInsideABuildUnit_IsTrue` and `ParentOf_AMember_IsItsType` in `CoreT/Planning/PlanItemRefTests.cs` — fails today: `Core/Planning/PlanItemRef.cs` doesn't exist
- [ ] T010 GREEN: Add `PlanItemRef` record (kind, component ID, ID, code owner, code key, link) with `ForComponent`, `ForBuildUnit`, `ForExternalSystem`, `ForSystem`, `ForCode`, `ForPackage`, `ForLink`, `ParentOf`, `IsInside` in `Core/Planning/PlanItemRef.cs`
- [ ] T011 [P] RED [unit]: `ItemRefTests.ForPlan_NamesThePlansFile` in `CoreT/Storage/ItemRefTests.cs` — fails today: `ItemRef.ForPlan` doesn't exist
- [ ] T012 GREEN: Add `ItemRef.ForPlan(ItemId)` and `JsonSystemFolderStore.PlansFolderName = "plans"` in `Core/Storage/ItemRef.cs`, `Core/Storage/JsonSystemFolderStore.cs`
- [ ] T013 REFACTOR: Tidy T010–T012 (names, XML docs); run `dotnet test tests/Core/VizArchitect.Core.Tests`

---

## Phase 3: [A1] Start, edit and delete a plan

**Goal:** Plans exist, are saved as `plans/<id>.json`, and can be started, edited and deleted in
Core, the CLI (`system edit`, `system show`) and the desktop (Plan → New / Edit / Delete).
**Test on its own:** start a plan in each app, save, reopen the folder, see it in `Plans`; edit its
title; delete it and see `plans/<id>.json` gone.

### Core: domain and changes

- [ ] T014 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.AddPlan_WithAValidIdAndTitle_AddsItWithCreatedAndUpdatedTimes` in `CoreT/Systems/SoftwareSystemPlanTests.cs` — fails: `SoftwareSystem.Plans` / `Plan` don't exist
- [ ] T015 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.AddPlan_WithATakenId_Throws`, `AddPlan_WithABlankTitle_Throws`, `AddPlan_WithABadId_Throws` — fail: no rules yet
- [ ] T016 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.EditPlan_ChangesIdTitleDescriptionAndLinks_KeepsCreatedAt_SetsUpdatedAt` and `RemovePlan_RemovesIt` — fail: methods don't exist
- [ ] T017 [A1] GREEN: Add `Plan` (ID, title, description, links, created, updated, `Entries` empty for now) in `Core/Planning/Plan.cs`, and `Plans`, `AddPlan`, `EditPlan`, `RemovePlan` with the ID/title rules (messages as constants) in `Core/Systems/SoftwareSystem.Plans.cs`; times from an `IClock` passed by the change
- [ ] T018 [P] [A1] RED [unit]: `PlanChangeTests.StartPlanChange_AddsThePlan_AndWritesItsFile`, `EditPlanChange_WithANewId_WritesTheNewFileAndDeletesTheOld`, `DeletePlanChange_DeletesItsFile` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: changes don't exist
- [ ] T019 [A1] GREEN: Add `StartPlanChange`, `EditPlanChange`, `DeletePlanChange` (each `FilesToWrite` / `FilesToDelete` with `ItemRef.ForPlan`) in `Core/Editing/Changes/`
- [ ] T020 [A1] REFACTOR: Tidy `Plan`, `SoftwareSystem.Plans.cs` and the three changes; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### Core: storage

- [ ] T021 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Save_APlan_WritesPlansIdJsonAndLoadReadsItBack` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: the store ignores plans
- [ ] T022 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Load_AVersion5FolderWithoutPlans_OpensWithNone` — **guard test** (passes today; keeps old folders opening)
- [ ] T023 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Load_APlanFileWhoseNameDoesNotMatchItsId_ThrowsSystemFolderExceptionNamingTheFile` and `Load_UnparsablePlanFile_ThrowsNamingTheFile` — fail: plans aren't read
- [ ] T024 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Save_DeletePlan_RemovesTheFile` — fails: plan deletes aren't handled
- [ ] T025 [A1] GREEN: Add `PlanFileDocument` (and an empty `entries` list) in `Core/Storage/PlanFileDocument.cs`; read and write `plans/` in `Core/Storage/JsonSystemFolderStore.cs`; `FormatVersion` = 6; `SoftwareSystem.Restore` takes plans
- [ ] T026 [A1] REFACTOR: Keep `JsonSystemFolderStore` methods short (extract plan read/write helpers); run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`

### Core: Api

- [ ] T027 [P] [A1] RED [unit]: `OpenSystemApiPlanTests.StartPlan_AddsThePlanAndOpensIt`, `EditPlan_ChangesItsDetails`, `DeletePlan_RemovesItAndClosesItWhenOpen`, `Plans_ListsEveryPlanAsPlanDto` in `CoreT/ApiAdapters/OpenSystemApiPlanTests.cs` — fail: stubs throw `NotImplementedException`
- [ ] T028 [A1] GREEN: Implement `Plans`, `StartPlan`, `EditPlan`, `DeletePlan` in `Core/ApiAdapters/OpenSystemApi.cs` and `PlanMapper.ToDto` in `Core/ApiAdapters/PlanMapper.cs` (StartPlan calls `OpenSystem.OpenPlan`, built in A2; until then it only records the open plan ID on `OpenSystem`)
- [ ] T029 [A1] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [ ] T030 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Edit_StartPlan_StartsItAndAnswersWithPlan`, `Edit_PlanTitleAndLinks_EditsTheOpenPlan`, `Edit_PlanNewId_RenamesIt`, `Edit_DeletePlan_DeletesIt` in `CliT/Commands/SystemCommandsPlanTests.cs` — fail: options don't exist
- [ ] T031 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Edit_StartPlanWithPlanOption_IsAUsageError` and `Edit_DeletePlanWithOtherPlanOptions_IsAUsageError` — fail: no such checks
- [ ] T032 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Show_ListsPlansIdAndTitle` — fails: `plans` not printed
- [ ] T033 [A1] GREEN: Add `--start-plan`, `--plan-new-id`, `--plan-title`, `--plan-description`, `--plan-link`, `--delete-plan` to `system edit`, and `plans` to `system show`, in `Cli/Commands/SystemCommands.cs`, `Cli/Commands/OptionNames.cs`, `Cli/Text/CliText.cs`; add `PlanOutput`, `PlanSummaryOutput` in `Cli/Output/`
- [ ] T034 [A1] REFACTOR: Tidy `SystemCommands` (one builder method per option group); run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [ ] T035 [P] [A1] RED [unit]: `PlanDialogViewModelTests.Ok_WithIdTitleDescriptionAndLinks_StartsThePlan`, `Ok_WhenCoreRefuses_KeepsTheDialogOpenWithTheReason`, `Edit_FillsTheFieldsFromTheOpenPlan` in `DeskT/ViewModels/PlanDialogViewModelTests.cs` — fail: view model doesn't exist
- [ ] T036 [A1] GREEN: Add `PlanDialogViewModel` (a `RuleCheckedDialogViewModel`) in `Desk/ViewModels/PlanDialogViewModel.cs`, `PlanDialog.axaml(.cs)` in `Desk/Views/`, `IDialogService.ShowPlanDialog` in `Desk/Dialogs/`, text in `Desk/Text/DialogText.cs`
- [ ] T037 [P] [A1] RED [unit]: `MainWindowViewModelPlanTests.NewPlan_ShowsThePlanDialog`, `EditPlan_IsOffWithNoPlanOpen`, `DeletePlan_Confirmed_DeletesTheOpenPlanThenSaves`, `DeletePlan_Cancelled_ChangesNothing`, `DeletePlan_OnASystemNeverSaved_DoesNotSave` in `DeskT/ViewModels/MainWindowViewModelPlanTests.cs` — fail: commands don't exist
- [ ] T038 [A1] GREEN: Add the Plan menu commands `NewPlan`, `EditPlan`, `DeletePlan` (confirm, `DeletePlan`, then `Save` when the folder exists) to `Desk/ViewModels/MainWindowViewModel.cs`; Plan menu in `Desk/Views/MainWindow.axaml`; text in `Desk/Text/WindowText.cs`
- [ ] T039 [P] [A1] RED [headless UI]: `PlanTests.PlanNewPlan_FillTheDialog_TitleShowsThePlanAndStar` in `UiT/PlanTests.cs` — fails: no Plan menu
- [ ] T040 [P] [A1] RED [headless UI]: `PlanTests.PlanDeletePlan_Confirm_PlanGoesAndTitleDropsIt` — fails: no Delete Plan…
- [ ] T041 [A1] GREEN: Wire the window title (`MainWindowViewModel.Title`: system — plan title) and whatever the UI tests still need in `Desk/ViewModels/MainWindowViewModel.cs`, `Desk/Views/MainWindow.axaml`
- [ ] T042 [A1] REFACTOR: Tidy the desktop plan commands and dialog; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

---

## Phase 4: [A2] Open and close a plan, and run under one

**Goal:** One plan is open at a time in the desktop (asking to save before leaving), and any CLI
command runs under the plan named by `--plan` or `VIZARCHITECT_PLAN`, with `planId` on every answer.
**Test on its own:** open and close a plan in the desktop and see the title change and the save
question; run `system show --plan p1` and see `"planId": "p1"`, and a failing command with
`--plan nope` still carry `planId`.

### Core

- [ ] T043 [P] [A2] RED [unit]: `OpenSystemPlanTests.OpenPlan_SetsOpenPlanIdAndRaisesChanged`, `OpenPlan_WithNoSuchPlan_Throws`, `ClosePlan_ClearsIt`, `RemovingTheOpenPlan_ClosesIt` in `CoreT/Editing/OpenSystemPlanTests.cs` — fail: members don't exist
- [ ] T044 [P] [A2] RED [unit]: `OpenSystemPlanTests.DiscardUnsavedChanges_DropsPendingChangesReloadsTheFolderAndLetsGoOfTheLock`, `DiscardUnsavedChanges_KeepsTheOpenPlanWhenItStillExists`, `DiscardUnsavedChanges_OnASystemNeverSaved_DoesNothing` — fail: method doesn't exist
- [ ] T045 [A2] GREEN: Add `OpenPlanId`, `OpenPlan`, `ClosePlan`, `DiscardUnsavedChanges` to `Core/Editing/OpenSystem.cs` (reuse `UseReloaded`; close the plan in `RaiseChanged` when it's gone)
- [ ] T046 [P] [A2] RED [unit]: `OpenSystemApiPlanTests.OpenPlan_ClosePlan_OpenPlanId_DiscardUnsavedChanges_PassThrough` in `CoreT/ApiAdapters/OpenSystemApiPlanTests.cs` — fail: stubs throw
- [ ] T047 [A2] GREEN: Implement them in `Core/ApiAdapters/OpenSystemApi.cs`; make `StartPlan` open the new plan
- [ ] T048 [A2] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [ ] T049 [P] [A2] RED [unit]: `PlanChoiceTests.From_OptionWins`, `From_FallsBackToVizarchitectPlan`, `From_NoPlanIgnoresTheVariable`, `From_BlankIsNull` in `CliT/Running/PlanChoiceTests.cs` — fail: `PlanChoice` doesn't exist
- [ ] T050 [A2] GREEN: Add `PlanChoice` in `Cli/Running/PlanChoice.cs`; `--plan` and `--no-plan` (recursive) in `Cli/Commands/CliOptions.cs`; `PlanId` on `Cli/Running/CommandCall.cs`; usage error for both together
- [ ] T051 [P] [A2] RED [unit]: `AnswerWriterTests.Ok_WithAPlanId_WritesItAtTheRoot`, `Fail_WithAPlanId_WritesItAtTheRoot`, `Ok_WithoutAPlan_LeavesPlanIdOut`, `Ok_TextUnderAPlan_StartsWithPlanLine` in `CliT/Output/AnswerWriterTests.cs` — fail: no `planId`
- [ ] T052 [A2] GREEN: Add `planId` to `OkAnswer` / `FailAnswer` and the text line in `Cli/Output/AnswerWriter.cs`
- [ ] T053 [P] [A2] RED [unit]: `SystemFolderRunnerTests.Read_WithAPlan_OpensItBeforeAnswering`, `Read_WithNoSuchPlan_FailsAsRuleWithPlanId`, `Change_WhenLocked_FailsWithPlanId` in `CliT/Running/SystemFolderRunnerTests.cs` — fail: runner doesn't open plans
- [ ] T054 [A2] GREEN: Open the plan after `Open` and pass `call.PlanId` to every `AnswerWriter` call in `Cli/Running/SystemFolderRunner.cs`; `--start-plan` answers with the new plan's ID
- [ ] T055 [A2] REFACTOR: Tidy `SystemFolderRunner`; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [ ] T056 [P] [A2] RED [unit]: `UnsavedWorkGuardTests.ConfirmSwitchPlan_NothingUnsaved_GoesOn`, `ConfirmSwitchPlan_Save_SavesThenGoesOn`, `ConfirmSwitchPlan_Discard_DiscardsUnsavedChangesThenGoesOn`, `ConfirmSwitchPlan_Cancel_Stays`, `ConfirmSwitchPlan_NeverSaved_OffersNoDiscard` in `DeskT/ViewModels/UnsavedWorkGuardTests.cs` — fail: method doesn't exist
- [ ] T057 [A2] GREEN: Add `ConfirmSwitchPlan` to `Desk/ViewModels/UnsavedWorkGuard.cs`; `AskUnsaved(canDiscard)` in `Desk/Dialogs/IDialogService.cs`, `AvaloniaDialogService.cs`, `UnsavedChangesDialog.axaml(.cs)`
- [ ] T058 [P] [A2] RED [unit]: `OpenPlanDialogViewModelTests.Lists_EveryPlanByTitle` and `Ok_ReturnsThePickedPlan` in `DeskT/ViewModels/OpenPlanDialogViewModelTests.cs` — fail: doesn't exist
- [ ] T059 [A2] GREEN: Add `OpenPlanDialogViewModel`, `OpenPlanDialog.axaml(.cs)`, `IDialogService.PickPlan`
- [ ] T060 [P] [A2] RED [unit]: `MainWindowViewModelPlanTests.OpenPlan_PicksThenAsksToSaveThenOpens`, `ClosePlan_AsksToSaveThenCloses`, `NewPlan_WhileAPlanIsOpenWithUnsavedWork_AsksToSaveFirst`, `OpenPlan_FromTheActualStateWithUnsavedWork_AsksToSaveFirst`, `Title_ShowsTheOpenPlansTitle` — fail: commands don't exist
- [ ] T061 [A2] GREEN: Add `OpenPlan`, `ClosePlan` commands, `IsPlanOpen`, the guard before New/Open/Close, and the title in `Desk/ViewModels/MainWindowViewModel.cs`; menu items in `MainWindow.axaml`
- [ ] T062 [P] [A2] RED [headless UI]: `PlanTests.PlanOpenPlan_PickAPlan_TitleShowsIt` and `PlanTests.PlanClosePlan_WithUnsavedWork_AsksSaveDiscardCancel` in `UiT/PlanTests.cs` — fail: no menu items
- [ ] T063 [A2] GREEN: Anything left for the UI tests (key bindings, enabling Open/Close Plan while read-only) in `Desk/Views/MainWindow.axaml(.cs)`
- [ ] T064 [A2] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and the UI suite

---

## Phase 5: [A3] Change today's items within a plan

**Goal:** While a plan is open, today's writes (system details, components, build units, external
systems, hand-made links) become plan entries, and reads show the shown system (actual state +
plan, removed items kept).
**Test on its own:** open a plan, add a component and remove another in either app; `Current`
shows both (the removed one still there); with the plan closed, the actual state is unchanged.

### Core: entries, folding, merging

- [ ] T065 [P] [A3] RED [unit]: `OverlayMergeTests.Build_AnAddedComponent_IsInTheShownSystem`, `Build_ARemovedComponent_StaysInTheShownSystemMarkedRemoved`, `Build_AChangedComponent_HasItsNewNameAndId`, `Build_AppliesRemovalsThenChangesThenAdditionsParentsFirst` in `CoreT/Planning/OverlayMergeTests.cs` — fail: `OverlayMerge` doesn't exist
- [ ] T066 [P] [A3] RED [unit]: `SoftwareSystemCopyTests.Copy_IsIndependentOfTheOriginal` and `MarkRemoved_KeepsTheItemAndItsIdTaken` in `CoreT/Systems/SoftwareSystemCopyTests.cs` — fail: methods don't exist
- [ ] T067 [A3] GREEN: Add `SoftwareSystem.Copy`, `MarkRemoved`, `IsRemoved` in `Core/Systems/SoftwareSystem.Plans.cs`; `PlanEntry` (abstract record: `Item`, `Change`, `Rank`, `ApplyTo`) and `ComponentEntry`, `BuildUnitEntry`, `ExternalSystemEntry`, `SystemDetailsEntry`, `LinkEntry` in `Core/Planning/Entries/`; `OverlayMerge.Build` and `PlannedSystem` (shown system only for now) in `Core/Planning/`
- [ ] T068 [P] [A3] RED [unit]: `PlanEditorTests.Fold_AddWithNoEntry_MakesAdded`, `Fold_EditOfAnAddedItem_StaysAdded`, `Fold_RemoveOfAnAddedItem_DropsItAndItsInsideEntries`, `Fold_EditOfAnExistingItem_MakesChangedWithOnlyTheDifferingFields`, `Fold_EditBackToTheActualValues_DropsTheEntry`, `Fold_RemoveOfAChangedItem_MakesRemoved`, `Fold_RenameOfAParent_RekeysEntriesInsideIt` in `CoreT/Planning/PlanEditorTests.cs` — fail: `PlanEditor` doesn't exist
- [ ] T069 [A3] GREEN: Add `PlanEditor.Fold` in `Core/Planning/PlanEditor.cs`; `Plan.Entries` becomes real; `SoftwareSystem.SetPlanEntry` / `RemovePlanEntries` in `Core/Systems/SoftwareSystem.Plans.cs`
- [ ] T070 [P] [A3] RED [unit]: `PlanChangeTests.SetPlanEntryChange_FoldsTheEditAndWritesThePlanFile`, `SetPlanEntryChange_WhenTheMergedEntryWouldBeFlagged_ThrowsAndChangesNothing`, `SetPlanEntryChange_UpdatesThePlansUpdatedAt` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: change doesn't exist
- [ ] T071 [A3] GREEN: Add `SetPlanEntryChange` in `Core/Editing/Changes/SetPlanEntryChange.cs`
- [ ] T072 [A3] REFACTOR: Tidy `Planning/` (one entry kind per file, `Rank` as a small table); run `dotnet test tests/Core/VizArchitect.Core.Tests`

### Core: storage of entries

- [ ] T073 [P] [A3] RED [integration]: `JsonSystemFolderStorePlanTests.Save_APlanWithEveryEntryKind_LoadsTheSameEntries` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: entries aren't written
- [ ] T074 [P] [A3] RED [integration]: `JsonSystemFolderStorePlanTests.Load_AnEntryWhoseItemIsGone_LoadsWithoutError` — fails: entries aren't read
- [ ] T075 [A3] GREEN: Add `PlanEntryFileDocument` (with `kind` and per-kind fields) and its mapping in `Core/Storage/PlanEntryFileDocument.cs`, `Core/Storage/JsonSystemFolderStore.cs`
- [ ] T076 [A3] REFACTOR: Move the entry mapping into a `PlanFiles` helper like `CodeFiles`; run the integration suite

### Core: plan mode and reads

- [ ] T077 [P] [A3] RED [unit]: `OpenSystemPlanTests.PlannedView_WithAPlanOpen_IsRebuiltOnChanged` and `PlannedView_WithNoPlanOpen_IsNull` in `CoreT/Editing/OpenSystemPlanTests.cs` — fail: no `PlannedView`
- [ ] T078 [A3] GREEN: Add `PlannedView` (rebuilt on `Changed` and reload) to `Core/Editing/OpenSystem.cs`
- [ ] T079 [P] [A3] RED [unit]: `OpenSystemApiPlanTests.AddComponent_WithAPlanOpen_AddsAPlanEntryNotAComponent`, `EditBuildUnit_WithAPlanOpen_ChangesThePlan`, `RemoveExternalSystem_WithAPlanOpen_ChangesThePlan`, `EditSystemDetails_WithAPlanOpen_ChangesThePlan`, `AddIntegration_WithAPlanOpen_ChangesThePlan`, `Current_WithAPlanOpen_ShowsTheShownSystem`, `GenerateCode_WithAPlanOpen_ChangesTheActualState` — fail: writes still go to the actual state
- [ ] T080 [A3] GREEN: Add `ApplyEdit` to `Core/ApiAdapters/OpenSystemApi.cs` (plan open → `SetPlanEntryChange`), and read `Current`, `CodeMapFor`, `Find`, `LinkTargetsFor` from `PlannedView.Shown` when a plan is open
- [ ] T081 [A3] REFACTOR: Tidy `OpenSystemApi` (one helper picks the system to read); run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [ ] T082 [P] [A3] RED [unit]: `ComponentCommandsTests.Add_UnderAPlan_ChangesThePlanAndListShowsIt` and `BuildUnitCommandsTests.Remove_UnderAPlan_ListStillShowsIt` in `CliT/Commands/` — **guard test** once A2 and the Core work are in (the commands need no change); keep as proof

### Desktop

- [ ] T083 [P] [A3] RED [headless UI]: `PlanTests.AddComponent_WithAPlanOpen_ShowsItAndClosingThePlanHidesIt` in `UiT/PlanTests.cs` — fails until the map re-reads on plan open and close
- [ ] T084 [A3] GREEN: Re-read every level on `Changed` after `OpenPlan` / `ClosePlan` in `Desk/ViewModels/SystemMapViewModel.cs` (keeping the user's place)
- [ ] T085 [A3] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Phase 6: [A4] Show plan statuses on the map, in Find and in CLI reads

**Goal:** Every item under a plan carries its statuses (with ripple-up and rolled-up lines), drawn
green / red / yellow in the desktop and written as `planStatus` in the CLI.
**Test on its own:** open a plan with an added, a removed and a renamed item; see the colors (and a
yellow parent); `component list --plan p1` shows `planStatus` on each, `["unchanged"]` included.

### Core

- [ ] T086 [P] [A4] RED [unit]: `PlannedSystemTests.StatusOf_AddedIsNew`, `StatusOf_RemovedIsRemoved_AndSoIsEverythingInside`, `StatusOf_RenamedIsRenamed`, `StatusOf_MovedIsMoved`, `StatusOf_RenamedAndMovedHasBoth`, `StatusOf_OtherFieldsIsModified`, `StatusOf_AParentOfAChangeIsModified_UpToTheSystem`, `StatusOf_UntouchedIsUnchanged` in `CoreT/Planning/PlannedSystemTests.cs` — fail: no statuses yet
- [ ] T087 [A4] GREEN: Add `PlanStatusSet` and `PlannedSystem.StatusOf` (ripple-up) in `Core/Planning/`
- [ ] T088 [P] [A4] RED [unit]: `CodeMapBuilderPlanTests.Build_UnderAPlan_GivesEachBoxAndLineItsStatus`, `Build_ARolledUpLineOfOnlyNewLinks_IsNew`, `Build_ARolledUpLineOfOnlyRemovedLinks_IsRemoved`, `Build_ARolledUpLineWithMixedChanges_IsModified` in `CoreT/CodeMaps/CodeMapBuilderPlanTests.cs` — fail: the builder knows no statuses
- [ ] T089 [A4] GREEN: Carry statuses through `Core/CodeMaps/CodeMapBuilder.cs` and `LineTally.cs` (combine with `PlanStatusSet.Combine`)
- [ ] T090 [P] [A4] RED [unit]: `SystemMapperTests.ToDto_UnderAPlan_FillsPlanStatusOnEveryItem`, `ToDto_WithNoPlan_LeavesPlanStatusNull`; `ItemFinderTests.Find_UnderAPlan_FindsNewItemsWithTheirStatus` in `CoreT/ApiAdapters/`, `CoreT/Finding/` — fail: mappers don't fill it
- [ ] T091 [A4] GREEN: Fill `PlanStatus` in `Core/ApiAdapters/SystemMapper.cs`, `CodeMapMapper.cs` and the Find mapping in `OpenSystemApi.cs`
- [ ] T092 [A4] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [ ] T093 [P] [A4] RED [unit]: `OutputMapperPlanTests.Component_UnderAPlan_WritesPlanStatusAsLowerCaseList`, `Unchanged_WritesUnchanged`, `NoPlan_LeavesPlanStatusOut`, `MapShowBoxesAndLines_CarryPlanStatus`, `FindItems_CarryPlanStatus` in `CliT/Output/OutputMapperPlanTests.cs` — fail: no field
- [ ] T094 [A4] GREEN: Add `PlanStatusText` and `planStatus` to every output record mapped in `Cli/Output/OutputMapper.cs`
- [ ] T095 [A4] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [ ] T096 [P] [A4] RED [unit]: `PlanLookTests.Of_New_IsNew`, `Of_Removed_IsRemoved`, `Of_RenamedModifiedOrMoved_IsChanged`, `Of_UnchangedOrNull_IsNone` in `DeskT/ViewModels/PlanLookTests.cs` — fail: `PlanLook` doesn't exist
- [ ] T097 [A4] GREEN: Add `PlanLook` in `Desk/ViewModels/PlanLook.cs`; `PlanLook` on `MapBoxViewModel`, `MapLineViewModel`, `FoundItemViewModel`
- [ ] T098 [P] [A4] RED [headless UI]: `PlanColorTests.OpenPlan_NewRemovedAndChangedBoxes_AreGreenRedYellow`, `OpenPlan_ChangedExternalSystem_KeepsGrayFillWithAColoredBorder`, `OpenPlan_AChangedLine_IsColored` in `UiT/PlanColorTests.cs` (following `OwnershipColorTests`) — fail: the canvas draws blue
- [ ] T099 [A4] GREEN: Add the plan brushes (dark in scope, light outside) and use them for fills, borders and lines in `Desk/Map/MapCanvas.cs`, `MapCanvas.Links.cs`, `BoxLook.cs`, `LineLook.cs`; color swatch and label on Find results in `Desk/Views/FindDialog.axaml`
- [ ] T100 [P] [A4] RED [headless UI]: `PlanColorTests.Find_UnderAPlan_ShowsEachResultsStatus` — fails: no swatch
- [ ] T101 [A4] GREEN: Finish the Find result look in `Desk/Views/FindDialog.axaml`, `Desk/Text/MapText.cs`
- [ ] T102 [A4] REFACTOR: Tidy the canvas color code (one `PlanBrushes` helper); run the desktop unit and UI suites

---

## Phase 7: [A5] Plan code items and packages

**Goal:** Under a plan, namespaces, folders, files, types, members, external packages and code
links can be added, edited, moved and removed, with language planning help; build units can move
to another component; the desktop palette and details panel do it on screen.
**Test on its own:** open a plan, drag a class onto a build unit's level and fill in its details;
`code add build-unit:orders/api PaymentService --kind class --plan p1` does the same from the CLI.

### Port and C# adapter

- [ ] T103 [P] [A5] RED [integration]: `CSharpPlanningHelpTests.Help_ListsCSharpTypeAndMemberLabelsAndDetails` and `KeyFor_APlannedClass_MatchesTheKeyTheAdapterReadsOnceWritten` (write the class to a sample project, read it, compare) in `PortNetIT/CSharpPlanningHelpTests.cs` — fail: `CSharpPlanningHelp` doesn't exist
- [ ] T104 [A5] GREEN: Add `CSharpPlanningHelp` (from `CSharpKindLabels`) and `CodeKeys.For` in `PortNet/`; register it in `AddCSharpCodeAdapter`
- [ ] T105 [P] [A5] RED [integration]: `AddCSharpCodeAdapterTests.Registers_ACodePlanningHelpWithTheAdaptersId` in `PortNetIT/AddCSharpCodeAdapterTests.cs` — fails: not registered
- [ ] T106 [A5] GREEN: Registration done in T104 if not already; fix to pass
- [ ] T107 [A5] REFACTOR: Tidy; run `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`

### Core

- [ ] T108 [P] [A5] RED [unit]: `PlanningHelpFinderTests.HelpFor_ABuildUnitWithAHelpedAdapter_GivesItsHelp`, `HelpFor_NoAdapter_GivesPlainHelp`, `KeyFor_NoHelp_MakesAKeyFromParentAndName` in `CoreT/Planning/PlanningHelpFinderTests.cs` — fail: finder doesn't exist
- [ ] T109 [A5] GREEN: Add `PlanningHelpFinder` in `Core/Planning/`; register `ICodePlanningHelp` lists in `Core/ApiAdapters/ServiceCollectionExtensions.cs`
- [ ] T110 [P] [A5] RED [unit]: `SoftwareSystemPlannedCodeTests.AddPlannedCodeNode_UnderAMissingParent_Throws`, `…_WithATakenKey_Throws`, `…_OfAKindThatDoesNotFitTheParent_Throws`, `MovePlannedCodeNode_ChangesItsParent`, `AddPlannedCodeLink_ThatPairsNoPoints_Throws`, `AddPlannedPackage_AddsIt`, `MoveBuildUnit_ToAnotherComponent_MovesItWithItsCode` in `CoreT/Systems/SoftwareSystemPlannedCodeTests.cs` — fail: methods don't exist
- [ ] T111 [A5] GREEN: Add the `Planned…` methods and `MoveBuildUnit` in `Core/Systems/SoftwareSystem.Planning.cs`; `Description` and `Details` on `Core/Systems/CodeNode.cs`
- [ ] T112 [P] [A5] RED [unit]: `OverlayMergeTests.Build_AnAddedTypeWithMembers_IsInTheShownSystem`, `Build_AMovedType_IsUnderItsNewNamespace`, `Build_AnAddedCodeLink_IsShown`, `Build_ARemovedFoundInCodeLink_IsMarkedRemoved`, `Build_AnAddedPackage_IsShown` — fail: no code entry kinds
- [ ] T113 [A5] GREEN: Add `CodeNodeEntry`, `ExternalPackageEntry`, code ends on `LinkEntry`, and their folding in `Core/Planning/Entries/`, `Core/Planning/PlanEditor.cs`; storage fields in `Core/Storage/PlanEntryFileDocument.cs`
- [ ] T114 [P] [A5] RED [integration]: `JsonSystemFolderStorePlanTests.Save_CodeNodePackageAndCodeLinkEntries_LoadBack` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: those fields aren't written
- [ ] T115 [A5] GREEN: Map them in `Core/Storage/PlanFiles.cs`
- [ ] T116 [P] [A5] RED [unit]: `OpenSystemApiPlanTests.AddCodeNode_WithNoPlan_ThrowsOpenAPlanFirst`, `AddCodeNode_UnderAPlan_UsesTheHelpsKey`, `EditCodeNode_MoveCodeNode_RemoveCodeNode_ChangeThePlan`, `AddExternalPackage_EditExternalPackage_RemoveExternalPackage_ChangeThePlan`, `MoveBuildUnit_UnderAPlan_ChangesThePlan`, `AddIntegration_WithCodeEndsUnderAPlan_ChangesThePlan`, `LinkTargetsFor_ACodeEndUnderAPlan_Answers`, `PlanningHelpFor_ABuildUnit_MapsTheHelp` — fail: stubs throw
- [ ] T117 [A5] GREEN: Implement them in `Core/ApiAdapters/OpenSystemApi.cs`; relax `FromCodeOnlyReason` / `FoundInCodeReason` only on the shown copy
- [ ] T118 [A5] REFACTOR: Tidy `SoftwareSystem.Planning.cs` and `OpenSystemApi`; run the Core unit and integration suites

### CLI

- [ ] T119 [P] [A5] RED [unit]: `CodeCommandsPlanTests.Kinds_ListsTheHelp`, `Add_UnderAPlan_AddsTheNode`, `Add_WithNoPlan_FailsAsRule`, `Edit_Move_Remove_UnderAPlan_ChangeIt`, `Add_DetailOption_ParsesNameEqualsValue` in `CliT/Commands/CodeCommandsPlanTests.cs` — fail: verbs don't exist
- [ ] T120 [A5] GREEN: Add `code kinds/add/edit/move/remove` in `Cli/Commands/CodeCommands.cs`, `PlanningKindOutput` in `Cli/Output/`, text in `Cli/Text/CliText.cs`
- [ ] T121 [P] [A5] RED [unit]: `PackageCommandsTests.Add_Edit_Remove_UnderAPlan_ChangeIt`, `Add_WithNoPlan_FailsAsRule` in `CliT/Commands/PackageCommandsTests.cs`; `BuildUnitCommandsTests.Move_UnderAPlan_MovesIt`; `LinkCommandsTests.Add_NodeEndsUnderAPlan_AddsACodeLink`; `ScopeTextTests.ParseLinkEnd_ANodeForm_GivesACodeEnd` — fail: none exist
- [ ] T122 [A5] GREEN: Add `PackageCommands` in `Cli/Commands/PackageCommands.cs` and the `package` group in `CommandTree.cs`; `build-unit move` in `BuildUnitCommands.cs`; node ends in `Cli/Running/ScopeText.cs` and `LinkCommands.cs`
- [ ] T123 [A5] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [ ] T124 [P] [A5] RED [unit]: `PaletteViewModelTests.Reload_OnTheSystemLevel_OffersComponent`, `Reload_OnABuildUnitsLevel_OffersTheHelpsKinds`, `Reload_WithNoPlanOpen_IsHidden` in `DeskT/ViewModels/PaletteViewModelTests.cs` — fail: doesn't exist
- [ ] T125 [A5] GREEN: Add `PaletteViewModel`, `PaletteItemViewModel` in `Desk/ViewModels/`; `PalettePanel.axaml(.cs)` docked at the top in `MainWindow.axaml`
- [ ] T126 [P] [A5] RED [unit]: `PlanItemDetailsViewModelTests.Draft_Apply_AddsTheItem`, `Draft_Apply_WhenCoreRefuses_ShowsTheReason`, `Selected_PlannedType_ShowsItsFieldsFromTheHelp`, `Selected_ChangeParent_Apply_MovesIt`, `Escape_DropsTheDraft` in `DeskT/ViewModels/PlanItemDetailsViewModelTests.cs` — fail: doesn't exist
- [ ] T127 [A5] GREEN: Add `PlanItemDetailsViewModel` in `Desk/ViewModels/`; `PlanItemDetailsPanel.axaml(.cs)` docked right in `MainWindow.axaml`
- [ ] T128 [P] [A5] RED [unit]: `CodeLevelViewModelTests.BoxMenu_UnderAPlan_HasRemove`, `BoxMenu_WithNoPlan_HasNoRemove`, `Link_FromATypeUnderAPlan_AddsALink`, `DropFromPalette_MakesADraftAtTheSpot`; `BuildUnitDialogViewModelTests.UnderAPlan_ChangingTheComponent_MovesTheBuildUnit` in `DeskT/ViewModels/` — fail: no such behavior
- [ ] T129 [A5] GREEN: Plan-only Remove and linking on code boxes in `Desk/ViewModels/CodeLevelViewModel.cs`, `MapLevelViewModel.cs`, `Desk/Map/LinkGesture.cs`; `DropFromPalette`; drop target in `Desk/Map/MapCanvas.cs`; component pick in `BuildUnitDialogViewModel.cs` and `BuildUnitDialog.axaml`
- [ ] T130 [P] [A5] RED [headless UI]: `PlanPaletteTests.DragClassOntoBuildUnitLevel_FillDetails_Apply_ShowsAGreenClass` in `UiT/PlanPaletteTests.cs` — fails: no palette
- [ ] T131 [A5] GREEN: Whatever the UI test still needs (drag-and-drop wiring, details panel focus) in `Desk/Views/`
- [ ] T132 [A5] REFACTOR: Tidy the panels and level view models; run the desktop unit and UI suites

---

## Phase 8: [A6] List a plan's changes

**Goal:** The change tree (down to types, members rolled into their type, removed boxes without
their contents) in the desktop's left panel, with jumps, and in `system show` under a plan.
**Test on its own:** with a plan holding a new member in an existing class, the tree shows the
class as modified (no member entry); clicking it shows the class's level with it selected.

- [ ] T133 [P] [A6] RED [unit]: `PlannedSystemTests.ChangeTree_FollowsTheMap`, `ChangeTree_AMemberChange_ShowsItsTypeOnly`, `ChangeTree_ARemovedBox_HasNoChildren`, `ChangeTree_ALine_SitsUnderItsLevelWithItsSourceAsBox`, `ChangeTree_RenameAndMove_WhatSaysBoth` in `CoreT/Planning/PlannedSystemTests.cs` — fail: no `ChangeTree`
- [ ] T134 [A6] GREEN: Add `PlanChangeNode` and `PlannedSystem.ChangeTree` in `Core/Planning/`; `PlanChanges` and `PlanMapper` tree mapping in `Core/ApiAdapters/`
- [ ] T135 [A6] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [ ] T136 [P] [A6] RED [unit]: `SystemCommandsPlanTests.Show_UnderAPlan_PrintsPlanAndTheChangeTreeWithRefs`, `Show_WithNoPlan_PrintsNoChanges` in `CliT/Commands/SystemCommandsPlanTests.cs` — fail: not printed
- [ ] T137 [A6] GREEN: Add `plan` and `changes` to `system show` with `PlanChangeOutput` (`item` in each group's form, `link:<source>-><target>` for lines) in `Cli/Commands/SystemCommands.cs`, `Cli/Output/PlanChangeOutput.cs`, `Cli/Running/ScopeText.cs`
- [ ] T138 [A6] REFACTOR: Tidy; run the CLI unit suite
- [ ] T139 [P] [A6] RED [unit]: `PlanChangesViewModelTests.Reload_BuildsTheTreeWithLabelsAndLooks`, `Header_IsThePlansTitle`, `Collapse_HidesTheTree`, `Entry_Jump_GoesToItsLevelAndSelectsIt` in `DeskT/ViewModels/PlanChangesViewModelTests.cs` — fail: doesn't exist
- [ ] T140 [A6] GREEN: Add `PlanChangesViewModel`, `PlanChangeItemViewModel` in `Desk/ViewModels/`; extract `SystemMapViewModel.GoTo(level, box)` from the Find jump in `SystemMapViewModel.cs`; `PlanChangesPanel.axaml(.cs)` docked left in `MainWindow.axaml`
- [ ] T141 [P] [A6] RED [headless UI]: `PlanChangesTests.OpenPlan_ClickAChange_ShowsItsLevelWithItSelected` in `UiT/PlanChangesTests.cs` — fails: no panel
- [ ] T142 [A6] GREEN: Whatever the UI test still needs in `Desk/Views/PlanChangesPanel.axaml(.cs)`
- [ ] T143 [A6] REFACTOR: Tidy; run `FindTests` too (the shared jump), then the desktop unit and UI suites

---

## Phase 9: [A7] Revert a change

**Goal:** Revert one change, or a box with everything inside it, from the CLI's `revert` verbs and
the desktop's Revert Change (asking first for more than one change).
**Test on its own:** revert a renamed component; its name is back and the change is gone from the
tree; revert a build unit with three changes inside after confirming "3 changes".

- [ ] T144 [P] [A7] RED [unit]: `PlanChangeTests.RevertPlanItemChange_DropsTheItemsEntry`, `RevertPlanItemChange_ABoxWithChangesInside_DropsThemAll`, `RevertPlanItemChange_TheSystem_EmptiesThePlan`, `RevertPlanItemChange_NothingToRevert_Throws` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: change doesn't exist
- [ ] T145 [A7] GREEN: Add `PlannedSystem.ItemsInside`, `RevertPlanItemChange`, and `RevertPlanItem` in `Core/Planning/PlannedSystem.cs`, `Core/Editing/Changes/RevertPlanItemChange.cs`, `Core/ApiAdapters/OpenSystemApi.cs`
- [ ] T146 [A7] REFACTOR: Tidy; run the Core unit suite
- [ ] T147 [P] [A7] RED [unit]: `SystemCommandsPlanTests.Revert_RevertsTheSystemsChanges`; `ComponentCommandsTests.Revert_UnderAPlan_RevertsIt`; `BuildUnitCommandsTests.Revert_…`; `ExternalSystemCommandsTests.Revert_…`; `LinkCommandsTests.Revert_…`; `CodeCommandsPlanTests.Revert_…`; `PackageCommandsTests.Revert_…`; `ComponentCommandsTests.Revert_WithNoPlan_FailsAsRule` in `CliT/Commands/` — fail: verbs don't exist
- [ ] T148 [A7] GREEN: Add a `revert` verb to `SystemCommands`, `ComponentCommands`, `BuildUnitCommands`, `ExternalSystemCommands`, `LinkCommands`, `CodeCommands`, `PackageCommands` in `Cli/Commands/` (each builds a `PlanItemRef` from the group's usual identity)
- [ ] T149 [A7] REFACTOR: Share the "revert verb" builder across groups; run the CLI unit suite
- [ ] T150 [P] [A7] RED [unit]: `PlanChangeItemViewModelTests.Revert_OneChange_RevertsWithoutAsking`, `Revert_ABoxWithThreeChanges_AsksWithTheCount`; `MapLevelViewModelTests.BoxMenu_ChangedBoxUnderAPlan_HasRevertChange`, `BoxMenu_UnchangedBox_HasNoRevertChange` in `DeskT/ViewModels/` — fail: no Revert Change
- [ ] T151 [A7] GREEN: Add Revert Change to `PlanChangeItemViewModel` and the box and line menus in `Desk/ViewModels/MapLevelViewModel.cs`; confirmation text in `Desk/Text/DialogText.cs`
- [ ] T152 [P] [A7] RED [headless UI]: `PlanChangesTests.RevertChange_FromABoxMenu_PutsItBack` in `UiT/PlanChangesTests.cs` — fails: no menu item
- [ ] T153 [A7] GREEN: Whatever the UI test still needs
- [ ] T154 [A7] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Phase 10: [A8] Flag changes that no longer line up

**Goal:** A plan change whose item is gone, that a rule now refuses, or that the code now has, is
flagged with a reason: on its DTO (`Problem`), in the change tree, in the CLI (`planProblem`), and
as a warning badge on the map.
**Test on its own:** remove, outside the plan, a component the plan renames; reopen the plan; the
change shows its warning and reason everywhere. Generate code that now has a planned class; the
class's change reads "This already exists in the code."

- [ ] T155 [P] [A8] RED [unit]: `OverlayMergeTests.Build_AChangedEntryWhoseItemIsGone_IsFlagged`, `Build_AnEntryARuleRefuses_IsFlaggedWithTheRulesMessage`, `Build_AnAddedTypeTheCodeNowHas_IsFlaggedAlreadyInCode`, `Build_AnAddedBuildUnitWhoseCodePathIsTaken_IsFlaggedAlreadyInCode`, `Build_AFlaggedEntry_IsLeftOutOfTheShownSystem` in `CoreT/Planning/OverlayMergeTests.cs` — fail: no flags
- [ ] T156 [A8] GREEN: Add `PlanFlag`, `OverlayMerge.AlreadyInCodeReason`, and the flag checks (already-in-code first, then item present, then the `SoftwareSystem` method) in `Core/Planning/OverlayMerge.cs`, `PlannedSystem.cs`
- [ ] T157 [P] [A8] RED [unit]: `SystemMapperTests.ToDto_AFlaggedItem_HasItsProblem`; `PlannedSystemTests.ChangeTree_AFlaggedAddedEntry_IsListedWithItsProblem`; `OpenSystemPlanTests.PlannedView_AfterGeneratingCode_FlagsWhatNoLongerLinesUp` — fail: problems aren't mapped
- [ ] T158 [A8] GREEN: Map `Problem` in `Core/ApiAdapters/SystemMapper.cs`, `CodeMapMapper.cs`, `PlanMapper.cs`; keep flagged `Added` entries in `ChangeTree`
- [ ] T159 [A8] REFACTOR: Tidy; run the Core unit suite
- [ ] T160 [P] [A8] RED [unit]: `OutputMapperPlanTests.AFlaggedItem_WritesPlanProblem` and `SystemCommandsPlanTests.Show_AFlaggedChange_HasPlanProblem` in `CliT/` — fail: no field
- [ ] T161 [A8] GREEN: Add `planProblem` in `Cli/Output/OutputMapper.cs`, `PlanChangeOutput.cs`
- [ ] T162 [A8] REFACTOR: Tidy; run the CLI unit suite
- [ ] T163 [P] [A8] RED [unit]: `MapBoxViewModelTests.Problem_UnderAPlan_ShowsAWarningBadgeWithTheReason` and `PlanChangeItemViewModelTests.Problem_IsShown` in `DeskT/ViewModels/` — fail: no badge
- [ ] T164 [A8] GREEN: Show the flag as a `ShownBadge` with a tooltip in `Desk/ViewModels/MapBoxViewModel.cs`, `MapLineViewModel.cs`, `Desk/Map/MapCanvas.Status.cs`, and in `PlanChangesPanel.axaml`
- [ ] T165 [P] [A8] RED [headless UI]: `PlanFlagTests.OpenPlan_AChangeWhoseItemIsGone_ShowsAWarningBadge` in `UiT/PlanFlagTests.cs` — fails: no badge drawn
- [ ] T166 [A8] GREEN: Whatever the UI test still needs
- [ ] T167 [A8] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Final Phase: Polish

- [ ] T168 [P] RED [unit]: `DescribeCommandTests.Describe_CoversPlanOptionsPlanIdPlanStatusAndTheNewVerbs` and `ManCommandTests.Man_MentionsVizarchitectPlan` in `CliT/Commands/` — fail: not described
- [ ] T169 GREEN: Describe `--plan`, `--no-plan`, `VIZARCHITECT_PLAN`, `planId`, `planStatus`, `planProblem` and the new verbs in `Cli/Commands/DescribeCommand.cs`, `Cli/Text/CliText.cs`; update `docs/cli/commands.md`, `docs/cli/answers-and-failures.md`, `docs/cli/vizarchitect.1`, and add `docs/cli/guides/plans.md`
- [ ] T170 REFACTOR: Tidy; run `ShippedDocsTests` and the CLI unit suite
- [ ] T171 [P] RED [unit]: `MainWindowViewModelPlanTests.ReadOnly_TurnsOffPlanWritesButKeepsOpenAndClosePlan` in `DeskT/ViewModels/` — fails: plan commands ignore `CanEdit`
- [ ] T172 GREEN: Tie New/Edit/Delete Plan, the palette, Apply and Revert Change to `CanEdit` in `Desk/ViewModels/`
- [ ] T173 [P] RED [headless UI]: `ReadOnlyTests.ReadOnly_WithAPlanOpen_PaletteAndPlanWritesAreOff` in `UiT/ReadOnlyTests.cs` — fails until T172
- [ ] T174 REFACTOR: Tidy; run the desktop unit and UI suites
- [ ] T175 [P] Apply every change in `architecture/doc-changes.md` to `docs/architecture/` (services, diagram, external dependencies, module docs, component docs, the D6 exception)
- [ ] T176 [P] Write the domain docs from the request: `/mich-docs-init-domain-concept "Plan" Planning`, `/mich-docs-init-domain-concept "Plan Change" Planning`, and the redefinitions listed under **Domain changes** in `request.md`
- [ ] T177 Run `dotnet test VizArchitect.sln`; everything passes

---

## Dependencies (action completion order)

```text
Setup (T001–T008) → Foundational (T009–T013)
  → A1 Start/edit/delete
    → A2 Open/close + run under a plan
      → A3 Change today's items within a plan
        → A4 Show statuses
          ├→ A5 Code items and packages
          ├→ A6 List changes
          │    → A7 Revert (uses the tree's counts in the desktop)
          └→ A8 Flags (needs A4's Problem fields; A5 for "already in code" on code items)
            → Polish
```

- A5, A6 and A8 can go in parallel once A4 is done (A8's code-item flag tests wait for A5's
  `CodeNodeEntry`).
- A7 needs A6 for the desktop's "N changes" count; its Core and CLI parts only need A3.

## Parallel examples

- **Setup:** T001, T002, T006, T007 together.
- **A1:** the Core RED tasks T014–T016 and T018, the storage RED tasks T021–T024, and the CLI RED
  tasks T030–T032 can be written together; the desktop RED tasks T035, T037, T039 and T040 together.
- **A2:** T043/T044 (Core), T049/T051/T053 (CLI) and T056/T058/T060 (desktop) in three tracks.
- **A3:** T065, T066 and T068 together; T073 and T074 together.
- **A4:** Core (T086–T091), CLI (T093–T094) and the desktop's `PlanLook` (T096–T097) in three tracks.
- **A5:** the adapter track (T103–T107), the Core track (T108–T118), then CLI (T119–T123) and desktop
  (T124–T132) in parallel.
- **A6:** Core first (T133–T135), then CLI (T136–T138) and desktop (T139–T143) in parallel.
- **A7:** CLI (T147–T149) and desktop (T150–T154) in parallel after T144–T146.
- **A8:** CLI (T160–T162) and desktop (T163–T167) in parallel after T155–T159.
- **Polish:** T168, T171, T175, T176 together.

## Implementation strategy

1. **First increment: Setup, Foundational, A1, A2, A3.** Agents and architects can start, open,
   change and save plans with today's items, and close them to see the actual state again. It works
   end to end, without colors.
2. **A4**: colors and `planStatus`; this is when a plan becomes reviewable.
3. **A6 and A7**: the change list and revert, the reviewer's and planner's tools.
4. **A8**: flags, so plans stay honest as the code moves.
5. **A5**: code items, packages, the palette and details panel; the largest slice, so it ships on
   its own.
6. **Polish**: help text, CLI docs, read-only mode, architecture and domain docs.

Ship and commit after each step; each keeps the full suite green.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before
  its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking:** added a headless UI test for Find results' status colors (T100), since
that changes what a dialog shows (C5); added the C# adapter's registration test (T105) for D4's
separate port (C2, C5); added read-only behavior for plan commands (T171–T173), which the desktop
class diagram notes but no task covered (C2); added `DiscardUnsavedChanges` to A2's Core tests
(T044), from the save-before-leaving answers (C3); marked T022 and T082 as guard tests (C4).
