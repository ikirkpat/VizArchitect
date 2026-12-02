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

- [x] T001 [P] Add `PlanStatus` enum (`New`, `Removed`, `Modified`, `Renamed`, `Moved`, `Unchanged`) with XML docs in `Common/PlanStatus.cs`
- [x] T002 [P] Add Api DTOs with `<param>` docs: `PlanStatusDto` (`readonly record struct`: `Statuses`, `Problem`), `PlanDto`, `PlanChangeDto`, `PlanItemRef` (struct with `ForSystem`, `ForComponent`, `ForBuildUnit`, `ForExternalSystem`, `ForBox`, `ForLink`), `PlanningHelpDto`, `PlanningKindDto`, `PlanningDetailDto` in `Api/`
- [x] T003 Add `PlanStatusDto? PlanStatus = null` as the last optional parameter on `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto`, and `Description` / `Details` (optional) on `CodeBoxDto`, in `Api/*.cs`
- [x] T004 Add the new `IOpenSystem` members from `architecture/core/api-contract.md` (signatures and `<exception>` docs only) to `Api/IOpenSystem.cs`; add throwing `NotImplementedException` stubs to `Core/ApiAdapters/OpenSystemApi.cs` so the solution builds
- [x] T005 Add the same members to `Fakes/FakeOpenSystem.cs`, recording calls and returning settable values (`Plans`, `OpenPlanId`, `PlanChanges`, `PlanningHelpFor`)
- [x] T006 [P] Add `ICodePlanningHelp`, `CodePlanningInfo`, `CodeKindHelp`, `CodeDetailField` (records, XML docs) in `Port/`
- [x] T007 [P] Add `FakeCodePlanningHelp` (scripted help and keys per adapter ID) in `CoreT/Fakes/FakeCodePlanningHelp.cs`
- [x] T008 Run `dotnet test VizArchitect.sln`; every existing test still passes

## Phase 2: Foundational

The plan item reference and plan file name every action uses.

- [x] T009 [P] RED [unit]: `PlanItemRefTests.IsInside_ATypeInsideABuildUnit_IsTrue` and `ParentOf_AMember_IsItsType` in `CoreT/Planning/PlanItemRefTests.cs` — fails today: `Core/Planning/PlanItemRef.cs` doesn't exist
- [x] T010 GREEN: Add `PlanItemRef` record (kind, component ID, ID, code owner, code key, link) with `ForComponent`, `ForBuildUnit`, `ForExternalSystem`, `ForSystem`, `ForCode`, `ForPackage`, `ForLink`, `ParentOf`, `IsInside` in `Core/Planning/PlanItemRef.cs`
- [x] T011 [P] RED [unit]: `ItemRefTests.ForPlan_NamesThePlansFile` in `CoreT/Storage/ItemRefTests.cs` — fails today: `ItemRef.ForPlan` doesn't exist
- [x] T012 GREEN: Add `ItemRef.ForPlan(ItemId)` and `JsonSystemFolderStore.PlansFolderName = "plans"` in `Core/Storage/ItemRef.cs`, `Core/Storage/JsonSystemFolderStore.cs`
- [x] T013 REFACTOR: Tidy T010–T012 (names, XML docs); run `dotnet test tests/Core/VizArchitect.Core.Tests`

---

## Phase 3: [A1] Start, edit and delete a plan

**Goal:** Plans exist, are saved as `plans/<id>.json`, and can be started, edited and deleted in
Core, the CLI (`system edit`, `system show`) and the desktop (Plan → New / Edit / Delete).
**Test on its own:** start a plan in each app, save, reopen the folder, see it in `Plans`; edit its
title; delete it and see `plans/<id>.json` gone.

### Core: domain and changes

- [x] T014 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.AddPlan_WithAValidIdAndTitle_AddsItWithCreatedAndUpdatedTimes` in `CoreT/Systems/SoftwareSystemPlanTests.cs` — fails: `SoftwareSystem.Plans` / `Plan` don't exist
- [x] T015 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.AddPlan_WithATakenId_Throws`, `AddPlan_WithABlankTitle_Throws`, `AddPlan_WithABadId_Throws` — fail: no rules yet
- [x] T016 [P] [A1] RED [unit]: `SoftwareSystemPlanTests.EditPlan_ChangesIdTitleDescriptionAndLinks_KeepsCreatedAt_SetsUpdatedAt` and `RemovePlan_RemovesIt` — fail: methods don't exist
- [x] T017 [A1] GREEN: Add `Plan` (ID, title, description, links, created, updated, `Entries` empty for now) in `Core/Planning/Plan.cs`, and `Plans`, `AddPlan`, `EditPlan`, `RemovePlan` with the ID/title rules (messages as constants) in `Core/Systems/SoftwareSystem.Plans.cs`; times from an `IClock` passed by the change
  - *Changed:* `Plan.Entries` is added in T069 with the entry types (T067), rather than as an empty placeholder here; there's no `PlanEntry` type yet to hold.
- [x] T018 [P] [A1] RED [unit]: `PlanChangeTests.StartPlanChange_AddsThePlan_AndWritesItsFile`, `EditPlanChange_WithANewId_WritesTheNewFileAndDeletesTheOld`, `DeletePlanChange_DeletesItsFile` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: changes don't exist
- [x] T019 [A1] GREEN: Add `StartPlanChange`, `EditPlanChange`, `DeletePlanChange` (each `FilesToWrite` / `FilesToDelete` with `ItemRef.ForPlan`) in `Core/Editing/Changes/`
- [x] T020 [A1] REFACTOR: Tidy `Plan`, `SoftwareSystem.Plans.cs` and the three changes; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### Core: storage

- [x] T021 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Save_APlan_WritesPlansIdJsonAndLoadReadsItBack` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: the store ignores plans
- [x] T022 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Load_AVersion5FolderWithoutPlans_OpensWithNone` — **guard test** (passes today; keeps old folders opening)
- [x] T023 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Load_APlanFileWhoseNameDoesNotMatchItsId_ThrowsSystemFolderExceptionNamingTheFile` and `Load_UnparsablePlanFile_ThrowsNamingTheFile` — fail: plans aren't read
- [x] T024 [P] [A1] RED [integration]: `JsonSystemFolderStorePlanTests.Save_DeletePlan_RemovesTheFile` — fails: plan deletes aren't handled
- [x] T025 [A1] GREEN: Add `PlanFileDocument` (and an empty `entries` list) in `Core/Storage/PlanFileDocument.cs`; read and write `plans/` in `Core/Storage/JsonSystemFolderStore.cs`; `FormatVersion` = 6; `SoftwareSystem.Restore` takes plans
- [x] T026 [A1] REFACTOR: Keep `JsonSystemFolderStore` methods short (extract plan read/write helpers); run `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`

### Core: Api

- [x] T027 [P] [A1] RED [unit]: `OpenSystemApiPlanTests.StartPlan_AddsThePlanAndOpensIt`, `EditPlan_ChangesItsDetails`, `DeletePlan_RemovesItAndClosesItWhenOpen`, `Plans_ListsEveryPlanAsPlanDto` in `CoreT/ApiAdapters/OpenSystemApiPlanTests.cs` — fail: stubs throw `NotImplementedException`
- [x] T028 [A1] GREEN: Implement `Plans`, `StartPlan`, `EditPlan`, `DeletePlan` in `Core/ApiAdapters/OpenSystemApi.cs` and `PlanMapper.ToDto` in `Core/ApiAdapters/PlanMapper.cs` (StartPlan calls `OpenSystem.OpenPlan`, built in A2; until then it only records the open plan ID on `OpenSystem`)
  - *Note:* `OpenSystem.OpenPlan` is a plain set here, and `OpenSystem.Apply` makes the open plan follow an ID change and close on delete (`FollowOpenPlan`), so T043's "removing the open plan closes it" passes once written.
- [x] T029 [A1] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [x] T030 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Edit_StartPlan_StartsItAndAnswersWithPlan`, `Edit_PlanTitleAndLinks_EditsTheOpenPlan`, `Edit_PlanNewId_RenamesIt`, `Edit_DeletePlan_DeletesIt` in `CliT/Commands/SystemCommandsPlanTests.cs` — fail: options don't exist
- [x] T031 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Edit_StartPlanWithPlanOption_IsAUsageError` and `Edit_DeletePlanWithOtherPlanOptions_IsAUsageError` — fail: no such checks
- [x] T032 [P] [A1] RED [unit]: `SystemCommandsPlanTests.Show_ListsPlansIdAndTitle` — fails: `plans` not printed
- [x] T033 [A1] GREEN: Add `--start-plan`, `--plan-new-id`, `--plan-title`, `--plan-description`, `--plan-link`, `--delete-plan` to `system edit`, and `plans` to `system show`, in `Cli/Commands/SystemCommands.cs`, `Cli/Commands/OptionNames.cs`, `Cli/Text/CliText.cs`; add `PlanOutput`, `PlanSummaryOutput` in `Cli/Output/`
  - *Changed:* the plain `--plan` option and `CommandCall.PlanId` came in here, since editing and deleting a plan name it; T050 adds `PlanChoice` (the `VIZARCHITECT_PLAN` fallback and `--no-plan`). The plan options live in `Cli/Commands/PlanOptions.cs` and `PlanEdit.cs` rather than in `SystemCommands`.
- [x] T034 [A1] REFACTOR: Tidy `SystemCommands` (one builder method per option group); run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [x] T035 [P] [A1] RED [unit]: `PlanDialogViewModelTests.Ok_WithIdTitleDescriptionAndLinks_StartsThePlan`, `Ok_WhenCoreRefuses_KeepsTheDialogOpenWithTheReason`, `Edit_FillsTheFieldsFromTheOpenPlan` in `DeskT/ViewModels/PlanDialogViewModelTests.cs` — fail: view model doesn't exist
- [x] T036 [A1] GREEN: Add `PlanDialogViewModel` (a `RuleCheckedDialogViewModel`) in `Desk/ViewModels/PlanDialogViewModel.cs`, `PlanDialog.axaml(.cs)` in `Desk/Views/`, `IDialogService.ShowPlanDialog` in `Desk/Dialogs/`, text in `Desk/Text/DialogText.cs`
  - *Changed:* no `ShowPlanDialog`; the dialog goes through the existing `IDialogService.ShowDialog`, with a `PlanDialogViewModel` branch in `AvaloniaDialogService.CreateDialogFor`, as every other app dialog does.
- [x] T037 [P] [A1] RED [unit]: `MainWindowViewModelPlanTests.NewPlan_ShowsThePlanDialog`, `EditPlan_IsOffWithNoPlanOpen`, `DeletePlan_Confirmed_DeletesTheOpenPlanThenSaves`, `DeletePlan_Cancelled_ChangesNothing`, `DeletePlan_OnASystemNeverSaved_DoesNotSave` in `DeskT/ViewModels/MainWindowViewModelPlanTests.cs` — fail: commands don't exist
- [x] T038 [A1] GREEN: Add the Plan menu commands `NewPlan`, `EditPlan`, `DeletePlan` (confirm, `DeletePlan`, then `Save` when the folder exists) to `Desk/ViewModels/MainWindowViewModel.cs`; Plan menu in `Desk/Views/MainWindow.axaml`; text in `Desk/Text/WindowText.cs`
- [x] T039 [P] [A1] RED [headless UI]: `PlanTests.PlanNewPlan_FillTheDialog_TitleShowsThePlanAndStar` in `UiT/PlanTests.cs` — fails: no Plan menu
- [x] T040 [P] [A1] RED [headless UI]: `PlanTests.PlanDeletePlan_Confirm_PlanGoesAndTitleDropsIt` — fails: no Delete Plan…
  - *Note:* the Plan menu came with T038, so T039 failed only on the window title and T040 passed when written; it guards the title once T041 adds the plan to it.
- [x] T041 [A1] GREEN: Wire the window title (`MainWindowViewModel.Title`: system — plan title) and whatever the UI tests still need in `Desk/ViewModels/MainWindowViewModel.cs`, `Desk/Views/MainWindow.axaml`
- [x] T042 [A1] REFACTOR: Tidy the desktop plan commands and dialog; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`

---

## Phase 4: [A2] Open and close a plan, and run under one

**Goal:** One plan is open at a time in the desktop (asking to save before leaving), and any CLI
command runs under the plan named by `--plan` or `VIZARCHITECT_PLAN`, with `planId` on every answer.
**Test on its own:** open and close a plan in the desktop and see the title change and the save
question; run `system show --plan p1` and see `"planId": "p1"`, and a failing command with
`--plan nope` still carry `planId`.

### Core

- [x] T043 [P] [A2] RED [unit]: `OpenSystemPlanTests.OpenPlan_SetsOpenPlanIdAndRaisesChanged`, `OpenPlan_WithNoSuchPlan_Throws`, `ClosePlan_ClearsIt`, `RemovingTheOpenPlan_ClosesIt` in `CoreT/Editing/OpenSystemPlanTests.cs` — fail: members don't exist
- [x] T044 [P] [A2] RED [unit]: `OpenSystemPlanTests.DiscardUnsavedChanges_DropsPendingChangesReloadsTheFolderAndLetsGoOfTheLock`, `DiscardUnsavedChanges_KeepsTheOpenPlanWhenItStillExists`, `DiscardUnsavedChanges_OnASystemNeverSaved_DoesNothing` — fail: method doesn't exist
- [x] T045 [A2] GREEN: Add `OpenPlanId`, `OpenPlan`, `ClosePlan`, `DiscardUnsavedChanges` to `Core/Editing/OpenSystem.cs` (reuse `UseReloaded`; close the plan in `RaiseChanged` when it's gone)
  - *Note:* the delete branch of `FollowOpenPlan` moved into `RaiseChanged` (closes the open plan whenever it's gone, including after a reload). `DiscardUnsavedChanges` keeps `MarkedNew`, which lasts until the system is closed.
- [x] T046 [P] [A2] RED [unit]: `OpenSystemApiPlanTests.OpenPlan_ClosePlan_OpenPlanId_DiscardUnsavedChanges_PassThrough` in `CoreT/ApiAdapters/OpenSystemApiPlanTests.cs` — fail: stubs throw
- [x] T047 [A2] GREEN: Implement them in `Core/ApiAdapters/OpenSystemApi.cs`; make `StartPlan` open the new plan
- [x] T048 [A2] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [x] T049 [P] [A2] RED [unit]: `PlanChoiceTests.From_OptionWins`, `From_FallsBackToVizarchitectPlan`, `From_NoPlanIgnoresTheVariable`, `From_BlankIsNull` in `CliT/Running/PlanChoiceTests.cs` — fail: `PlanChoice` doesn't exist
- [x] T050 [A2] GREEN: Add `PlanChoice` in `Cli/Running/PlanChoice.cs`; `--plan` and `--no-plan` (recursive) in `Cli/Commands/CliOptions.cs`; `PlanId` on `Cli/Running/CommandCall.cs`; usage error for both together
  - *Changed:* `PlanChoice.From` returns the trimmed ID text (`CommandCall.PlanId` is text since T033; the runner parses it). The `--plan` + `--no-plan` check is `CliOptions.MisuseOf`, called from `CommandTree.Run`, since a root validator doesn't run for subcommands. `system edit --start-plan` uses only the `--plan` option, ignoring `VIZARCHITECT_PLAN`. Added `SystemCommandsPlanTests.Edit_StartPlan_IgnoresVizarchitectPlan` and `PlanWithNoPlan_IsAUsageError`.
- [x] T051 [P] [A2] RED [unit]: `AnswerWriterTests.Ok_WithAPlanId_WritesItAtTheRoot`, `Fail_WithAPlanId_WritesItAtTheRoot`, `Ok_WithoutAPlan_LeavesPlanIdOut`, `Ok_TextUnderAPlan_StartsWithPlanLine` in `CliT/Output/AnswerWriterTests.cs` — fail: no `planId`
- [x] T052 [A2] GREEN: Add `planId` to `OkAnswer` / `FailAnswer` and the text line in `Cli/Output/AnswerWriter.cs`
- [x] T053 [P] [A2] RED [unit]: `SystemFolderRunnerTests.Read_WithAPlan_OpensItBeforeAnswering`, `Read_WithNoSuchPlan_FailsAsRuleWithPlanId`, `Change_WhenLocked_FailsWithPlanId` in `CliT/Running/SystemFolderRunnerTests.cs` — fail: runner doesn't open plans
- [x] T054 [A2] GREEN: Open the plan after `Open` and pass `call.PlanId` to every `AnswerWriter` call in `Cli/Running/SystemFolderRunner.cs`; `--start-plan` answers with the new plan's ID
  - *Note:* every answer's `planId` is the plan open after the command (so a renamed or new plan shows its new ID), else the one called under. With `--start-plan` the runner opens no plan first; `PlanEdit` still rejects an explicit `--plan` as a usage error.
- [x] T055 [A2] REFACTOR: Tidy `SystemFolderRunner`; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [x] T056 [P] [A2] RED [unit]: `UnsavedWorkGuardTests.ConfirmSwitchPlan_NothingUnsaved_GoesOn`, `ConfirmSwitchPlan_Save_SavesThenGoesOn`, `ConfirmSwitchPlan_Discard_DiscardsUnsavedChangesThenGoesOn`, `ConfirmSwitchPlan_Cancel_Stays`, `ConfirmSwitchPlan_NeverSaved_OffersNoDiscard` in `DeskT/ViewModels/UnsavedWorkGuardTests.cs` — fail: method doesn't exist
- [x] T057 [A2] GREEN: Add `ConfirmSwitchPlan` to `Desk/ViewModels/UnsavedWorkGuard.cs`; `AskUnsaved(canDiscard)` in `Desk/Dialogs/IDialogService.cs`, `AvaloniaDialogService.cs`, `UnsavedChangesDialog.axaml(.cs)`
- [x] T058 [P] [A2] RED [unit]: `OpenPlanDialogViewModelTests.Lists_EveryPlanByTitle` and `Ok_ReturnsThePickedPlan` in `DeskT/ViewModels/OpenPlanDialogViewModelTests.cs` — fail: doesn't exist
- [x] T059 [A2] GREEN: Add `OpenPlanDialogViewModel`, `OpenPlanDialog.axaml(.cs)`, `IDialogService.PickPlan`
  - *Changed:* no `PickPlan`; the dialog goes through the generic `IDialogService.ShowDialog` (as T036 did for the plan dialog), and the view model's `Picked` gives back the plan.
- [x] T060 [P] [A2] RED [unit]: `MainWindowViewModelPlanTests.OpenPlan_PicksThenAsksToSaveThenOpens`, `ClosePlan_AsksToSaveThenCloses`, `NewPlan_WhileAPlanIsOpenWithUnsavedWork_AsksToSaveFirst`, `OpenPlan_FromTheActualStateWithUnsavedWork_AsksToSaveFirst`, `Title_ShowsTheOpenPlansTitle` — fail: commands don't exist
- [x] T061 [A2] GREEN: Add `OpenPlan`, `ClosePlan` commands, `IsPlanOpen`, the guard before New/Open/Close, and the title in `Desk/ViewModels/MainWindowViewModel.cs`; menu items in `MainWindow.axaml`
- [x] T062 [P] [A2] RED [headless UI]: `PlanTests.PlanOpenPlan_PickAPlan_TitleShowsIt` and `PlanTests.PlanClosePlan_WithUnsavedWork_AsksSaveDiscardCancel` in `UiT/PlanTests.cs` — fail: no menu items
  - *Note:* passed on write: T061 already added the menu items, as it says to.
- [x] T063 [A2] GREEN: Anything left for the UI tests (key bindings, enabling Open/Close Plan while read-only) in `Desk/Views/MainWindow.axaml(.cs)`
  - *Note:* nothing left: Open/Close Plan's `CanExecute` doesn't check read-only (T061), and no key bindings were designed.
- [x] T064 [A2] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and the UI suite

---

## Phase 5: [A3] Change today's items within a plan

**Goal:** While a plan is open, today's writes (system details, components, build units, external
systems, hand-made links) become plan entries, and reads show the shown system (actual state +
plan, removed items kept).
**Test on its own:** open a plan, add a component and remove another in either app; `Current`
shows both (the removed one still there); with the plan closed, the actual state is unchanged.

### Core: entries, folding, merging

- [x] T065 [P] [A3] RED [unit]: `OverlayMergeTests.Build_AnAddedComponent_IsInTheShownSystem`, `Build_ARemovedComponent_StaysInTheShownSystemMarkedRemoved`, `Build_AChangedComponent_HasItsNewNameAndId`, `Build_AppliesRemovalsThenChangesThenAdditionsParentsFirst` in `CoreT/Planning/OverlayMergeTests.cs` — fail: `OverlayMerge` doesn't exist
  - *Changed:* the order test is `Build_AppliesChangesThenRemovalsThenAdditionsParentsFirst`. A removed item keeps its ID and name taken, so removing first frees nothing; applying parent changes first means a removal is marked at the item's shown place. Added `Build_AnEntryARuleRefuses_IsFlaggedWithCoresReason`.
- [x] T066 [P] [A3] RED [unit]: `SoftwareSystemCopyTests.Copy_IsIndependentOfTheOriginal` and `MarkRemoved_KeepsTheItemAndItsIdTaken` in `CoreT/Systems/SoftwareSystemCopyTests.cs` — fail: methods don't exist
- [x] T067 [A3] GREEN: Add `SoftwareSystem.Copy`, `MarkRemoved`, `IsRemoved` in `Core/Systems/SoftwareSystem.Plans.cs`; `PlanEntry` (abstract record: `Item`, `Change`, `Rank`, `ApplyTo`) and `ComponentEntry`, `BuildUnitEntry`, `ExternalSystemEntry`, `SystemDetailsEntry`, `LinkEntry` in `Core/Planning/Entries/`; `OverlayMerge.Build` and `PlannedSystem` (shown system only for now) in `Core/Planning/`
  - *Changed:* entries are keyed by the item's place in the actual state (an added item by its new place); `ShownPlaces` maps actual places to shown places and back, so a child entry finds its parent after the parent is renamed. Each entry holds a field dictionary (`PlanFields`): all fields for an added item (its ID is in the key), only the differing ones for a changed item. `Plan.Entries` and `Plan.WithEntries` came in here (T069 planned them). Added `SoftwareSystem.ComponentWithId`, `BuildUnitWithId`, `ExternalSystemWithId` so entries read current values with Core's own "no such item" messages, and `PlanItemRef.WithParents` / `ToEnd` for the place mapping.
- [x] T068 [P] [A3] RED [unit]: `PlanEditorTests.Fold_AddWithNoEntry_MakesAdded`, `Fold_EditOfAnAddedItem_StaysAdded`, `Fold_RemoveOfAnAddedItem_DropsItAndItsInsideEntries`, `Fold_EditOfAnExistingItem_MakesChangedWithOnlyTheDifferingFields`, `Fold_EditBackToTheActualValues_DropsTheEntry`, `Fold_RemoveOfAChangedItem_MakesRemoved`, `Fold_RenameOfAParent_RekeysEntriesInsideIt` in `CoreT/Planning/PlanEditorTests.cs` — fail: `PlanEditor` doesn't exist
  - *Changed:* since entries are keyed by the actual state (T067), only renaming an *added* parent re-keys entries inside it, so the rename test uses an added component. Added `Fold_EditOfARemovedItem_Throws` (`PlanEditor.RemovedItemReason`).
- [x] T069 [A3] GREEN: Add `PlanEditor.Fold` in `Core/Planning/PlanEditor.cs`; `Plan.Entries` becomes real; `SoftwareSystem.SetPlanEntry` / `RemovePlanEntries` in `Core/Systems/SoftwareSystem.Plans.cs`
  - *Changed:* one `SoftwareSystem.SetPlanEntries(planId, entries, now)` replaces the folded list (folding already drops entries). `PlanEdit` / `PlanEditKind` name the edit; `PlanItemRef` gained `WithId`, `Rekeyed` and `IsUnder`.
- [x] T070 [P] [A3] RED [unit]: `PlanChangeTests.SetPlanEntryChange_FoldsTheEditAndWritesThePlanFile`, `SetPlanEntryChange_WhenTheMergedEntryWouldBeFlagged_ThrowsAndChangesNothing`, `SetPlanEntryChange_UpdatesThePlansUpdatedAt` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: change doesn't exist
- [x] T071 [A3] GREEN: Add `SetPlanEntryChange` in `Core/Editing/Changes/SetPlanEntryChange.cs`
- [x] T072 [A3] REFACTOR: Tidy `Planning/` (one entry kind per file, `Rank` as a small table); run `dotnet test tests/Core/VizArchitect.Core.Tests`

### Core: storage of entries

- [x] T073 [P] [A3] RED [integration]: `JsonSystemFolderStorePlanTests.Save_APlanWithEveryEntryKind_LoadsTheSameEntries` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: entries aren't written
- [x] T074 [P] [A3] RED [integration]: `JsonSystemFolderStorePlanTests.Load_AnEntryWhoseItemIsGone_LoadsWithoutError` — fails: entries aren't read
- [x] T075 [A3] GREEN: Add `PlanEntryFileDocument` (with `kind` and per-kind fields) and its mapping in `Core/Storage/PlanEntryFileDocument.cs`, `Core/Storage/JsonSystemFolderStore.cs`
  - *Changed:* an entry is `{ change, item, fields? }`; the item is a `PlanItemFileDocument` (kind plus only the parts its kind needs), and a link's item holds a `PlanLinkFileDocument` with two item documents for its ends. The mapping went straight into `PlanFiles` (T076's goal); an entry with a bad ID is a `SystemFolderException` naming the file.
- [x] T076 [A3] REFACTOR: Move the entry mapping into a `PlanFiles` helper like `CodeFiles`; run the integration suite

### Core: plan mode and reads

- [x] T077 [P] [A3] RED [unit]: `OpenSystemPlanTests.PlannedView_WithAPlanOpen_IsRebuiltOnChanged` and `PlannedView_WithNoPlanOpen_IsNull` in `CoreT/Editing/OpenSystemPlanTests.cs` — fail: no `PlannedView`
- [x] T078 [A3] GREEN: Add `PlannedView` (rebuilt on `Changed` and reload) to `Core/Editing/OpenSystem.cs`
- [x] T079 [P] [A3] RED [unit]: `OpenSystemApiPlanTests.AddComponent_WithAPlanOpen_AddsAPlanEntryNotAComponent`, `EditBuildUnit_WithAPlanOpen_ChangesThePlan`, `RemoveExternalSystem_WithAPlanOpen_ChangesThePlan`, `EditSystemDetails_WithAPlanOpen_ChangesThePlan`, `AddIntegration_WithAPlanOpen_ChangesThePlan`, `Current_WithAPlanOpen_ShowsTheShownSystem`, `GenerateCode_WithAPlanOpen_ChangesTheActualState` — fail: writes still go to the actual state
  - *Note:* `GenerateCode_WithAPlanOpen_ChangesTheActualState` passed on write (generation always wrote to the actual state); kept as a guard.
- [x] T080 [A3] GREEN: Add `ApplyEdit` to `Core/ApiAdapters/OpenSystemApi.cs` (plan open → `SetPlanEntryChange`), and read `Current`, `CodeMapFor`, `Find`, `LinkTargetsFor` from `PlannedView.Shown` when a plan is open
- [x] T081 [A3] REFACTOR: Tidy `OpenSystemApi` (one helper picks the system to read); run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [x] T082 [P] [A3] RED [unit]: `ComponentCommandsTests.Add_UnderAPlan_ChangesThePlanAndListShowsIt` and `BuildUnitCommandsTests.Remove_UnderAPlan_ListStillShowsIt` in `CliT/Commands/` — **guard test** once A2 and the Core work are in (the commands need no change); keep as proof
  - *Note:* passed on write, as planned. `FakeOpenSystem.RemoveBuildUnit` now keeps the build unit marked removed while a plan is open, as Core does.

### Desktop

- [x] T083 [P] [A3] RED [headless UI]: `PlanTests.AddComponent_WithAPlanOpen_ShowsItAndClosingThePlanHidesIt` in `UiT/PlanTests.cs` — fails until the map re-reads on plan open and close
  - *Note:* passed on write: every `MapLevelViewModel` already re-reads on each `Changed`, and opening or closing a plan raises it. `FakeOpenSystem` now keeps the actual `Current` while a plan is open and brings it back on `ClosePlan`, as Core does.
- [x] T084 [A3] GREEN: Re-read every level on `Changed` after `OpenPlan` / `ClosePlan` in `Desk/ViewModels/SystemMapViewModel.cs` (keeping the user's place)
  - *Note:* no change needed (see T083).
- [x] T085 [A3] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Phase 6: [A4] Show plan statuses on the map, in Find and in CLI reads

**Goal:** Every item under a plan carries its statuses (with ripple-up and rolled-up lines), drawn
green / red / yellow in the desktop and written as `planStatus` in the CLI.
**Test on its own:** open a plan with an added, a removed and a renamed item; see the colors (and a
yellow parent); `component list --plan p1` shows `planStatus` on each, `["unchanged"]` included.

### Core

- [x] T086 [P] [A4] RED [unit]: `PlannedSystemTests.StatusOf_AddedIsNew`, `StatusOf_RemovedIsRemoved_AndSoIsEverythingInside`, `StatusOf_RenamedIsRenamed`, `StatusOf_MovedIsMoved`, `StatusOf_RenamedAndMovedHasBoth`, `StatusOf_OtherFieldsIsModified`, `StatusOf_AParentOfAChangeIsModified_UpToTheSystem`, `StatusOf_UntouchedIsUnchanged` in `CoreT/Planning/PlannedSystemTests.cs` — fail: no statuses yet
  - *Changed:* `StatusOf_MovedIsMoved` and `StatusOf_RenamedAndMovedHasBoth` moved to T112: nothing can move until `MoveBuildUnit` and moved code nodes exist (T111/T113). `StatusOf` already maps the move fields (`PlanFields.ComponentId`, `PlanFields.Parent`) to `Moved`. Added `StatusOf_AnItemWhoseEntryIsFlagged_CarriesTheProblem`.
- [x] T087 [A4] GREEN: Add `PlanStatusSet` and `PlannedSystem.StatusOf` (ripple-up) in `Core/Planning/`
- [x] T088 [P] [A4] RED [unit]: `CodeMapBuilderPlanTests.Build_UnderAPlan_GivesEachBoxAndLineItsStatus`, `Build_ARolledUpLineOfOnlyNewLinks_IsNew`, `Build_ARolledUpLineOfOnlyRemovedLinks_IsRemoved`, `Build_ARolledUpLineWithMixedChanges_IsModified` in `CoreT/CodeMaps/CodeMapBuilderPlanTests.cs` — fail: the builder knows no statuses
  - *Changed:* a plan can't add code links until A5, so the new-only and mixed roll-up rules are tested on `PlanStatusSet.Combine` (`PlanStatusSetTests`), and the builder tests cover box statuses, a roll-up of only removed links (from a removed build unit) and no statuses with no plan. `CodeMapBuilder.Build` takes the `PlannedSystem` as an optional last input.
- [x] T089 [A4] GREEN: Carry statuses through `Core/CodeMaps/CodeMapBuilder.cs` and `LineTally.cs` (combine with `PlanStatusSet.Combine`)
- [x] T090 [P] [A4] RED [unit]: `SystemMapperTests.ToDto_UnderAPlan_FillsPlanStatusOnEveryItem`, `ToDto_WithNoPlan_LeavesPlanStatusNull`; `ItemFinderTests.Find_UnderAPlan_FindsNewItemsWithTheirStatus` in `CoreT/ApiAdapters/`, `CoreT/Finding/` — fail: mappers don't fill it
  - *Changed:* `ItemFinder` has no plan input, so the status half of the Find test moved to `OpenSystemApiPlanTests.Find_WithAPlanOpen_GivesEachResultItsStatus` (plus `Find_WithNoPlanOpen_LeavesStatusOut`, `CodeMapFor_WithAPlanOpen_GivesEachBoxItsStatus`). The ItemFinder test became `Find_UnderAPlan_FindsNewItemsWithTheirKind`: `FoundItem` gained a `Kind` so the Find mapping can name a code node's plan place. The mappers leave `Problem` null until T158.
- [x] T091 [A4] GREEN: Fill `PlanStatus` in `Core/ApiAdapters/SystemMapper.cs`, `CodeMapMapper.cs` and the Find mapping in `OpenSystemApi.cs`
- [x] T092 [A4] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`

### CLI

- [x] T093 [P] [A4] RED [unit]: `OutputMapperPlanTests.Component_UnderAPlan_WritesPlanStatusAsLowerCaseList`, `Unchanged_WritesUnchanged`, `NoPlan_LeavesPlanStatusOut`, `MapShowBoxesAndLines_CarryPlanStatus`, `FindItems_CarryPlanStatus` in `CliT/Output/OutputMapperPlanTests.cs` — fail: no field
- [x] T094 [A4] GREEN: Add `PlanStatusText` and `planStatus` to every output record mapped in `Cli/Output/OutputMapper.cs`
- [x] T095 [A4] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [x] T096 [P] [A4] RED [unit]: `PlanLookTests.Of_New_IsNew`, `Of_Removed_IsRemoved`, `Of_RenamedModifiedOrMoved_IsChanged`, `Of_UnchangedOrNull_IsNone` in `DeskT/ViewModels/PlanLookTests.cs` — fail: `PlanLook` doesn't exist
- [x] T097 [A4] GREEN: Add `PlanLook` in `Desk/ViewModels/PlanLook.cs`; `PlanLook` on `MapBoxViewModel`, `MapLineViewModel`, `FoundItemViewModel`
- [x] T098 [P] [A4] RED [headless UI]: `PlanColorTests.OpenPlan_NewRemovedAndChangedBoxes_AreGreenRedYellow`, `OpenPlan_ChangedExternalSystem_KeepsGrayFillWithAColoredBorder`, `OpenPlan_AChangedLine_IsColored` in `UiT/PlanColorTests.cs` (following `OwnershipColorTests`) — fail: the canvas draws blue
- [x] T099 [A4] GREEN: Add the plan brushes (dark in scope, light outside) and use them for fills, borders and lines in `Desk/Map/MapCanvas.cs`, `MapCanvas.Links.cs`, `BoxLook.cs`, `LineLook.cs`; color swatch and label on Find results in `Desk/Views/FindDialog.axaml`
  - *Changed:* the colors went straight into one `PlanBrushes` helper (`Desk/Map/PlanBrushes.cs`), so T102 has less to tidy. `MapCanvas` gained `BorderOf(boxKey)` and `StrokeOf(line)` so the tests can read the colors. The Find swatch is left to T100/T101, which test it. `PlanLook` is an enum, so `Of` lives in a separate static `PlanLooks` class (C# enums can't hold methods).
- [x] T100 [P] [A4] RED [headless UI]: `PlanColorTests.Find_UnderAPlan_ShowsEachResultsStatus` — fails: no swatch
- [x] T101 [A4] GREEN: Finish the Find result look in `Desk/Views/FindDialog.axaml`, `Desk/Text/MapText.cs`
- [x] T102 [A4] REFACTOR: Tidy the canvas color code (one `PlanBrushes` helper); run the desktop unit and UI suites

---

## Phase 7: [A5] Plan code items and packages

**Goal:** Under a plan, namespaces, folders, files, types, members, external packages and code
links can be added, edited, moved and removed, with language planning help; build units can move
to another component; the desktop palette and details panel do it on screen.
**Test on its own:** open a plan, drag a class onto a build unit's level and fill in its details;
`code add build-unit:orders/api PaymentService --kind class --plan p1` does the same from the CLI.

### Port and C# adapter

- [x] T103 [P] [A5] RED [integration]: `CSharpPlanningHelpTests.Help_ListsCSharpTypeAndMemberLabelsAndDetails` and `KeyFor_APlannedClass_MatchesTheKeyTheAdapterReadsOnceWritten` (write the class to a sample project, read it, compare) in `PortNetIT/CSharpPlanningHelpTests.cs` — fail: `CSharpPlanningHelp` doesn't exist
- [x] T104 [A5] GREEN: Add `CSharpPlanningHelp` (from `CSharpKindLabels`) and `CodeKeys.For` in `PortNet/`; register it in `AddCSharpCodeAdapter`
  - *Changed:* `ICodePlanningHelp.KeyFor` gained a `kindLabel` parameter. A C# member's key prefix (`M:`, `P:`, `F:`, `E:`) depends on whether it's a method, property, field or event, and the kind alone (Member) doesn't say. `CSharpCodeAdapter.AdapterId` is now a shared static so the help and the adapter can't drift apart. The key test also checks a planned method with parameters and a property.
- [x] T105 [P] [A5] RED [integration]: `AddCSharpCodeAdapterTests.Registers_ACodePlanningHelpWithTheAdaptersId` in `PortNetIT/AddCSharpCodeAdapterTests.cs` — fails: not registered
- [x] T106 [A5] GREEN: Registration done in T104 if not already; fix to pass
- [x] T107 [A5] REFACTOR: Tidy; run `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`

### Core

- [x] T108 [P] [A5] RED [unit]: `PlanningHelpFinderTests.HelpFor_ABuildUnitWithAHelpedAdapter_GivesItsHelp`, `HelpFor_NoAdapter_GivesPlainHelp`, `KeyFor_NoHelp_MakesAKeyFromParentAndName` in `CoreT/Planning/PlanningHelpFinderTests.cs` — fail: finder doesn't exist
- [x] T109 [A5] GREEN: Add `PlanningHelpFinder` in `Core/Planning/`; register `ICodePlanningHelp` lists in `Core/ApiAdapters/ServiceCollectionExtensions.cs`
- [x] T110 [P] [A5] RED [unit]: `SoftwareSystemPlannedCodeTests.AddPlannedCodeNode_UnderAMissingParent_Throws`, `…_WithATakenKey_Throws`, `…_OfAKindThatDoesNotFitTheParent_Throws`, `MovePlannedCodeNode_ChangesItsParent`, `AddPlannedCodeLink_ThatPairsNoPoints_Throws`, `AddPlannedPackage_AddsIt`, `MoveBuildUnit_ToAnotherComponent_MovesItWithItsCode` in `CoreT/Systems/SoftwareSystemPlannedCodeTests.cs` — fail: methods don't exist
- [x] T111 [A5] GREEN: Add the `Planned…` methods and `MoveBuildUnit` in `Core/Systems/SoftwareSystem.Planning.cs`; `Description` and `Details` on `Core/Systems/CodeNode.cs`
- [x] T112 [P] [A5] RED [unit]: `OverlayMergeTests.Build_AnAddedTypeWithMembers_IsInTheShownSystem`, `Build_AMovedType_IsUnderItsNewNamespace`, `Build_AnAddedCodeLink_IsShown`, `Build_ARemovedFoundInCodeLink_IsMarkedRemoved`, `Build_AnAddedPackage_IsShown` — fail: no code entry kinds
  - *Changed:* also `PlannedSystemTests.StatusOf_MovedIsMoved` and `StatusOf_RenamedAndMovedHasBoth` (moved here from T086).
- [x] T113 [A5] GREEN: Add `CodeNodeEntry`, `ExternalPackageEntry`, code ends on `LinkEntry`, and their folding in `Core/Planning/Entries/`, `Core/Planning/PlanEditor.cs`; storage fields in `Core/Storage/PlanEntryFileDocument.cs`
  - *Changed:* also `BuildUnitEntry` moves a build unit when its `componentId` field changes, `PlanFields` gained `KindLabel`, `Version` and `DetailPrefix`, `PlanItemRef` gained `WithKeyText` (a code item's or package's key isn't an `ItemId`), and `SoftwareSystem.RequireItem` now knows code items and packages so they can be removed. Added `PlanEditorTests.Fold_EditOfAnAddedCodeItemWithANewKey_RekeysItAndTheItemsInsideIt` and `Fold_RemoveOfAnAddedCodeItem_DropsTheItemsInsideIt`, since a code item's children name it in their `parent` field, not in their own key. `PlanEntryFileDocument` needed no change: it already stores fields as a plain dictionary.
- [x] T114 [P] [A5] RED [integration]: `JsonSystemFolderStorePlanTests.Save_CodeNodePackageAndCodeLinkEntries_LoadBack` in `CoreIT/Storage/JsonSystemFolderStorePlanTests.cs` — fails: those fields aren't written
- [x] T115 [A5] GREEN: Map them in `Core/Storage/PlanFiles.cs`
  - *Note:* T114's test passed when written: `PlanFiles` already mapped code items, packages and code-link ends (built in the foundation phase). Kept as a guard; no change needed here.
- [x] T116 [P] [A5] RED [unit]: `OpenSystemApiPlanTests.AddCodeNode_WithNoPlan_ThrowsOpenAPlanFirst`, `AddCodeNode_UnderAPlan_UsesTheHelpsKey`, `EditCodeNode_MoveCodeNode_RemoveCodeNode_ChangeThePlan`, `AddExternalPackage_EditExternalPackage_RemoveExternalPackage_ChangeThePlan`, `MoveBuildUnit_UnderAPlan_ChangesThePlan`, `AddIntegration_WithCodeEndsUnderAPlan_ChangesThePlan`, `LinkTargetsFor_ACodeEndUnderAPlan_Answers`, `PlanningHelpFor_ABuildUnit_MapsTheHelp` — fail: stubs throw
- [x] T117 [A5] GREEN: Implement them in `Core/ApiAdapters/OpenSystemApi.cs`; relax `FromCodeOnlyReason` / `FoundInCodeReason` only on the shown copy
  - *Changed:* code-link targets can't be keyed by item ID, so `LinkTargets` gained `CodeVerdicts` and `LinkTargetsDto` gained `CodeTargets` (by box), filled by the new `SoftwareSystem.PlannedCodeLinkTargetsFor`. No rule needed relaxing: under a plan, code links go through `AddPlannedCodeLink` and removals through `MarkRemoved`, which never hit those two reasons. Editing a code item keeps its key unless its name, label or details change (otherwise a description edit on read code re-made its key). Moving a build unit the plan added re-keys its entry (`PlanEditorTests.Fold_MoveOfAnAddedBuildUnit_RekeysItToTheNewComponent`). Added `MoveBuildUnit_WithNoPlan_ThrowsOpenAPlanFirst`.
- [x] T118 [A5] REFACTOR: Tidy `SoftwareSystem.Planning.cs` and `OpenSystemApi`; run the Core unit and integration suites

### CLI

- [x] T119 [P] [A5] RED [unit]: `CodeCommandsPlanTests.Kinds_ListsTheHelp`, `Add_UnderAPlan_AddsTheNode`, `Add_WithNoPlan_FailsAsRule`, `Edit_Move_Remove_UnderAPlan_ChangeIt`, `Add_DetailOption_ParsesNameEqualsValue` in `CliT/Commands/CodeCommandsPlanTests.cs` — fail: verbs don't exist
- [x] T120 [A5] GREEN: Add `code kinds/add/edit/move/remove` in `Cli/Commands/CodeCommands.cs`, `PlanningKindOutput` in `Cli/Output/`, text in `Cli/Text/CliText.cs`
  - *Note:* Core's code writes return nothing, so the CLI finds the box afterwards on the level that shows it (`CodeBoxes`: the parent's level, or the step before the node on its map path), by name and label for add/edit and by ref for move. `box` is null if no level shows it. Also added `PlanningKinds` (reads `--kind` with or without «»), `DetailOptions` (repeated names make a list) and a public `ScopeText.ParseOwner`; test `Add_DetailWithoutEquals_IsAUsageError` added.
- [x] T121 [P] [A5] RED [unit]: `PackageCommandsTests.Add_Edit_Remove_UnderAPlan_ChangeIt`, `Add_WithNoPlan_FailsAsRule` in `CliT/Commands/PackageCommandsTests.cs`; `BuildUnitCommandsTests.Move_UnderAPlan_MovesIt`; `LinkCommandsTests.Add_NodeEndsUnderAPlan_AddsACodeLink`; `ScopeTextTests.ParseLinkEnd_ANodeForm_GivesACodeEnd` — fail: none exist
- [x] T122 [A5] GREEN: Add `PackageCommands` in `Cli/Commands/PackageCommands.cs` and the `package` group in `CommandTree.cs`; `build-unit move` in `BuildUnitCommands.cs`; node ends in `Cli/Running/ScopeText.cs` and `LinkCommands.cs`
  - *Note:* A `node:` end needs its kind (type or member), which the text doesn't say, so `ScopeText.ParseLinkEnd` takes a kind lookup; the commands pass `CodeBoxes.LinkKindOf`, which reads the node's box from the map. `link targets` also lists `CodeTargets`. `link add` answers a code link as given, since code links aren't in the system's links. The fake now shows build unit moves and package writes in `Current`, as the plan's view would.
- [x] T123 [A5] REFACTOR: Tidy; run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

### Desktop

- [x] T124 [P] [A5] RED [unit]: `PaletteViewModelTests.Reload_OnTheSystemLevel_OffersComponent`, `Reload_OnABuildUnitsLevel_OffersTheHelpsKinds`, `Reload_WithNoPlanOpen_IsHidden` in `DeskT/ViewModels/PaletteViewModelTests.cs` — fail: doesn't exist
- [x] T125 [A5] GREEN: Add `PaletteViewModel`, `PaletteItemViewModel` in `Desk/ViewModels/`; `PalettePanel.axaml(.cs)` docked at the top in `MainWindow.axaml`
  - *Changed:* The palette belongs to `SystemMapViewModel` (it needs the open system and the level shown, both of which the map owns) and docks at the top of `SystemMapView.axaml`, which sits inside `MainWindow.axaml`. Added `PaletteItemKind`.
- [x] T126 [P] [A5] RED [unit]: `PlanItemDetailsViewModelTests.Draft_Apply_AddsTheItem`, `Draft_Apply_WhenCoreRefuses_ShowsTheReason`, `Selected_PlannedType_ShowsItsFieldsFromTheHelp`, `Selected_ChangeParent_Apply_MovesIt`, `Escape_DropsTheDraft` in `DeskT/ViewModels/PlanItemDetailsViewModelTests.cs` — fail: doesn't exist
- [x] T127 [A5] GREEN: Add `PlanItemDetailsViewModel` in `Desk/ViewModels/`; `PlanItemDetailsPanel.axaml(.cs)` docked right in `MainWindow.axaml`
  - *Changed:* Like the palette, the details panel belongs to `SystemMapViewModel` (it follows the shown level's `SelectedBox`) and docks right in `SystemMapView.axaml`. Added `PlanDraftPlace`, `PlanDetailFieldViewModel`, and `CodeKind`/`Description`/`Details` on `MapBoxViewModel`. The parent is a code-key text box (blank for the top), filled from the node's map path.
- [x] T128 [P] [A5] RED [unit]: `CodeLevelViewModelTests.BoxMenu_UnderAPlan_HasRemove`, `BoxMenu_WithNoPlan_HasNoRemove`, `Link_FromATypeUnderAPlan_AddsALink`, `DropFromPalette_MakesADraftAtTheSpot`; `BuildUnitDialogViewModelTests.UnderAPlan_ChangingTheComponent_MovesTheBuildUnit` in `DeskT/ViewModels/` — fail: no such behavior
- [x] T129 [A5] GREEN: Plan-only Remove and linking on code boxes in `Desk/ViewModels/CodeLevelViewModel.cs`, `MapLevelViewModel.cs`, `Desk/Map/LinkGesture.cs`; `DropFromPalette`; drop target in `Desk/Map/MapCanvas.cs`; component pick in `BuildUnitDialogViewModel.cs` and `BuildUnitDialog.axaml`
  - *Changed:* `LinkGesture.cs` needed no change: code boxes already offered source points, so linking only needed `CodeLevelViewModel` to stop refusing under a plan, a code `LinkEndOf`, and `LinkingViewModel.VerdictFor` to read `CodeTargets`. Dropping uses Avalonia 12's in-process `DataTransfer` (`PaletteDragFormat`); `MapCanvas.DropPaletteItem` runs the map's `DropFromPaletteCommand` with a `PaletteDrop` and places the new box at the drop spot (reusing `PlaceNextNewAt`). Added `MapDropSpot`, `ComponentChoice`, and `FakeOpenSystem.CodeLinkTargets`.
- [x] T130 [P] [A5] RED [headless UI]: `PlanPaletteTests.DragClassOntoBuildUnitLevel_FillDetails_Apply_ShowsAGreenClass` in `UiT/PlanPaletteTests.cs` — fails: no palette
  - *Note:* T125 had already docked the palette, so RED failed on the panels' missing names in `SystemMapView` instead. Headless tests can't run a real OS drag, so the test drops through `MapCanvas.DropPaletteItem`, the same method the canvas's drop handler calls.
- [x] T131 [A5] GREEN: Whatever the UI test still needs (drag-and-drop wiring, details panel focus) in `Desk/Views/`
- [x] T132 [A5] REFACTOR: Tidy the panels and level view models; run the desktop unit and UI suites

---

## Phase 8: [A6] List a plan's changes

**Goal:** The change tree (down to types, members rolled into their type, removed boxes without
their contents) in the desktop's left panel, with jumps, and in `system show` under a plan.
**Test on its own:** with a plan holding a new member in an existing class, the tree shows the
class as modified (no member entry); clicking it shows the class's level with it selected.

- [x] T133 [P] [A6] RED [unit]: `PlannedSystemTests.ChangeTree_FollowsTheMap`, `ChangeTree_AMemberChange_ShowsItsTypeOnly`, `ChangeTree_ARemovedBox_HasNoChildren`, `ChangeTree_ALine_SitsUnderItsLevelWithItsSourceAsBox`, `ChangeTree_RenameAndMove_WhatSaysBoth` in `CoreT/Planning/PlannedSystemTests.cs` — fail: no `ChangeTree`
- [x] T134 [A6] GREEN: Add `PlanChangeNode` and `PlannedSystem.ChangeTree` in `Core/Planning/`; `PlanChanges` and `PlanMapper` tree mapping in `Core/ApiAdapters/`
  - *Note:* The tree is built by a new `PlanChangeTree` class. `PlannedSystem` now takes the actual system as its first constructor argument, so it can roll changes up and report "renamed from" / "moved from". Added `OpenSystemApiPlanTests.PlanChanges_UnderAPlan_GivesTheTreeWithWhereToGo` and `PlanChanges_WithNoPlan_IsEmpty` to cover the API mapping.
- [x] T135 [A6] REFACTOR: Tidy; run `dotnet test tests/Core/VizArchitect.Core.Tests`
- [x] T136 [P] [A6] RED [unit]: `SystemCommandsPlanTests.Show_UnderAPlan_PrintsPlanAndTheChangeTreeWithRefs`, `Show_WithNoPlan_PrintsNoChanges` in `CliT/Commands/SystemCommandsPlanTests.cs` — fail: not printed
  - *Note:* `Show_WithNoPlan_PrintsNoChanges` passes from the start; it is a guard that `changes` stays out with no plan.
- [x] T137 [A6] GREEN: Add `plan` and `changes` to `system show` with `PlanChangeOutput` (`item` in each group's form, `link:<source>-><target>` for lines) in `Cli/Commands/SystemCommands.cs`, `Cli/Output/PlanChangeOutput.cs`, `Cli/Running/ScopeText.cs`
- [x] T138 [A6] REFACTOR: Tidy; run the CLI unit suite
- [x] T139 [P] [A6] RED [unit]: `PlanChangesViewModelTests.Reload_BuildsTheTreeWithLabelsAndLooks`, `Header_IsThePlansTitle`, `Collapse_HidesTheTree`, `Entry_Jump_GoesToItsLevelAndSelectsIt` in `DeskT/ViewModels/PlanChangesViewModelTests.cs` — fail: doesn't exist
  - *Changed:* Added `Reload_WithNoPlan_HidesThePanel`, since the panel must hide with no plan open.
- [x] T140 [A6] GREEN: Add `PlanChangesViewModel`, `PlanChangeItemViewModel` in `Desk/ViewModels/`; extract `SystemMapViewModel.GoTo(level, box)` from the Find jump in `SystemMapViewModel.cs`; `PlanChangesPanel.axaml(.cs)` docked left in `MainWindow.axaml`
  - *Changed:* `PlanChanges` lives on `SystemMapViewModel` and the panel docks left in `SystemMapView.axaml`, next to the palette and details panels (same choice as T125/T127), because the jump needs the map. `GoTo(level, boxKey)` is shared by Find and the change list; a system or external-system entry goes to the world level.
- [x] T141 [P] [A6] RED [headless UI]: `PlanChangesTests.OpenPlan_ClickAChange_ShowsItsLevelWithItSelected` in `UiT/PlanChangesTests.cs` — fails: no panel
  - *Note:* The panel already existed from T140, so RED failed on a nested entry not being shown: the tree's nodes started collapsed.
- [x] T142 [A6] GREEN: Whatever the UI test still needs in `Desk/Views/PlanChangesPanel.axaml(.cs)`
- [x] T143 [A6] REFACTOR: Tidy; run `FindTests` too (the shared jump), then the desktop unit and UI suites

---

## Phase 9: [A7] Revert a change

**Goal:** Revert one change, or a box with everything inside it, from the CLI's `revert` verbs and
the desktop's Revert Change (asking first for more than one change).
**Test on its own:** revert a renamed component; its name is back and the change is gone from the
tree; revert a build unit with three changes inside after confirming "3 changes".

- [x] T144 [P] [A7] RED [unit]: `PlanChangeTests.RevertPlanItemChange_DropsTheItemsEntry`, `RevertPlanItemChange_ABoxWithChangesInside_DropsThemAll`, `RevertPlanItemChange_TheSystem_EmptiesThePlan`, `RevertPlanItemChange_NothingToRevert_Throws` in `CoreT/Editing/Changes/PlanChangeTests.cs` — fail: change doesn't exist
- [x] T145 [A7] GREEN: Add `PlannedSystem.ItemsInside`, `RevertPlanItemChange`, and `RevertPlanItem` in `Core/Planning/PlannedSystem.cs`, `Core/Editing/Changes/RevertPlanItemChange.cs`, `Core/ApiAdapters/OpenSystemApi.cs`
  - *Changed:* The method is `PlannedSystem.EntriesInside` (it returns the entries to drop, flagged ones included), and the change uses the existing `SetPlanEntries` with the kept entries instead of a new `RemovePlanEntries`. Added `PlanMapper.ToDomain(PlanItemRef)`, its own no-plan message `OpenAPlanToRevertReason`, and two `OpenSystemApiPlanTests` for `RevertPlanItem`.
- [x] T146 [A7] REFACTOR: Tidy; run the Core unit suite
- [x] T147 [P] [A7] RED [unit]: `SystemCommandsPlanTests.Revert_RevertsTheSystemsChanges`; `ComponentCommandsTests.Revert_UnderAPlan_RevertsIt`; `BuildUnitCommandsTests.Revert_…`; `ExternalSystemCommandsTests.Revert_…`; `LinkCommandsTests.Revert_…`; `CodeCommandsPlanTests.Revert_…`; `PackageCommandsTests.Revert_…`; `ComponentCommandsTests.Revert_WithNoPlan_FailsAsRule` in `CliT/Commands/` — fail: verbs don't exist
- [x] T148 [A7] GREEN: Add a `revert` verb to `SystemCommands`, `ComponentCommands`, `BuildUnitCommands`, `ExternalSystemCommands`, `LinkCommands`, `CodeCommands`, `PackageCommands` in `Cli/Commands/` (each builds a `PlanItemRef` from the group's usual identity)
  - *Changed:* Built with the shared `RevertVerb` from the start (T149's goal). `link revert` takes `--source-point` and `--target-point` as well as `--pattern`, the same identity as `link remove`, since a link can't be named without its points. `code revert` reads the node's kind from the map (`CodeBoxes.ItemKindOf`). Added `SampleSystem.PutInWithAPlan` for the tests.
- [x] T149 [A7] REFACTOR: Share the "revert verb" builder across groups; run the CLI unit suite
  - *Note:* Already shared by T148; nothing left to merge.
- [x] T150 [P] [A7] RED [unit]: `PlanChangeItemViewModelTests.Revert_OneChange_RevertsWithoutAsking`, `Revert_ABoxWithThreeChanges_AsksWithTheCount`; `MapLevelViewModelTests.BoxMenu_ChangedBoxUnderAPlan_HasRevertChange`, `BoxMenu_UnchangedBox_HasNoRevertChange` in `DeskT/ViewModels/` — fail: no Revert Change
  - *Changed:* Added `PlanChangeItemViewModelTests.Revert_NotConfirmed_ChangesNothing`. `MapLevelViewModelTests` is a new file; the menu tests use the system level.
- [x] T151 [A7] GREEN: Add Revert Change to `PlanChangeItemViewModel` and the box and line menus in `Desk/ViewModels/MapLevelViewModel.cs`; confirmation text in `Desk/Text/DialogText.cs`
  - *Changed:* Each level's own menu entries moved to protected `LevelBoxMenuItems` / `LevelLineMenuItems`. The base `BoxMenuItems` / `LineMenuItems` add Revert Change, so it works on every level, using a per-level `PlanItemOf(box)`. The shared `PlanReverter` counts the changes (an entry listed only because it holds changes doesn't count), asks when there's more than one, then reverts. `PlanItemRefs.OfCodeBox` names code boxes. Change list entries get Revert Change on right-click.
- [x] T152 [P] [A7] RED [headless UI]: `PlanChangesTests.RevertChange_FromABoxMenu_PutsItBack` in `UiT/PlanChangesTests.cs` — fails: no menu item
  - *Changed:* Named `RevertChange_FromABoxMenu_RevertsIt`: the fake can't undo a change, so the test checks the box menu's Revert Change sends `RevertPlanItem` for the box. It passed from the start, since T151's menu change already reached the view through the existing menu binding.
- [x] T153 [A7] GREEN: Whatever the UI test still needs
  - *Note:* Nothing needed. While doing T151, two older UI tests showed that the menu list must stay the same object when nothing is added, so the menu isn't rebuilt. That was fixed in `MapLevelViewModel`.
- [x] T154 [A7] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Phase 10: [A8] Flag changes that no longer line up

**Goal:** A plan change whose item is gone, that a rule now refuses, or that the code now has, is
flagged with a reason: on its DTO (`Problem`), in the change tree, in the CLI (`planProblem`), and
as a warning badge on the map.
**Test on its own:** remove, outside the plan, a component the plan renames; reopen the plan; the
change shows its warning and reason everywhere. Generate code that now has a planned class; the
class's change reads "This already exists in the code."

- [x] T155 [P] [A8] RED [unit]: `OverlayMergeTests.Build_AChangedEntryWhoseItemIsGone_IsFlagged`, `Build_AnEntryARuleRefuses_IsFlaggedWithTheRulesMessage`, `Build_AnAddedTypeTheCodeNowHas_IsFlaggedAlreadyInCode`, `Build_AnAddedBuildUnitWhoseCodePathIsTaken_IsFlaggedAlreadyInCode`, `Build_AFlaggedEntry_IsLeftOutOfTheShownSystem` in `CoreT/Planning/OverlayMergeTests.cs` — fail: no flags
  - *Note:* The rule-refusal case already existed as `Build_AnEntryARuleRefuses_IsFlaggedWithCoresReason`, so it wasn't added again. `Build_AChangedEntryWhoseItemIsGone_IsFlagged` and `Build_AFlaggedEntry_IsLeftOutOfTheShownSystem` are guards for behavior that already works; the two already-in-code tests are the real RED.
- [x] T156 [A8] GREEN: Add `PlanFlag`, `OverlayMerge.AlreadyInCodeReason`, and the flag checks (already-in-code first, then item present, then the `SoftwareSystem` method) in `Core/Planning/OverlayMerge.cs`, `PlannedSystem.cs`
  - *Note:* `PlanFlag` and the rule-refusal flags already existed from A3, and the item-gone case is already a rule refusal. What was added is `AlreadyInCodeReason`, checked first, for added code nodes, packages, code links and build units on a taken code path. `PlannedSystem.cs` needed no change.
- [x] T157 [P] [A8] RED [unit]: `SystemMapperTests.ToDto_AFlaggedItem_HasItsProblem`; `PlannedSystemTests.ChangeTree_AFlaggedAddedEntry_IsListedWithItsProblem`; `OpenSystemPlanTests.PlannedView_AfterGeneratingCode_FlagsWhatNoLongerLinesUp` — fail: problems aren't mapped
  - *Note:* `PlannedView_AfterGeneratingCode_FlagsWhatNoLongerLinesUp` passed from the start: T156's check already runs on every rebuild. It stays as a guard.
- [x] T158 [A8] GREEN: Map `Problem` in `Core/ApiAdapters/SystemMapper.cs`, `CodeMapMapper.cs`, `PlanMapper.cs`; keep flagged `Added` entries in `ChangeTree`
  - *Note:* All three mappers already go through `PlanMapper.ToDto(PlanStatusSet)`, so the one fix there covers them. `PlannedSystem` now keeps flagged additions (`FlaggedAdditionAt`): they show as New with their problem, and the change tree takes their name and kind from the entry.
- [x] T159 [A8] REFACTOR: Tidy; run the Core unit suite
- [x] T160 [P] [A8] RED [unit]: `OutputMapperPlanTests.AFlaggedItem_WritesPlanProblem` and `SystemCommandsPlanTests.Show_AFlaggedChange_HasPlanProblem` in `CliT/` — fail: no field
  - *Note:* `Show_AFlaggedChange_HasPlanProblem` passed from the start, since T137 already prints `planProblem` on change entries; it stays as a guard. The item outputs were the real gap.
- [x] T161 [A8] GREEN: Add `planProblem` in `Cli/Output/OutputMapper.cs`, `PlanChangeOutput.cs`
  - *Note:* `PlanChangeOutput` already had it from T137. Added `PlanProblem` to every item output (system, component, build unit, external system, link, package, found item, box, line) through `PlanStatusText.ProblemOf`.
- [x] T162 [A8] REFACTOR: Tidy; run the CLI unit suite
- [x] T163 [P] [A8] RED [unit]: `MapBoxViewModelTests.Problem_UnderAPlan_ShowsAWarningBadgeWithTheReason` and `PlanChangeItemViewModelTests.Problem_IsShown` in `DeskT/ViewModels/` — fail: no badge
  - *Changed:* Added `MapBoxViewModelTests.Problem_OnALine_DrawsItsWarning` and `NoProblem_ShowsNoWarning`, since lines get the warning too. `Problem_IsShown` is a guard: T140 already shows the problem.
- [x] T164 [A8] GREEN: Show the flag as a `ShownBadge` with a tooltip in `Desk/ViewModels/MapBoxViewModel.cs`, `MapLineViewModel.cs`, `Desk/Map/MapCanvas.Status.cs`, and in `PlanChangesPanel.axaml`
- [x] T165 [P] [A8] RED [headless UI]: `PlanFlagTests.OpenPlan_AChangeWhoseItemIsGone_ShowsAWarningBadge` in `UiT/PlanFlagTests.cs` — fails: no badge drawn
  - *Note:* Passed from the start, since T164 already draws the badge (`MapText.PlanProblemBadge`, with the reason as its tooltip). The test uses a rename a rule refuses; the fake gives the box its problem directly.
- [x] T166 [A8] GREEN: Whatever the UI test still needs
- [x] T167 [A8] REFACTOR: Tidy; run the desktop unit and UI suites

---

## Final Phase: Polish

- [x] T168 [P] RED [unit]: `DescribeCommandTests.Describe_CoversPlanOptionsPlanIdPlanStatusAndTheNewVerbs` and `ManCommandTests.Man_MentionsVizarchitectPlan` in `CliT/Commands/` — fail: not described
- [x] T169 GREEN: Describe `--plan`, `--no-plan`, `VIZARCHITECT_PLAN`, `planId`, `planStatus`, `planProblem` and the new verbs in `Cli/Commands/DescribeCommand.cs`, `Cli/Text/CliText.cs`; update `docs/cli/commands.md`, `docs/cli/answers-and-failures.md`, `docs/cli/vizarchitect.1`, and add `docs/cli/guides/plans.md`
  - *Note:* Also added `planFields` to `describe`, `ManCommandTests.Man_MentionsVizarchitectPlan`, a `guides/plans.md` row in `ShippedDocsTests` and `docs/cli/README.md`, and a Packages section in `commands.md`.
- [x] T170 REFACTOR: Tidy; run `ShippedDocsTests` and the CLI unit suite
- [x] T171 [P] RED [unit]: `MainWindowViewModelPlanTests.ReadOnly_TurnsOffPlanWritesButKeepsOpenAndClosePlan` in `DeskT/ViewModels/` — fails: plan commands ignore `CanEdit`
- [x] T172 GREEN: Tie New/Edit/Delete Plan, the palette, Apply and Revert Change to `CanEdit` in `Desk/ViewModels/`
  - *Note:* New/Edit/Delete Plan and the map's Revert Change were already tied to `CanEdit`; this added it to the palette (`PaletteViewModel.Reload`), Apply (`PlanItemDetailsViewModel`) and the change list's Revert (`PlanChangeItemViewModel` takes a `canRevert`).
- [x] T173 [P] RED [headless UI]: `ReadOnlyTests.ReadOnly_WithAPlanOpen_PaletteAndPlanWritesAreOff` in `UiT/ReadOnlyTests.cs` — fails until T172
  - *Note:* Written after T172, so it passed first time; undoing the palette fix made it fail, which shows it catches the bug.
- [x] T174 REFACTOR: Tidy; run the desktop unit and UI suites
- [x] T175 [P] Apply every change in `architecture/doc-changes.md` to `docs/architecture/` (services, diagram, external dependencies, module docs, component docs, the D6 exception)
- [x] T176 [P] Write the domain docs from the request: `/mich-docs-init-domain-concept "Plan" Planning`, `/mich-docs-init-domain-concept "Plan Change" Planning`, and the redefinitions listed under **Domain changes** in `request.md`
  - *Changed:* The Actual State rule says changes the code now matches are flagged "This already exists in the code." rather than marked "built", which is what was built (T139). Plan also gets "holds" links to the items it adds, so the ontology matches the "is part of Plan" lines the request adds. Confluence was skipped (no space recorded); `docs/architecture/open-questions.md` doesn't exist, so the "built" difference is noted in the docs instead.
- [x] T177 Run `dotnet test VizArchitect.sln`; everything passes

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

**Fixed while checking (planning):** added a headless UI test for Find results' status colors (T100), since
that changes what a dialog shows (C5); added the C# adapter's registration test (T105) for D4's
separate port (C2, C5); added read-only behavior for plan commands (T171–T173), which the desktop
class diagram notes but no task covered (C2); added `DiscardUnsavedChanges` to A2's Core tests
(T044), from the save-before-leaving answers (C3); marked T022 and T082 as guard tests (C4).

**Checked again after implementing (request 012 run):** all 177 tasks are done and every check
still passes. Tasks changed along the way are marked `*Changed:*` or `*Note:*` under each task.
C2: the design's `ShowPlanDialog` and `PickPlan` became the existing `IDialogService.ShowDialog`
(T036, T054), which the architecture docs now say. C4: T173's UI test was written after T172's
fix, so it passed first time; undoing the palette fix made it fail, which shows it catches the bug.
C5: tests added along the way name their suites (for example T155–T165, T171, T173). Nothing else
needed fixing.
