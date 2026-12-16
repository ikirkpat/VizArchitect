# Tasks 028: Open a Plan from File → Open

Design: [request.md](request.md), [architecture/](architecture/system-architecture.md) (D1: A. Ask
Core; D2: A. View model refuses).

## Test commands

| What | Command |
|---|---|
| Focused Core unit test | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Focused desktop unit test | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Focused headless UI test | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~<Class>.<Test>"` |
| CLI unit tests | `dotnet test tests/Apps/VizArchitect.App.Cli.Tests` |
| Full suite | `dotnet test VizArchitect.sln` (unit, integration, headless UI) |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Paths: `Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Api/` = `src/Core/VizArchitect.Core.Api/`,
`Core/` = `src/Core/VizArchitect.Core/`, `DeskTests/` = `tests/Apps/VizArchitect.App.Desktop.Tests/`,
`UiTests/` = `tests/Apps/VizArchitect.App.Desktop.UiTests/`, `Fakes/` = `tests/Apps/VizArchitect.App.Fakes/`,
`CoreTests/` = `tests/Core/VizArchitect.Core.Tests/`.

Suites picked from each suite's **When to use**: **unit** (view models, Core's `OpenSystem` and
`OpenSystemApi`), **headless UI** (the File menu item and `PlanSystemDialog` change, one test per
action's main path). Not needed: **integration** (no `Storage` or `Settings` code changes;
`IsSystemOf` compares paths without touching the disk), **performance** (nothing gets slower),
**release** (no new dependencies).

## Phase 1: Setup

None. No new projects, packages or settings.

## Phase 2: Foundational

None. Each piece is needed by one action and sits in that action's phase.

## Phase 3: A1, Find Open… (request 1, flow `desktop/flows/find-open.md`)

**Goal:** File → Open… replaces File → Open system, on the same command and Ctrl+O (Cmd+O).
**Tested on its own:** the menu item reads "Open…", carries Ctrl+O, and runs the open command.

- [x] T001 [A1] RED: headless UI test `MainWindowTests.FileMenu_HasOpenWithCtrlO` in
  `UiTests/MainWindowTests.cs`: the File menu item named `MainWindow.OpenMenuItemName` has header
  `WindowText.Open` ("_Open…"), input gesture Ctrl+O, and `Session.OpenFileCommand`. Fails today:
  `OpenMenuItemName`, `WindowText.Open` and `OpenFileCommand` don't exist (it's "_Open system" on
  `OpenSystemCommand`).
- [x] T002 [A1] GREEN: rename, with no other behavior change: `Desktop/Text/WindowText.cs`
  `OpenSystem` → `Open` = `"_Open…"`; `Desktop/Views/MainWindow.axaml` `OpenSystemMenuItem` →
  `OpenMenuItem`, bound to `Session.OpenFileCommand`; `Desktop/Views/MainWindow.axaml.cs`
  `OpenSystemMenuItemName` → `OpenMenuItemName` and the Ctrl+O `SetShortcut` to `OpenFileCommand`;
  `Desktop/ViewModels/AppSessionViewModel.cs` command method `OpenSystem` → `OpenFile` (so
  `OpenSystemCommand` → `OpenFileCommand`, also in `OnGeneratingChanged`'s
  `NotifyCanExecuteChanged`). Update every test that uses the old names (`DeskTests/ViewModels/AppSessionViewModelTests.cs`,
  `UiTests/OpenTests.cs`, `UiTests/MainWindowTests.cs`, `UiTests/ReadOnlyTests.cs` and the other
  `UiTests/*` files that grep finds for `OpenSystemMenuItemName` / `OpenSystemCommand`), renaming
  `OpenSystem_*` tests to `OpenFile_*`. Update the comments that say "File → Open system" in
  `AppSessionViewModel.cs` to "File → Open…".
- [x] T003 [A1] REFACTOR: tidy names and doc comments on the renamed members; run the desktop unit
  and headless UI suites.

## Phase 4: A2, Pick the file (request 2, 2.1; D2; flow `desktop/flows/pick-file.md`)

**Goal:** Open… picks from `.vas` and `.vap` files, sends each to its flow, and refuses anything
else with its own message.
**Tested on its own:** with the scripted picker answering a `.vas`, a `.vap` or a `.txt`, the right
flow runs or the new message shows.

- [x] T004 [P] [A2] RED: unit test `AppSessionViewModelTests.OpenFile_PicksFromSystemAndPlanFiles`
  in `DeskTests/ViewModels/AppSessionViewModelTests.cs`: answer `AnswerSystemOrPlanFileToOpen(systemFilePath)`;
  the system opens. Fails today: `AnswerSystemOrPlanFileToOpen` doesn't exist, and the command asks
  `PickSystemFileToOpen`.
- [x] T005 [P] [A2] RED: unit test `AppSessionViewModelTests.OpenFile_OtherKindOfFile_ShowsWhyAndOpensNothing`
  (replaces `OpenSystem_WhenTheFileIsntASystemFile_ShowsCoresMessage`): pick `/notes/readme.txt`;
  the error shown is `string.Format(DialogText.NotSystemOrPlanFileFormat, "readme.txt")`, and
  `FakeSystemSessions` was never asked to open anything. Fails today: the constant doesn't exist and
  the file goes to Core, which answers with its `.vas`-only message.
- [x] T006 [P] [A2] RED: unit test `AppSessionViewModelTests.OpenFile_PlanFileWithNoSystemOpen_AsksWhichSystem`:
  pick a `.vap` put with `FakeSystemSessions.PutPlanFile`; a `PlanSystemDialogViewModel` is shown.
  Fails today: the picked file goes to `SystemNameIn` as a system file.
- [x] T007 [P] [A2] RED: headless UI test `OpenTests.FileOpen_PickingAnotherKindOfFile_ShowsWhy` in
  `UiTests/OpenTests.cs`: run the `OpenMenuItem` command with the scripted picker answering a
  `.txt`; the scripted error is `NotSystemOrPlanFileFormat` with that name, and no map is shown.
  Fails today: the picker method and message don't exist.
- [x] T008 [A2] GREEN: `Desktop/Dialogs/IDialogService.cs` add `Task<string?> PickSystemOrPlanFileToOpen()`
  (doc: shows `.vas` and `.vap` files, null if backed out); `Desktop/Dialogs/AvaloniaDialogService.cs`
  implement it: title `DialogText.PickSystemOrPlanFileToOpenTitle`, filters: one
  `DialogText.SystemOrPlanFileTypeName` type with `*.vas` and `*.vap` first, then the system file
  and plan file types; `Desktop/Text/DialogText.cs` add `PickSystemOrPlanFileToOpenTitle` = "Open a
  system or plan file", `SystemOrPlanFileTypeName` = "VizArchitect system or plan",
  `NotSystemOrPlanFileFormat` = "{0} isn't a system or plan file: system files end in .vas and plan
  files in .vap."; `DeskTests/Fakes/ScriptedDialogService.cs` add the queue and
  `AnswerSystemOrPlanFileToOpen`.
- [x] T009 [A2] GREEN: `Desktop/ViewModels/AppSessionViewModel.cs` `OpenFile`: ask
  `PickSystemOrPlanFileToOpen`; `.vap` (`IsPlanFile`) → `OpenPlanFile`; `.vas` (new static
  `IsSystemFile`, by `SystemFileFormat.Extension`, ignoring case) → the system flow as today; else
  `ShowError(string.Format(DialogText.NotSystemOrPlanFileFormat, Path.GetFileName(path)))`. Keep
  today's `ConfirmLeave` before the picker for now (A3 moves it).
  - *Changed along the way:* the tests that run Open… now answer `AnswerSystemOrPlanFileToOpen`
    instead of `AnswerSystemFileToOpen` (except the dialog's Choose Another System…), and the ones
    that picked a bare folder path now pick a `.vas` path inside it (`folderPath + "/shop.vas"`),
    since Open… refuses a file with neither ending.
- [x] T010 [A2] REFACTOR: share the extension checks between `OpenFile` and `OpenStartupFile`; run
  the desktop unit and headless UI suites.

## Phase 5: A3, Open a picked system file (request 3, flow `desktop/flows/open-system-file.md`)

**Goal:** a picked `.vas` opens as today, with the unsaved-work question asked after the picker.
**Tested on its own:** backing out of the picker asks nothing; picking a `.vas` with unsaved work
asks, then opens.

- [x] T011 [P] [A3] RED: unit test `AppSessionViewModelTests.OpenFile_BackedOutOfPicker_DoesNotAskAboutUnsavedWork`:
  a system with unsaved work is open, the picker answers null; `ScriptedDialogService.UnsavedQuestionsAsked`
  is 0. Fails today: `ConfirmLeave` runs before the picker, so the question is asked (and the
  scripted dialogs throw for the missing answer).
- [x] T012 [P] [A3] RED: unit test `AppSessionViewModelTests.OpenFile_SystemFileWithUnsavedWork_AsksThenOpensIt`:
  unsaved work, picker answers a `.vas`, unsaved answer Discard; the picked system is shown. Guard
  test: passes today in either order; it pins that the question is still asked.
- [x] T013 [P] [A3] RED: headless UI test `OpenTests.FileOpen_PickingASystemFile_ShowsItsComponents`
  (renamed from `FileOpenSystem_PickingASystemFile_ShowsItsComponents`, answering
  `AnswerSystemOrPlanFileToOpen`). Guard test: passes after A2.
- [x] T014 [A3] GREEN: in `AppSessionViewModel.OpenFile`, move `unsavedWorkGuard.ConfirmLeave` from
  before the picker into the `.vas` branch, before `OpenSystemFile`. Fix
  `OpenFile_WithUnsavedWork_Cancel_KeepsTheCurrentSystem` (was `OpenSystem_…`) to answer the picker
  before the unsaved question.
- [x] T015 [A3] REFACTOR: run the desktop unit and headless UI suites.

## Phase 6: A4, Open a plan file (request 4, 4.1–4.6; D1; flows `desktop/flows/open-plan-file.md`, `core/flows/is-system-of.md`)

**Goal:** one plan-file flow for Open…, the start-up file and double-click handover. A plan that
names the open system opens over it without asking; otherwise the app asks, offering the open
system when there is one.
**Tested on its own:** with `FakeOpenSystem` and `FakeSystemSessions`, each branch (names the open
system / open one chosen / another chosen / cancelled / no system) ends with the right system and
plan open.

### Core: `IsSystemOf` (D1)

- [x] T016 [P] [A4] RED: unit tests in `CoreTests/Editing/OpenSystemPlanTests.cs`:
  `IsSystemOf_SystemFileInItsFolder_IsTrue` (folder `/systems/shop`, system file
  `/systems/shop/shop.vas`), `IsSystemOf_SystemFileInAnotherFolder_IsFalse`,
  `IsSystemOf_PathWithDotDot_IsTrue` (`/systems/x/../shop/shop.vas`), and
  `IsSystemOf_NeverSaved_IsFalse` (no folder). Fails today: `OpenSystem.IsSystemOf` doesn't exist.
- [x] T017 [P] [A4] RED: unit test `OpenSystemApiPlanTests.IsSystemOf_AsksAboutThePlanFilesSystemFile`
  in `CoreTests/ApiAdapters/OpenSystemApiPlanTests.cs`: a `PlanFileDto` naming the open system's
  file answers true, another answers false. Fails today: `IOpenSystem.IsSystemOf` doesn't exist.
- [x] T018 [A4] GREEN: `Api/IOpenSystem.cs` add `bool IsSystemOf(PlanFileDto planFile)` with its doc
  (false for a system never saved; no exceptions); `Core/Editing/OpenSystem.cs` add
  `public bool IsSystemOf(string systemFilePath)`: false if `FolderPath` is null, else
  `PathsAreSame(FolderPath, Path.GetDirectoryName(Path.GetFullPath(systemFilePath)))`;
  `Core/ApiAdapters/OpenSystemApi.cs` add `IsSystemOf(PlanFileDto planFile) => openSystem.IsSystemOf(planFile.SystemFilePath)`
  (a plain read, as `FolderPath` is); `Fakes/FakeOpenSystem.Plans.cs` add `IsSystemOf`: true when
  `FolderPath` is set and is the folder of `planFile.SystemFilePath` (full paths).
- [x] T019 [A4] REFACTOR: run the Core unit suite.

### `PlanSystemDialog`: Use the Open System

- [x] T020 [P] [A4] RED: unit tests in `DeskTests/ViewModels/PlanSystemDialogViewModelTests.cs`:
  `WithASystemOpen_OffersUseTheOpenSystem` (made with `openSystemName: "Shop"`: `HasOpenSystem` true,
  `OpenSystemName` "Shop", `UseOpenSystemCommand.CanExecute` true);
  `UseOpenSystem_ChoosesIt` (`IsOpenSystemChosen` true, `Chosen` null);
  `WithNoSystemOpen_DoesNotOfferTheOpenSystem` (`openSystemName: null`: `HasOpenSystem` false,
  command can't run). Fails today: the constructor takes no open system name and the members don't
  exist.
- [x] T021 [A4] RED: headless UI test `OpenTests.FileOpen_PickingAPlanFileOfAnotherSystem_OffersTheOpenSystem`
  in `UiTests/OpenTests.cs`: a system is open; the picker answers a `.vap` naming another system;
  the owned `PlanSystemDialog` shows `UseOpenSystemButton`; running it closes the dialog and the
  plan is open over the open system. Fails today: `UseOpenSystemButton` and the
  picker answer don't exist, and the dialog never offers the open system. Passes after T027.
  - *Changed along the way:* a headless test can't drive the real file picker, so the test hands
    the plan file over as a double-click does (`OpenTests.PlanFileOfAnotherSystem_WithASystemOpen_OffersTheOpenSystem`),
    which runs the same flow as File → Open…. It failed until T027.
- [x] T022 [A4] GREEN: `Desktop/ViewModels/PlanSystemDialogViewModel.cs`: constructor gains
  `string? openSystemName`; add `OpenSystemName`, `HasOpenSystem`, observable `IsOpenSystemChosen`,
  and `[RelayCommand(CanExecute = nameof(HasOpenSystem))] UseOpenSystem`; update the class doc.
  Update existing callers and tests to pass `null`.
- [x] T023 [A4] GREEN: `Desktop/Views/PlanSystemDialog.axaml`: with a system open, show
  `DialogText.PlanSystemOtherLabel` ("This plan was made from another system:") instead of
  `PlanSystemFoundLabel`, and a `UseOpenSystemButton` (first, `IsDefault` when shown) reading
  `string.Format(DialogText.UseOpenSystemButtonFormat, OpenSystemName)` = "Use {0}" through a view
  model `UseOpenSystemText` property; `Desktop/Views/PlanSystemDialog.axaml.cs` add
  `UseOpenSystemButtonName` and close with true when `IsOpenSystemChosen` turns true;
  `Desktop/Text/DialogText.cs` add `PlanSystemOtherLabel`, `UseOpenSystemButtonFormat`.
- [x] T024 [A4] REFACTOR: run the desktop unit suite.

### `AppSessionViewModel.OpenPlanFile`: one flow

- [x] T025 [P] [A4] RED: unit tests in `DeskTests/ViewModels/AppSessionViewModelPlanTests.cs`, each
  through `OpenFileCommand` with the picker answering a `.vap` put with `FakeSystemSessions.PutPlanFile`:
  - `OpenFile_PlanFileNamingTheOpenSystem_OpensItWithoutAsking`: no dialog shown; `OpenPlanRef` is
    the file. Fails today: `OpenPlanFile` always shows `PlanSystemDialogViewModel` (no scripted
    answer, so it throws) and then reopens the system.
  - `OpenFile_PlanFileNamingTheOpenSystem_GuardsUnsavedWorkAsSwitchingPlans`: unsaved work, answer
    Save; `Calls` is `[Save, OpenPlanFile]` and no system is reopened. Fails today: same reason.
  - `OpenFile_PlanFileNamingAnotherSystem_AsksOfferingTheOpenSystem`: the dialog shown has
    `HasOpenSystem` true and the open system's name. Fails today: no open system is passed.
  - `OpenFile_PlanFileUseTheOpenSystem_OpensItOverTheOpenSystem`: answer the dialog with
    `UseOpenSystemCommand`; `OpenPlanRef` is the file and `FakeSystemSessions` opened nothing new.
    Fails today: the command doesn't exist.
  - `OpenFile_PlanFileAnotherSystemChosen_GuardsLeavesAndOpensBoth`: unsaved work, dialog answers
    `UsePlansSystemCommand`, unsaved answer Discard; the plan's system is shown with the plan open,
    and the old system was closed. Fails today: no unsaved question is asked before leaving.
  - `OpenFile_PlanFileDialogCancelled_KeepsWhatWasOpen`: guard test (passes once the flow is
    reached).
  - `OpenFile_UnreadablePlanFile_ShowsWhyAndKeepsWhatWasOpen`: `PlanFileOf` throws
    `SystemFolderException`; its message is shown. Guard test.
  - `OpenFile_PlanRefused_ShowsWhyAndKeepsWhatWasOpen`: `OpenPlanFile` throws
    `DomainRuleException`; its message is shown and the open plan doesn't change. Guard test.
  - *Changed along the way:* `OpenFile_PlanRefused_ShowsWhyAndKeepsWhatWasOpen` failed before
    T027 too (today the dialog is always shown), so it wasn't a guard. The refusal it uses is
    `FakeOpenSystem.OpenPlanFile`'s `SystemFolderException` for a file it doesn't hold. `OpenedOn`
    takes an optional `FakeSystemSessions`, so tests can put plan files on it.
- [x] T026 [P] [A4] RED: unit tests in `DeskTests/ViewModels/AppSessionViewModelPlanTests.cs` for
  double-click (4.6):
  - `FileHandedOver_PlanFileNamingAnotherSystem_AsksWhichSystem`: a system is open, the handed-over
    plan names another; a `PlanSystemDialogViewModel` is shown. Fails today: `OpenHandedOverFile`
    opens it over the open system without asking.
  - Update `FileHandedOver_WithASystemOpen_GuardsThenOpensThePlanFile` →
    `FileHandedOver_PlanFileNamingTheOpenSystem_GuardsThenOpensIt`: also `PutPlanFile` on the
    sessions fake, naming the open system's file. Guard test.
  - `FileHandedOver_WithNoSystem_AsksWhichSystem` stays as is (guard).
  - *Changed along the way:* `FileHandedOver_WhileASystemOpens_WaitsThenOpensIt` now also puts the
    plan file on the sessions fake, naming the open system, since handover reads it first.
- [x] T027 [A4] GREEN: `Desktop/ViewModels/AppSessionViewModel.cs` `OpenPlanFile(planFilePath)`:
  read `sessions.PlanFileOf` (errors shown, as today); if `Map` is set and
  `Map.OpenSystem.IsSystemOf(planFile)`, `ConfirmSwitchPlan` then
  `OpenPlanShowingErrors(Map.OpenSystem.OpenPlanFile)`; otherwise show
  `new PlanSystemDialogViewModel(planFile, dialogs, Map?.OpenSystem.Current.Name)`: cancelled → stop;
  `IsOpenSystemChosen` → `ConfirmSwitchPlan`, then open the plan over it; `Chosen` →
  `unsavedWorkGuard.ConfirmLeave(Map?.OpenSystem)`, `OpenSystemFile(Chosen)`, then open the plan.
  `OpenHandedOverFile` calls `OpenPlanFile` whether or not a system is open. Update the comments
  on both.
  - *Built as:* `OpenPlanFile` → `OpenPlanOverOpenSystem` / `OpenPlanWithSystem`;
    `OpenHandedOverFile` was removed, since `OnFileHandedOver` and the waiting handover call
    `OpenPlanFile` directly.
- [x] T028 [A4] REFACTOR: split `OpenPlanFile` into small private steps (open over the open system /
  open with another system) if it grows past one screen; run the desktop unit suite.

## Phase 7: A5, Command-line app (request 5, flow `cli/flows/open-with-system-or-plan.md`)

**Goal:** nothing changes for agents.
**Tested on its own:** the CLI unit suite still passes with the new `IOpenSystem` member.

- [x] T029 [A5] Run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`; no code change expected
  (the CLI only calls `IOpenSystem`, never implements it).

## Phase 8: Polish

- [x] T030 [P] Domain docs, from the request's **Domain changes**: `docs/domain/storage/system-file.md`
  (Description: File → Open… (Ctrl+O); Rules: replace the `.vas`-only rule) and
  `docs/domain/storage/plan-file.md` (Description: File → Open…, Plan → Open Plan…, double-click,
  `--plan`; Rules: replace "With a system open, the plan opens against that system without
  asking." with the new rule).
- [x] T031 [P] Architecture docs, from `architecture/doc-changes.md`: `docs/architecture/services.md`,
  `docs/architecture/modules/VizArchitect.Core.Api.md`,
  `docs/architecture/components/vizarchitect-app-desktop/components.md`, `conventions.md`,
  `authorization.md`.
- [x] T032 [P] `grep -rn "Open system\|OpenSystemCommand\|OpenSystemMenuItem" src docs tests` (skipping
  `bin/` and `obj/`, and Core's `OpenSystem` class): fix any leftover menu wording, such as user
  guides or the README.
  - *Found and fixed:* the File menu row in `components.md`, the menu list in `conventions.md`,
    the UI line in `docs/domain/storage/system-folder.md`, and the example in
    `test-suites/headless-ui-tests/architecture.md`, none of which `doc-changes.md` listed.
- [x] T033 Run the full suite: `dotnet test VizArchitect.sln`.

## Dependencies

```text
A1 (rename) → A2 (picker, routing, refusal) → A3 (unsaved question after the picker)
                                            ↘ A4 (plan-file flow; Core IsSystemOf first) → A5 (CLI check) → Polish
```

- A2 needs A1's `OpenFileCommand`. A3 and A4 both need A2's routing; they touch different branches
  of `OpenFile`, but both edit `AppSessionViewModel.cs`, so do them one after the other.
- Inside A4: Core (T016–T019) and the dialog (T020–T024) don't depend on each other; both come
  before T025–T028.

## Parallel examples

- **A2:** T004, T005, T006 and T007 are separate tests and can be written together.
- **A3:** T011, T012 and T013 together.
- **A4:** T016 + T017 (Core) alongside T020 (dialog view model); later T025 and T026 together.
- **Polish:** T030, T031 and T032 together.

## Implementation strategy

1. **Smallest useful increment: A1 + A2.** Open… with Ctrl+O already opens both kinds of file: a
   `.vap` goes through today's "which system?" flow. Ship-worthy on its own.
2. **A3:** the unsaved-work question moves after the picker.
3. **A4:** Core `IsSystemOf`, then the dialog's new button, then the single plan-file flow (this
   also changes double-clicking).
4. **A5 and Polish:** CLI check, docs, full suite.

## Report

- **Total tasks:** 33.
- **Per action:** A1: 3, A2: 7, A3: 5, A4: 13, A5: 1, Polish: 4.
- **Parallel opportunities:** see above; most RED tasks in a phase can be written together.
- **Tested on its own:** each phase's "Tested on its own" line.
- **Suggested first increment:** A1 + A2.
- **Suites with missing or `TBD` When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite.

Fixed while checking (planning): `OpenSystemApi` (Core's adapter for `IOpenSystem`) wasn't in the
class diagram but must implement the new member, so T017/T018 cover it (C2). The existing handover
test that opened over the open system without a plan file on the sessions fake would break under
the new rule, so T026 updates it (C4). Added the headless UI test for A2's refusal (C5).

Re-checked after implementing: the headless UI RED test for the dialog (T021) moved ahead of its
GREEN tasks, and drives the flow by handover rather than the picker (C4, C5 still hold);
T032 found four doc mentions `doc-changes.md` missed, now fixed (C3: traced to T032). None still
failing.
