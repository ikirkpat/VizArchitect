# Tasks 029: Change List View Modes

**Focused test commands** (one class: add `--filter "FullyQualifiedName~<TestClass>"`):

- Core unit: `dotnet test tests/Core/VizArchitect.Core.Tests`
- Core integration: `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`
- Desktop unit: `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`
- Desktop headless UI: `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`
- Command-line unit: `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`

**Full suite:** `dotnet test VizArchitect.sln`

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

Before writing code, invoke `mich-write-code` (see `AGENTS.md`).

Design: [request](request.md), [system architecture](architecture/system-architecture.md),
[class diagram](architecture/vizarchitect-app-desktop/class-diagram.md),
[flows](architecture/vizarchitect-app-desktop/flows/), decisions D1 (desktop lays it out) and D2
(mode kept in `code-editor.json`).

Suites picked by their **When to use**: unit (Core classes, desktop view models, CLI output),
integration (the `Settings/` file change), headless UI (the change list panel's new choice and
what it shows). Performance: not used; laying out the change list walks an already built tree
once, and doesn't grow the work Core does. Release: not used; no new dependencies.

## Phase 1: Setup

- [x] T001 Add `ChangeListViewMode` enum (Structured, Compact, Minimal), documented, in `src/Core/VizArchitect.Core.Api/ChangeListViewMode.cs`. No behavior; build with `dotnet build VizArchitect.sln`.
- [x] T002 Add the view mode labels `ChangeListStructured` ("Structured"), `ChangeListCompact` ("Compact") and `ChangeListMinimal` ("Minimal"), documented, to `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`. No behavior; build.

## Phase 2: Foundational (Core marks entries changed itself)

Every Compact and Minimal action needs `IsOwnChange`.

- [x] T003 [P] RED: unit suite, `PlanChangeTreeTests.Build_MarksOwnChanges` in `tests/Core/VizArchitect.Core.Tests/Planning/PlanChangeTreeTests.cs`: a plan that adds a class inside an existing namespace gives the class node `IsOwnChange == true` and its namespace, build unit, component and system `false`. Fails today: `PlanChangeNode` has no `IsOwnChange`.
- [x] T004 [P] RED: unit suite, `PlanChangeTreeTests.Build_TypeStandsInForMemberChange` in the same file: renaming a method marks its type `IsOwnChange == true`. Fails today: no `IsOwnChange`.
- [x] T005 [P] RED: unit suite, `PlanChangeTreeTests.Build_FlowOnlyChangeMarksStepsNotMethodOrType` in the same file: adding a member use to a method's flow marks the flow step `true` and the method and its type `false`. Fails today: no `IsOwnChange`.
- [x] T006 [P] RED: unit suite, `PlanChangeTreeTests.Build_MarksFlaggedAndFollowedLinks` in the same file: a flagged change is `true`; a calls link a code move took along (no entry of its own) is `true`. Fails today: no `IsOwnChange`.
- [x] T007 GREEN: add `bool IsOwnChange` to `src/Core/VizArchitect.Core/Planning/PlanChangeNode.cs` and work it out in `PlanChangeTree.NodeFor` (`src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs`): own plan entry, flagged, a followed link, or a type with a member (at any depth, flow steps not counted) that has its own entry. Make T003–T006 pass.
- [x] T008 RED: unit suite, `OpenSystemApiPlanTests.PlanChanges_CarryIsOwnChange` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs`: `IOpenSystem.PlanChanges` for a plan adding a class gives the class's `PlanChangeDto.IsOwnChange == true` and its parents `false`. Fails today: `PlanChangeDto` has no `IsOwnChange`.
  - Changed: the test adds a build unit under an existing component (same rule as a class, far less setup).
- [x] T009 GREEN: add `bool IsOwnChange` (documented) to `src/Core/VizArchitect.Core.Api/PlanChangeDto.cs` and map it in `PlanMapper` (`src/Core/VizArchitect.Core/ApiAdapters/PlanMapper.cs:168`); update every `new PlanChangeDto(...)` in test fakes (`tests/Apps/VizArchitect.App.Fakes/`) and tests to compile. Make T008 pass.
  - Changed: `IsOwnChange` is the DTO's last parameter, defaulting to false, so the 22 existing `new PlanChangeDto(...)` calls needed no edit; T008 guards that Core always sets it.
- [x] T010 REFACTOR: tidy T007–T009 (one private `IsOwnChangeOf` in `PlanChangeTree`, comments); re-run Core unit suite.
  - Changed: no `IsOwnChangeOf` helper was needed; the tree collects its starting places into a set, carried with the other build inputs in a private `TreeParts` record.

## Phase 3: [A1] Read the list in Structured mode (action 2)

**Goal:** the change list is built through `PlanChangeLayout`, and Structured looks exactly as today.
**Test on its own:** `PlanChangeLayoutTests` Structured cases and the existing `PlanChangesViewModelTests` and UI `PlanChangesTests` stay green.

- [x] T011 [A1] RED: unit suite, `PlanChangeLayoutTests.Structured_KeepsTreeAsIs` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanChangeLayoutTests.cs` (new): `PlanChangeLayout.Lay(tree, Structured)` gives one `PlanChangeLine` per entry, same nesting and order, every `Path` null. Fails today: `PlanChangeLayout` doesn't exist.
- [x] T012 [A1] GREEN: add `PlanChangeLine` record (entry, `string? Path`, child lines) and static `PlanChangeLayout.Lay(entries, mode)` with the Structured branch, in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangeLine.cs` and `PlanChangeLayout.cs`. Make T011 pass.
- [x] T013 [A1] RED: unit suite, `PlanChangeItemViewModelTests.FromLine_ShowsPathAndChildLines` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanChangeItemViewModelTests.cs`: an item built from a line with path "Endpoints/Classrooms/" has `Path` that text, `HasPath` true, and children from the line's children. Fails today: the item takes a `PlanChangeDto`, not a line, and has no `Path`.
- [x] T014 [A1] GREEN: build `PlanChangeItemViewModel` from a `PlanChangeLine` (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangeItemViewModel.cs`): `Change` is the line's entry, add `Path` / `HasPath`, children from child lines; `PlanChangesViewModel.Reload` (`PlanChangesViewModel.cs`) lays out with `PlanChangeLayout` in Structured. Make T013 pass, keep existing tests green.
- [x] T015 [A1] REFACTOR: tidy T012–T014; re-run desktop unit suite and UI `PlanChangesTests` (guards that Structured is unchanged).

## Phase 4: [A2] Switch the view mode (actions 1, 1.1–1.3)

**Goal:** a three-way choice switches the window's mode; the last pick is kept on the machine; a split-off window copies it.
**Test on its own:** with only Structured laid out, switching sets `ViewMode`, saves it, and a new map starts with it; UI test clicks the choice.

### Machine settings (D2)

- [x] T016 [P] [A2] RED: integration suite, `JsonCodeEditorSettingsTests.ChangeListViewMode_RoundTripsAndKeepsEditor` in `tests/Core/VizArchitect.Core.IntegrationTests/Settings/JsonCodeEditorSettingsTests.cs`: a fresh file gives null; after `SetChangeListViewMode(Compact)` a new instance on the same file reads Compact, and a picked editor and hint flag are kept. Fails today: no such methods.
- [x] T017 [P] [A2] RED: integration suite, `JsonCodeEditorSettingsTests.OldFileWithoutMode_ReadsNull` in the same file: a `code-editor.json` written before this change (editor only) reads null for the mode and keeps the editor. Fails today: no such method.
- [x] T018 [A2] GREEN: add `ChangeListViewMode()` / `SetChangeListViewMode(mode)` to `src/Core/VizArchitect.Core/Settings/ICodeEditorSettings.cs` and `JsonCodeEditorSettings.cs` (add `ChangeListViewMode?` to its `SettingsDocument`, stored by name); update `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeEditorSettings.cs`. Make T016–T017 pass.
- [x] T019 [A2] RED: unit suite, `MachineSettingsApiTests.ChangeListViewMode_PassesThrough` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/MachineSettingsApiTests.cs`: set then read through `IMachineSettings` gives the same mode; nothing set gives null. Fails today: `IMachineSettings` has no such methods.
- [x] T020 [A2] GREEN: add documented `ChangeListViewMode()` and `SetChangeListViewMode(mode)` (with `IOException` / `UnauthorizedAccessException` docs) to `src/Core/VizArchitect.Core.Api/IMachineSettings.cs`, implement in `src/Core/VizArchitect.Core/ApiAdapters/MachineSettingsApi.cs`, and add them to `tests/Apps/VizArchitect.App.Fakes/FakeMachineSettings.cs` (in memory, can be set to throw). Make T019 pass.
- [x] T021 [A2] REFACTOR: tidy T018–T020; re-run Core unit and integration suites.

### Mode memory

- [x] T022 [P] [A2] RED: unit suite, `ChangeListModeMemoryTests.Load_NoneSaved_IsMinimal` and `Load_Saved_IsThatMode` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ChangeListModeMemoryTests.cs` (new). Fails today: class doesn't exist.
- [x] T023 [P] [A2] RED: unit suite, `ChangeListModeMemoryTests.Note_KeepsAndSaves` in the same file: `Note(Compact)` makes `Last` Compact and `FakeMachineSettings` holds Compact. Fails today: class doesn't exist.
- [x] T024 [P] [A2] RED: unit suite, `ChangeListModeMemoryTests.FailedReadOrWrite_ShowsErrorAndKeepsMode` in the same file: a throwing `FakeMachineSettings` makes `Load` leave Minimal and `ScriptedDialogService` show the message; a failed `Note` still keeps the mode in memory and shows the message. Fails today: class doesn't exist.
- [x] T025 [A2] GREEN: add `ChangeListModeMemory` in `src/Apps/VizArchitect.App.Desktop/ViewModels/ChangeListModeMemory.cs` (`Last`, `Load()`, `Note(mode)` writing in the background through `IBackgroundRunner`, catching `IOException` / `UnauthorizedAccessException` into `IDialogService.ShowError`). Make T022–T024 pass.
- [x] T026 [A2] REFACTOR: tidy T025; re-run `ChangeListModeMemoryTests`.

### Window wiring

- [x] T027 [A2] RED: unit suite, `PlanChangesViewModelTests.PickMode_SetsModeRelaysOutAndNotes` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanChangesViewModelTests.cs`: a change list starts at the memory's `Last`; `PickModeCommand(Compact)` makes `ViewMode` Compact, `IsCompact` true, the others false, reloads `Items`, and the memory's `Last` is Compact. Fails today: no `ViewMode` or `PickModeCommand`.
- [x] T028 [A2] RED: unit suite, `PlanChangesViewModelTests.CollapseAndHide_KeepMode` in the same file: collapsing and hiding, then showing again, keeps `ViewMode`. Fails today: no `ViewMode`.
- [x] T029 [A2] GREEN: add `[ObservableProperty] ViewMode`, `IsStructured` / `IsCompact` / `IsMinimal`, `PickModeCommand`, and a `ChangeListModeMemory` constructor argument to `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs`; `Reload` lays out in `ViewMode`. Pass the memory through `SystemMapViewModel` (optional argument, as `codeCut`) and `MainWindowViewModel.cs:330`. Make T027–T028 pass.
- [x] T030 [A2] RED: unit suite, `SystemMapViewModelTests.ViewState_CopiesChangeListMode` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`: a map with Compact picked gives a `ViewStateCopy` that, applied to a new map whose memory says Minimal, sets its change list to Compact. Fails today: `MapViewState` doesn't carry the mode.
- [x] T031 [A2] GREEN: add `ChangeListViewMode` to `src/Apps/VizArchitect.App.Desktop/ViewModels/MapViewState.cs` and copy/apply it in `SystemMapViewModel.ViewStateCopy` / `ApplyViewState` (`SystemMapViewModel.cs:395`, `:423`). Make T030 pass.
- [x] T032 [A2] RED: unit suite, `AppSessionViewModelTests.Start_LoadsSavedModeForNewWindows` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/AppSessionViewModelTests.cs`: with `FakeMachineSettings` holding Structured, after `OpenStartupFile` and opening a system, the primary window's change list `ViewMode` is Structured; a window opened with Add New Window starts with the last mode picked. Fails today: the session has no mode memory.
- [x] T033 [A2] GREEN: `AppSessionViewModel` (`src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`) makes one `ChangeListModeMemory` from `machineSettings`, awaits `Load()` at the start of `OpenStartupFile`, and hands it to every window's map. Make T032 pass.
- [x] T034 [A2] REFACTOR: tidy T027–T033; re-run desktop unit suite.

### Panel

- [x] T035 [A2] RED: headless UI suite, `PlanChangesTests.ModeChoice_SwitchesAndMarksCurrent` in `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanChangesTests.cs`: with a plan open, the panel shows the three choices beside Collapse with Minimal marked (fresh machine settings); clicking Structured marks it and the tree shows the system entry at the top. Fails today: no such controls.
- [x] T036 [A2] GREEN: in `src/Apps/VizArchitect.App.Desktop/Views/PlanChangesPanel.axaml(.cs)` add the three-way choice (three toggle buttons, `x:Name` constants `StructuredModeButton`, `CompactModeButton`, `MinimalModeButton`, labels from `MapText`, bound to `IsStructured` / `IsCompact` / `IsMinimal` and `PickModeCommand`) beside `CollapseButton`, and a gray path `TextBlock` after the status bound to `Path` / `HasPath`. Make T035 pass.
- [x] T037 [A2] REFACTOR: tidy T036; re-run UI `PlanChangesTests`.

## Phase 5: [A3] Read the list in Compact mode (action 3)

**Goal:** runs of single entries below components fold onto one line with their path.
**Test on its own:** `PlanChangeLayoutTests` / `PlanChangePathTests` Compact cases and one UI test.

- [x] T038 [P] [A3] RED: unit suite, `PlanChangePathTests.Of_UsesHashSlashAndDot` in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/PlanChangePathTests.cs` (new): build unit API + namespaces MiRead, Api gives "API#MiRead/Api/"; namespaces Endpoints, Classrooms gives "Endpoints/Classrooms/"; an external package gets `#`; a package group gets `/`; type Outer then method Get gives "Outer.Get" (no trailing separator). Fails today: class doesn't exist.
- [x] T039 [A3] GREEN: add static `PlanChangePath.Of(run)` in `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangePath.cs`, choosing the separator by `PlanItemRef.Kind`. Make T038 pass.
- [x] T040 [P] [A3] RED: unit suite, `PlanChangeLayoutTests.Compact_FoldsRequestExample` in `PlanChangeLayoutTests.cs`: the request's screenshot tree lays out as the request's example (system, component, "Core (API#MiRead/Api/)" holding SomeClass and "ClassroomsController (Endpoints/Classrooms/)"; second component likewise). Fails today: Compact isn't handled.
- [x] T041 [P] [A3] RED: unit suite, `PlanChangeLayoutTests.Compact_DoesNotFoldIntoOwnChange` in the same file: a renamed namespace with one child keeps its own line; its child's run still folds below it. Fails today: Compact isn't handled.
- [x] T042 [P] [A3] RED: unit suite, `PlanChangeLayoutTests.Compact_KeepsSystemComponentsMethodsStepsLinksExternalSystems` in the same file: a component with one build unit keeps its line; a type whose only child is a method, and a box whose only child is a link, don't fold; external packages and package groups do. Fails today: Compact isn't handled.
- [x] T043 [P] [A3] RED: unit suite, `PlanChangeLayoutTests.Compact_KeepsTreeOrderAndLastEntrysNote` in the same file: a folded line takes the top entry's place among its siblings, and carries the last entry's `What` and `Problem`. Fails today: Compact isn't handled.
- [x] T044 [A3] GREEN: add the Compact branch to `PlanChangeLayout` (`src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangeLayout.cs`): fold a parent into its only child when the parent isn't `IsOwnChange` and both are foldable kinds (build unit, namespace, folder, file, type, external package, package group; never a link or flow step), never into the system or a component; the line is the last entry with `PlanChangePath.Of` the run above it. Make T040–T043 pass.
- [x] T045 [A3] RED: unit suite, `PlanChangesViewModelTests.Compact_ClosedEntryStillFolds` in `PlanChangesViewModelTests.cs`: closing ClassroomsController's line and reloading keeps the line "ClassroomsController (Endpoints/Classrooms/)", now closed. Fails today until T044 is wired (fails if folding read expansion).
  - Changed: passed on first run, since T044 was already in and expansion was already keyed by the line's entry; kept as a guard. Also closes the folded "Core" line, which has lines inside it.
- [x] T046 [A3] GREEN: make sure expansion is keyed by the line's last entry and folding ignores it (`PlanChangeExpansion.cs`, `PlanChangesViewModel.cs`). Make T045 pass.
  - Changed: no code needed; `PlanChangeExpansion` is keyed by `Change.Item`, the line's last entry, and the layout never reads expansion.
- [x] T047 [A3] RED: headless UI suite, `PlanChangesTests.Compact_ShowsFoldedLineWithPath` in `PlanChangesTests.cs`: picking Compact on a plan that adds a class two namespaces deep shows one line with the class's name and its path text. Fails today: Compact isn't laid out on screen.
- [x] T048 [A3] GREEN: fix anything the panel needs for T047 (path text binding, spacing) in `PlanChangesPanel.axaml`. Make T047 pass.
  - Changed: no panel change needed; the path text added in T036 was enough.
- [x] T049 [A3] REFACTOR: tidy T038–T048; re-run desktop unit suite and UI `PlanChangesTests`.

## Phase 6: [A4] Read the list in Minimal mode (action 4)

**Goal:** a flat list, in tree order, of only the entries changed themselves, each with its path from below the system.
**Test on its own:** `PlanChangeLayoutTests` Minimal cases and one UI test.

- [x] T050 [P] [A4] RED: unit suite, `PlanChangeLayoutTests.Minimal_ListsOwnChangesFlatInTreeOrder` in `PlanChangeLayoutTests.cs`: the request's example lays out as SomeClass "(MiRead.Core/API#MiRead/Api/Core/)", ClassroomsController "(MiRead.Core/API#MiRead/Api/Core/Endpoints/Classrooms/)", then the two MiRead.Tests classes, each with no children; the system, components and namespaces aren't listed. Fails today: Minimal isn't handled.
- [x] T051 [P] [A4] RED: unit suite, `PlanChangeLayoutTests.Minimal_PathsForStepsLinksAndTopItems` in the same file: a flow step reads "(…/ClassroomsController.Get)"; a link reads its source box's path; a changed component or external system has no path. Fails today: Minimal isn't handled.
- [x] T052 [A4] GREEN: add the Minimal branch to `PlanChangeLayout`: walk in order, keep each `IsOwnChange` entry as a childless line with `PlanChangePath.Of` its ancestors below the system. Make T050–T051 pass.
  - Changed: with Minimal real, two older unit tests that build a whole map (which starts in Minimal) and check the tree were pinned to Structured: `PlanChangesViewModelTests.Entry_Jump_GoesToItsLevelAndSelectsIt` and `AppSessionViewModelPlanTests.ReadOnly_TurnsOffPlanWritesButKeepsOpenAndClosePlan`.
- [x] T053 [A4] RED: headless UI suite, `PlanChangesTests.Minimal_ShowsFlatLinesWithoutArrows` in `PlanChangesTests.cs`: a fresh plan opens in Minimal; the list shows only the changed class with its path, and no entry has an expand arrow. Fails today: Minimal isn't laid out on screen.
  - Changed: passed on first run, since T052 was already in.
- [x] T054 [A4] GREEN: fix anything the panel needs for T053 in `PlanChangesPanel.axaml`. Make T053 pass.
  - Changed: no panel change needed.
- [x] T055 [A4] REFACTOR: tidy T050–T054; re-run desktop unit suite and UI `PlanChangesTests`.
  - Changed: the full UI suite showed `PlanCommentsListTests.CollapsingTheChangeList_LeavesTheCommentsListShown` measuring the comments list from the title; the header's last row is now the mode choice and Collapse (T036), so it measures from there.

## Phase 7: [A5] Act on a line (actions 3.3, 4.3)

**Goal:** a folded or Minimal line jumps to and reverts the entry it stands for.
**Test on its own:** view model tests with a recording jump and `FakeOpenSystem`.

- [x] T056 [P] [A5] RED (guard test): unit suite, `PlanChangesViewModelTests.FoldedLine_JumpsAndRevertsLastEntry` in `PlanChangesViewModelTests.cs`: in Compact, the "ClassroomsController" line's `JumpCommand` jumps to ClassroomsController and `RevertCommand` reverts its item. Expected to pass once T044 is in, since the item's `Change` is the last entry.
- [x] T057 [P] [A5] RED (guard test): unit suite, `PlanChangesViewModelTests.MinimalLine_JumpsAndReverts` in the same file: same for a Minimal line. Expected to pass once T052 is in.
- [x] T058 [A5] GREEN: fix `PlanChangeItemViewModel` if either guard fails. Then REFACTOR: none expected; re-run `PlanChangesViewModelTests`.

## Phase 8: [A6] Keep the list up to date (action 5)

**Goal:** reloads and plan opens lay out in the window's current mode.
**Test on its own:** view model test with `FakeOpenSystem` raising `Changed` and opening another plan.

- [x] T059 [A6] RED (guard test): unit suite, `PlanChangesViewModelTests.Reload_KeepsModeAcrossChangesAndPlans` in `PlanChangesViewModelTests.cs`: in Compact, a `Changed` and then opening another plan relay out in Compact (expansion forgotten, mode kept). Expected to pass once T029 is in.
- [x] T060 [A6] GREEN: fix `PlanChangesViewModel.Reload` if the guard fails. Then REFACTOR: none expected; re-run `PlanChangesViewModelTests`.

## Phase 9: [A7] Command-line app's change list (action 6, unchanged)

**Goal:** the command-line output doesn't change.
**Test on its own:** existing CLI tests.

- [x] T061 [A7] RED (guard test): unit suite, `PlanShowChangeTreeTests.Output_HasNoOwnChangeField` in `tests/Apps/VizArchitect.App.Cli.Tests/Commands/PlanShowChangeTreeTests.cs`: the changes output JSON has no `isOwnChange` property. Expected to pass, since `PlanChangeOutput` copies fields one by one.
- [x] T062 [A7] Re-run `dotnet test tests/Apps/VizArchitect.App.Cli.Tests`.

## Final Phase: Polish

- [x] T063 [P] Apply `architecture/doc-changes.md` to `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, `components.md`, `docs/architecture/modules/VizArchitect.Core.Api.md` and `VizArchitect.Core.md`.
- [x] T064 [P] Run `/mich-docs-init-domain-concept "Change List View Mode" Workspace`, then apply the request's Domain changes to `docs/domain/planning/plan-change.md` and `docs/domain/workspace/map-window.md`.
- [x] T065 Run `mich-revise-code-style` on the change set, then the full suite `dotnet test VizArchitect.sln`.
  - Done: the style revision ran two rounds (9 findings fixed in round 1; round 2 found none). Full suite: every suite passes except 4 `VizArchitect.CodePort.TypeScript.IntegrationTests` tests, which need the TypeScript test fixtures' `node_modules` installed; this worktree doesn't have them, and this change touches no TypeScript adapter code.

## Dependencies

```text
Setup (T001–T002) → Foundational (T003–T010)
  → A1 Structured (T011–T015)
    → A2 Switch mode (T016–T037)
      → A3 Compact (T038–T049) ─┐
      → A4 Minimal (T050–T055) ─┼→ A5 Act on a line (T056–T058)
                                └→ A6 Keep up to date (T059–T060)
  → A7 CLI unchanged (T061–T062)  (any time after T009)
All → Polish (T063–T065)
```

A3 and A4 can be built side by side once A2 is done (A4 needs `PlanChangePath` from T039).

## Parallel examples

- **Foundational:** T003, T004, T005, T006 together (one test file, separate tests; write them in one pass).
- **A2:** T016–T017 (integration) alongside T022–T024 (memory tests); the settings GREEN (T018–T020) alongside the memory GREEN (T025).
- **A3:** T038 alongside T040–T043.
- **A4:** T050–T051 together; can start alongside A3 after T039.
- **A5:** T056 and T057 together.
- **Polish:** T063 and T064 together.

## Implementation strategy

1. **First increment:** Setup, Foundational and A1. Core marks own changes; the list goes through
   the layout with no visible change. Low risk, and the riskiest rule (`IsOwnChange`) is tested
   first.
2. **A2:** the choice shows and remembers the mode (Compact and Minimal look like Structured until
   laid out).
3. **A3 and A4:** the two new layouts, each shippable on its own.
4. **A5–A7:** guards on acting, reloads and the command-line app.
5. **Polish:** docs and the full suite.

## Summary

| Action | Tasks |
|---|---|
| Setup | 2 |
| Foundational | 8 |
| A1 Structured | 5 |
| A2 Switch mode | 22 |
| A3 Compact | 12 |
| A4 Minimal | 6 |
| A5 Act on a line | 3 |
| A6 Keep up to date | 2 |
| A7 CLI unchanged | 2 |
| Polish | 3 |
| **Total** | **65** |

Test suites with a missing or `TBD` **When to use**: none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Fixed while checking (when the task list was made): added an integration test for an older
`code-editor.json` without the mode (C5, `Settings/` change); added headless UI tests for Compact
and Minimal, since the panel shows something new in each (C5); added the `MapText` labels task for
the three choices (C2); added a CLI guard so the new DTO field can't leak into its output (C4).

Checked again after implementing: no task was added. The tasks changed along the way (T008–T010,
T045–T048, T052–T055, T065; see their notes) still trace to the design and keep their test-first
order, so every check still passes.
