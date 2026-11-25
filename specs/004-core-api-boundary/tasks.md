# Tasks: Api boundary between the desktop app and Core

From [request.md](request.md) and [architecture/](architecture/system-architecture.md).

## Test commands

| What | Command |
|---|---|
| Focused test | `dotnet test <test project path> --filter "FullyQualifiedName~<TestClass>.<TestMethod>"` |
| One suite | `dotnet test <test project path>` |
| Full suite | `dotnet test VizArchitect.sln` |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Test suites

| Suite | Project(s) | Used here for |
|---|---|---|
| Unit | `tests/Core/VizArchitect.Core.Tests`, `tests/Apps/VizArchitect.App.Desktop.Tests` | The new Core `Api/` classes (`SystemMapper`, `OpenSystemApi`, `SystemSessionsApi`, `AddVizArchitectCore`); the app's view model tests, moved onto the Api fakes as guards |
| Integration | `tests/Core/VizArchitect.Core.IntegrationTests` | One test that `AddVizArchitectCore` wires the settings file from its options (it writes a real file) |
| Headless UI | `tests/Apps/VizArchitect.App.Desktop.UiTests` | No new tests: nothing users see changes. The existing tests move onto the Api fakes and act as guards |

This is a refactor: **no behavior changes** (request). The app-side work changes no behavior, so it
has no RED tasks; it's guarded by the existing app tests, moved onto the fakes, and ends with the
full suite. The new Core `Api/` classes are new logic, so they're built test-first.

Paths below are short: `Desktop/` = `src/Apps/VizArchitect.App.Desktop/`, `Core/` =
`src/Core/VizArchitect.Core/`, `Api/` = `src/Core/VizArchitect.Core.Api/`, `Common/` =
`src/Core/VizArchitect.Domain.Common/`, `DesktopTests/` = `tests/Apps/VizArchitect.App.Desktop.Tests/`,
`UiTests/` = `tests/Apps/VizArchitect.App.Desktop.UiTests/`, `CoreTests/` =
`tests/Core/VizArchitect.Core.Tests/`, `IntTests/` = `tests/Core/VizArchitect.Core.IntegrationTests/`.

Before writing code, invoke the `mich-write-code` skill (AGENTS.md).

## Phase 1: Setup

- [x] T001 Run `dotnet test VizArchitect.sln` and record that every existing test passes before any change.
- [x] T002 Add `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.DependencyInjection.Abstractions` (same current stable version) to `Directory.Packages.props`.
  - *Changed:* version 10.0.10 for both.
- [x] T003 Create `Common/VizArchitect.Domain.Common.csproj` (empty project file, like `Core/VizArchitect.Core.csproj`; no references) and add it to `VizArchitect.sln` under the `src/Core` folder.
- [x] T004 Create `Api/VizArchitect.Core.Api.csproj` referencing `Common/`, and add it to `VizArchitect.sln` under `src/Core`.
- [x] T005 Add project references: `Core/` → `Api/` and `Common/` plus the `Microsoft.Extensions.DependencyInjection.Abstractions` package; `Desktop/` → `Api/` and `Common/` plus the `Microsoft.Extensions.DependencyInjection` package (it keeps its `Core/` reference for `AddVizArchitectCore`). Run `dotnet build VizArchitect.sln`.
  - *Changed:* also fixed four missing `<param>` doc warnings on `Component`'s constructor (from request 003), so the build is warning-free.

## Phase 2: Foundational

### 2a. Move the shared value types and errors to Domain.Common (no behavior change)

- [x] T006 Move `Core/Systems/ItemId.cs`, `Core/Systems/CodePath.cs`, `Core/Systems/DomainRuleException.cs`, `Core/Storage/SystemFolderException.cs` and `Core/Settings/CodeLocationSource.cs` to `Common/` with `git mv`, changing their namespace to `VizArchitect.Domain.Common` and nothing else.
- [x] T007 Add `using VizArchitect.Domain.Common;` wherever those types are used: `Core/`, `Desktop/`, `CoreTests/`, `IntTests/`, `DesktopTests/`, `UiTests/` (remove `using`s left unused). Keep `CoreTests/Systems/ItemIdTests.cs` and `CodePathTests.cs` where they are.
- [x] T008 Run `dotnet test VizArchitect.sln`; every test passes unchanged.

### 2b. The Core.Api contract (D1)

- [x] T009 Create the DTOs in `Api/` (namespace `VizArchitect.Core.Api`), each documented with `///`: `SystemDto` (`Id`, `Name`, `Description`, `SharedCodeLocation`, `LastRefreshedAt`, `Components`), `ComponentDto` (`Id`, `Name`, `Description`, `BuildUnits`), `BuildUnitDto` (`Id`, `Name`, `Description`, `CodePath`, `ComponentId`), `CodeLocationsDto` (`MachinePath`, `SharedPath`, `PickedSource`, `CannotShareReason`) as `sealed record`s; `FolderCheckDto` (`IsUsable`, `Reason`) and `ItemIdChange` (`Kind`, `ComponentId`, `PreviousId`, `Id`) as `readonly record struct`s; `ItemKind` enum (`Component`, `BuildUnit`); `OpenSystemChangedEventArgs : EventArgs` (`IdChange`).
- [x] T010 Create `Api/ISystemSessions.cs` and `Api/IOpenSystem.cs` with the members in [the class diagram](architecture/vizarchitect-app-desktop/class-diagram.md), each documented with `///`, including which exceptions it throws. Run `dotnet build VizArchitect.sln`.

### 2c. Mapping Core to the Api's DTOs (D2)

- [x] T011 [P] RED: Unit — `CoreTests/Api/SystemMapperTests.cs` `ToDto_CopiesTheSystemItsComponentsAndTheirBuildUnits` (IDs, names, descriptions, shared code location, last refreshed, code paths, owner component IDs). Fails today: `SystemMapper` doesn't exist.
- [x] T012 [P] RED: Unit — `CoreTests/Api/SystemMapperTests.cs` `IdChangeOf_AComponentIdChange_IsAComponentIdChange`, `IdChangeOf_ABuildUnitIdChange_NamesItsComponent`, `IdChangeOf_AnEditThatKeepsTheId_IsNull`, `IdChangeOf_OtherChangesAndNull_AreNull`. Fails today: `SystemMapper` doesn't exist.
- [x] T013 GREEN: Create `Core/Api/SystemMapper.cs` (static): `ToDto(SoftwareSystem)`, `IdChangeOf(ISystemChange?)` reading `EditComponentChange` and `EditBuildUnitChange`. Makes T011–T012 pass.
  - *Changed:* Core's adapters live in `Core/ApiAdapters/` (namespace `VizArchitect.Core.ApiAdapters`) instead of `Core/Api/`, so they don't share `VizArchitect.Core.Api`'s namespace and an app `using VizArchitect.Core.Api;` can't reach them by accident. Their tests are in `CoreTests/ApiAdapters/`. Every later task's `Core/Api/` and `CoreTests/Api/` paths mean these folders.
- [x] T014 REFACTOR: Split `ToDto` into small private methods per item kind; run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - *Changed:* nothing to split: `ToDto` already has one small method per item kind.

### 2d. The open system's reads and change event (D2)

- [x] T015 [P] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `Current_IsTheSystemAsItIsNow` (after applying an `AddComponentChange` to the wrapped `OpenSystem`), `FolderPathHasUnsavedChangesAndCodeLocation_ComeFromTheOpenSystem`. Fails today: `OpenSystemApi` doesn't exist.
- [x] T016 [P] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `Changed_IsRaisedWhenTheOpenSystemChanges_WithItsIdChange` (an `EditComponentChange` with a new ID gives `IdChange` with `Kind = Component`; a save gives null). Fails today: `OpenSystemApi` doesn't exist.
- [x] T017 [P] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `CodeLocations_SayWhySharingIsNotPossibleBeforeTheFirstSave` (never-saved system: `CannotShareReason` is `OpenSystem.SaveBeforeSharingReason`; saved: null; machine path, shared path and picked source copied). Fails today: `OpenSystemApi` doesn't exist.
- [x] T018 GREEN: Create `Core/Api/OpenSystemApi.cs` implementing `IOpenSystem`'s reads and `Changed`: wraps an `OpenSystem`, maps through `SystemMapper`, subscribes to `OpenSystem.Changed` and raises its own `Changed` with `SystemMapper.IdChangeOf(args.Change)`. Write methods throw `NotImplementedException` until their phase. Add `SystemMapper.ToDto(OpenSystem)` for `CodeLocationsDto`. Makes T015–T017 pass.
  - *Changed:* the code location mapping is `SystemMapper.CodeLocationsOf(OpenSystem)`.
- [x] T019 REFACTOR: Run `dotnet test tests/Core/VizArchitect.Core.Tests`.

## Phase 3: A1 Startup wiring ([flow](architecture/vizarchitect-app-desktop/flows/startup.md), Refactor goal; OQ3, OQ4)

**Goal:** `services.AddVizArchitectCore(options => ...)` registers everything Core needs, from its
options. **Test on its own:** build a provider, resolve `ISystemSessions`, start a system.

- [x] T020 [P] [A1] RED: Unit — `CoreTests/Api/ServiceCollectionExtensionsTests.cs` `AddVizArchitectCore_ProvidesSystemSessions` (resolve `ISystemSessions` from a provider built after `AddVizArchitectCore`, with a settings path in a temp location; it's one shared instance). Fails today: `AddVizArchitectCore` doesn't exist.
- [x] T021 [P] [A1] RED: Integration — `IntTests/Api/AddVizArchitectCoreTests.cs` `AddVizArchitectCore_KeepsThisMachinesCodeLocationInTheOptionsSettingsFile` (through the resolved `ISystemSessions`: open a system saved in a `TempFolder`, `SetMachineCodeLocation`, then the settings file at the options' path exists and holds it). Fails today: `AddVizArchitectCore` doesn't exist.
- [x] T022 [A1] GREEN: Create `Core/Api/VizArchitectCoreOptions.cs` (`CodeLocationSettingsFilePath`) and `Core/Api/ServiceCollectionExtensions.cs` with `AddVizArchitectCore(this IServiceCollection, Action<VizArchitectCoreOptions>)`, registering singletons `ISystemFolderStore` → `JsonSystemFolderStore`, `ICodeLocationSettings` → `JsonCodeLocationSettings(path)`, `SystemSessions`, `ISystemSessions` → `SystemSessionsApi`. Create `Core/Api/SystemSessionsApi.cs` with a constructor taking `SystemSessions` (its methods filled in by A2–A4). Makes T020–T021 pass once A2 and A3 are in (T021 needs `Open`); until then they fail at the first unbuilt method.
  - *Changed:* T020 passed once A2 was in; T021 also needs `Save` (A4) and `SetMachineCodeLocation` (A6), so it passes after A6. `AddVizArchitectCore` throws `ArgumentException` if the settings path isn't set.
- [x] T023 [A1] REFACTOR: Run the Core unit and integration suites.
  - *Changed:* nothing to tidy in A1; the Core unit and integration suites were re-run after A6 (when T021 passed) and in T060, all passing.

## Phase 4: A2 Start a new system ([flow](architecture/vizarchitect-app-desktop/flows/new-system.md), request 1)

**Goal:** `ISystemSessions.CreateNew` starts a system as unsaved work. **Test on its own:** create
through the Api and read `Current`.

- [x] T024 [P] [A2] RED: Unit — `CoreTests/Api/SystemSessionsApiTests.cs` `CreateNew_ReturnsTheNewSystemAsUnsavedWork` and `CreateNew_WithABadId_ThrowsDomainRuleException`. Fails today: `SystemSessionsApi.CreateNew` isn't written.
- [x] T025 [A2] GREEN: `SystemSessionsApi.CreateNew` wraps `SystemSessions.CreateNew` in a new `OpenSystemApi`. Makes T024 pass.
- [x] T026 [A2] REFACTOR: Run the Core unit suite.

## Phase 5: A3 Open a system ([flow](architecture/vizarchitect-app-desktop/flows/open-system.md), request 2, 10)

**Goal:** `ISystemSessions.Open` opens a saved system with this machine's code location. **Test on
its own:** put a system in the fake store, open it through the Api.

- [x] T027 [P] [A3] RED: Unit — `CoreTests/Api/SystemSessionsApiTests.cs` `Open_ReturnsTheSavedSystemWithNoUnsavedWork` and `Open_AFolderThatCannotBeRead_ThrowsSystemFolderException` (fake store's `LoadFailure`). Fails today: `SystemSessionsApi.Open` isn't written.
- [x] T028 [A3] GREEN: `SystemSessionsApi.Open` awaits `SystemSessions.Open` and wraps the result. Makes T027 pass (and T020–T021 with A2).
- [x] T029 [A3] REFACTOR: Run the Core unit and integration suites.

## Phase 6: A4 Save, and leaving with unsaved work ([flow](architecture/vizarchitect-app-desktop/flows/save-and-leave.md), request 3, 3.1, 3.2, 10)

**Goal:** check a folder, save, and know about unsaved work through the Api. **Test on its own:**
add a component, save through the Api, see the fake store's save call and no unsaved work.

- [x] T030 [P] [A4] RED: Unit — `CoreTests/Api/SystemSessionsApiTests.cs` `CheckFolder_GivesTheStoresAnswer` (usable, and not usable with the reason). Fails today: `SystemSessionsApi.CheckFolder` isn't written.
- [x] T031 [P] [A4] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `Save_SavesTheOpenSystemAndRaisesChanged` (fake store records the folder; `HasUnsavedChanges` false; `Changed` with null `IdChange`) and `Save_WhenTheStoreFails_LetsTheErrorThrough`. Fails today: `OpenSystemApi.Save` throws `NotImplementedException`.
- [x] T032 [A4] GREEN: `SystemSessionsApi.CheckFolder` maps `FolderCheck` to `FolderCheckDto`; `OpenSystemApi.Save` calls `OpenSystem.Save`. Makes T030–T031 pass.
- [x] T033 [A4] REFACTOR: Run the Core unit suite.

## Phase 7: A5 Edit the system's details ([flow](architecture/vizarchitect-app-desktop/flows/edit-system-details.md), request 4)

**Goal:** `IOpenSystem.EditSystemDetails` changes ID, name and description under the same rules.
**Test on its own:** edit through the Api and read `Current`.

- [x] T034 [A5] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `EditSystemDetails_ChangesTheSystemAsUnsavedWork` and `EditSystemDetails_WithABlankName_ThrowsAndChangesNothing`. Fails today: the method throws `NotImplementedException`.
- [x] T035 [A5] GREEN: `OpenSystemApi.EditSystemDetails` applies an `EditSystemDetailsChange`. Makes T034 pass.
- [x] T036 [A5] REFACTOR: Run the Core unit suite.

## Phase 8: A6 Set where the code is ([flow](architecture/vizarchitect-app-desktop/flows/code-location.md), request 5, 7.1, 10)

**Goal:** the code location and code path calls pass through unchanged. **Test on its own:** set
each kind through the Api and read `CodeLocation` / `CodeLocations`.

- [x] T037 [A6] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `SetMachineCodeLocation_IsUsedAndRaisesChanged`, `SetSharedCodeLocation_OnANeverSavedSystem_ThrowsTheSaveFirstReason`, `PickCodeLocationSource_SwitchesWhichIsUsed`, `CodePathFor_TurnsAFullPathInsideTheCodeLocationIntoARelativeOne`. Fails today: the methods throw `NotImplementedException`.
- [x] T038 [A6] GREEN: `OpenSystemApi`'s `SetMachineCodeLocation`, `SetSharedCodeLocation`, `PickCodeLocationSource` and `CodePathFor` call `OpenSystem`'s. Makes T037 pass.
- [x] T039 [A6] REFACTOR: Run the Core unit suite.

## Phase 9: A7 See and change components ([flow](architecture/vizarchitect-app-desktop/flows/components.md), request 6)

**Goal:** add, edit (with an ID change event) and remove components through the Api. **Test on its
own:** add, rename and remove through the Api and read `Current` and `Changed`.

- [x] T040 [A7] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `AddComponent_AddsItAsUnsavedWork`, `AddComponent_WithATakenName_Throws`, `EditComponent_WithANewId_RaisesChangedWithTheIdChange`, `RemoveComponent_RemovesItAndItsBuildUnits`. Fails today: the methods throw `NotImplementedException`.
- [x] T041 [A7] GREEN: `OpenSystemApi.AddComponent`, `EditComponent`, `RemoveComponent` apply `AddComponentChange`, `EditComponentChange`, `RemoveComponentChange`. Makes T040 pass.
- [x] T042 [A7] REFACTOR: Run the Core unit suite.

## Phase 10: A8 See and change build units ([flow](architecture/vizarchitect-app-desktop/flows/build-units.md), request 7, 7.1)

**Goal:** add, edit (with an ID change event naming the component) and remove build units through
the Api. **Test on its own:** as A7, for build units.

- [x] T043 [A8] RED: Unit — `CoreTests/Api/OpenSystemApiTests.cs` `AddBuildUnit_AddsItToItsComponent`, `AddBuildUnit_WithATakenIdInTheComponent_Throws`, `EditBuildUnit_WithANewId_RaisesChangedNamingItsComponent`, `RemoveBuildUnit_RemovesIt`. Fails today: the methods throw `NotImplementedException`.
- [x] T044 [A8] GREEN: `OpenSystemApi.AddBuildUnit`, `EditBuildUnit`, `RemoveBuildUnit` apply the build unit changes. Makes T043 pass.
- [x] T045 [A8] REFACTOR: Remove any `NotImplementedException` left in `OpenSystemApi` and `SystemSessionsApi`; run the Core unit and integration suites.

## Phase 11: A9 The app goes through the Api ([flow](architecture/vizarchitect-app-desktop/flows/map-keeps-up.md), request 8, 9, and 1–7 on the app side; D3, OQ5, OQ6)

**Goal:** the app and its tests use only Core.Api and Domain.Common (plus `AddVizArchitectCore` at
startup), and behave exactly as before. **Test on its own:** the full desktop unit and UI suites
pass against the fakes, and the app starts.

No behavior changes, so no RED tasks: the existing app tests are the guards, moved onto the fakes.
The app and its tests don't build between T048 and T055; build and test at T056.

- [x] T046 [A9] Create `DesktopTests/Fakes/FakeOpenSystem.cs` (implements `IOpenSystem`): holds a `SystemDto` and replaces it on each edit (add, edit with re-ID including build units following their component, remove including a component's build units), with no uniqueness rules; edits parse nothing (IDs arrive as `ItemId`); marks unsaved; raises `Changed` with the `ItemIdChange` for an ID change; records each call's name in `Calls`; `FailNextWith(message)` makes the next write throw `DomainRuleException(message)`; `Save` records `SavedTo`, sets `FolderPath` if null, clears unsaved and raises `Changed`, or throws a queued exception from `FailSaveWith`; the code location methods keep `CodeLocation` / `CodeLocationsDto` state (sharing refused with a reason while `FolderPath` is null); `CodePathFor` makes a full path relative to `CodeLocation` with `Path.GetRelativePath` and `CodePath.Parse`, or throws when there's no code location. Also a constructor taking a starting `SystemDto` and folder path.
  - *Changed:* the fake also has `StartWithCodeLocations(machinePath, sharedPath, pickedSource)` for tests that start from a system with code locations already set, and a static `NewSystem()`.
- [x] T047 [A9] Create `DesktopTests/Fakes/FakeSystemSessions.cs` (implements `ISystemSessions`): `CreateNew` parses the ID with `ItemId.Parse` (so a bad ID throws), refuses a blank name with `DomainRuleException`, and returns a new `FakeOpenSystem` with unsaved work, kept in `Created`; `Open` returns a queued `FakeOpenSystem` (`AnswerOpen`) or throws a queued exception (`FailOpenWith`); `CheckFolder` returns queued `FolderCheckDto`s, usable by default.
  - *Changed:* `PutSystem(folder, fake)` hands back a given fake on `Open`; `FailOpenWith(exception)` makes the next open fail.
- [x] T048 [A9] Switch startup: `Desktop/App.axaml.cs` `CreateMainWindow` makes a `ServiceCollection`, calls `AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = CodeLocationSettingsPath())`, builds the provider, gets `ISystemSessions`, and passes it to `MainWindowViewModel`.
  - *Changed:* the app's startup uses `VizArchitect.Core.ApiAdapters` for `AddVizArchitectCore` (see T013's folder change); the provider lives for the app's lifetime.
- [x] T049 [A9] Switch the main window: `Desktop/ViewModels/MainWindowViewModel.cs` (`ISystemSessions`, `IOpenSystem`, `FolderCheckDto`), `UnsavedWorkGuard.cs` (`IOpenSystem?`), `NewSystemDialogViewModel.cs` (`CreatedSystem` is `IOpenSystem?`).
- [x] T050 [A9] Switch the map: `SystemMapViewModel.cs` (`IOpenSystem`; status bar from `Current.LastRefreshedAt`; breadcrumbs from `Current`; `FollowComponentIdChange(ItemIdChange?)` re-keys on `Kind = Component`; dropped levels from `Current.Components`), `MapLevelViewModel.cs` (`Reload(ItemIdChange?)` from `OpenSystemChangedEventArgs.IdChange`), `SystemLevelViewModel.cs` (boxes from `Current.Components`; `PreviousKey` from `IdChange`; remove calls `RemoveComponent`), `ComponentLevelViewModel.cs` (boxes from the component's `BuildUnits`; `PreviousKey` from `IdChange` with `Kind = BuildUnit` and matching `ComponentId`; remove calls `RemoveBuildUnit`).
- [x] T051 [A9] Switch the dialogs: `ComponentDialogViewModel.cs`, `RenameComponentDialogViewModel.cs`, `SystemDetailsDialogViewModel.cs`, `BuildUnitDialogViewModel.cs`, `RenameBuildUnitDialogViewModel.cs`, `CodePathDialogViewModel.cs` and `CodePathFieldViewModel.cs` take `IOpenSystem` and `ComponentDto` / `BuildUnitDto`, and call its methods instead of building change classes. `CodeLocationDialogViewModel.cs` reads `CodeLocationsDto` and refuses sharing with `CannotShareReason`.
- [x] T052 [A9] Check `Desktop/` uses no `VizArchitect.Core` namespace except `VizArchitect.Core.Api` and the one `AddVizArchitectCore` call in `App.axaml.cs` (`grep -rn "using VizArchitect.Core" src/Apps`).
- [x] T053 [A9] Move `DesktopTests/` onto the fakes: every `ViewModels/*Tests.cs` builds `FakeSystemSessions` / `FakeOpenSystem` instead of `SystemSessions` / `OpenSystem`, sets up state with the fake's methods, scripts rule failures with `FailNextWith` where a test relied on a real rule (a taken ID or name), and asserts the same outcomes. `Map/` tests are unchanged.
  - *Changed:* three tests that relied on Core's rules (a taken component ID or name, a taken build unit ID) now script the failure with `FailNextWith` and check the dialog shows exactly that message. The system details test checks the fake's last call instead of Core's pending change.
- [x] T054 [A9] Move `UiTests/` onto the fakes the same way; `SaveTests.cs` and `OpenTests.cs` check the fake's `SavedTo` / the opened fake instead of real files and `TempFolder`.
  - *Changed:* `SaveTests` checks the folder the fake saved to instead of a real `system.json` (renamed `FileSave_AfterNewSystem_SavesToTheFolderClearsTheStarAndGreysOutSave`); `OpenTests` opens a fake system instead of a real folder. The "nothing changed" checks in `MapNavigationTests` and `DrillDownTests` count the fake's recorded calls instead of Core's pending changes.
- [x] T055 [A9] Change the app test projects' references: `DesktopTests/VizArchitect.App.Desktop.Tests.csproj` drops `VizArchitect.Core` and `VizArchitect.Core.Tests`; `UiTests/VizArchitect.App.Desktop.UiTests.csproj` drops `VizArchitect.Core` and `VizArchitect.Core.IntegrationTests`. Check with `grep -rn "using VizArchitect.Core" tests/Apps` that only `VizArchitect.Core.Api` is used.
- [x] T056 [A9] Run `dotnet test VizArchitect.sln`; every test passes. Any test that fails points to a behavior change: fix the app code (or the fake, if it doesn't do what Core does) until it passes, without changing what the test checks.
  - *Changed:* also fixed an xUnit1051 warning in the new integration test (pass the test's cancellation token).
- [x] T057 [A9] REFACTOR: Remove dead code left by the switch (unused `using`s, helpers that built Core objects in tests, `OpenSystem.SaveBeforeSharingReason` references in the app); run the desktop unit and UI suites.

## Phase 12: Polish

- [x] T058 Run `/mich-docs-init-module-architecture "VizArchitect.Core.Api" src/Core/VizArchitect.Core.Api` and `/mich-docs-init-module-architecture "VizArchitect.Domain.Common" src/Core/VizArchitect.Domain.Common`.
  - *Changed:* both module docs written by following the skill; `modules/README.md` and `services.md` list both modules, and the desktop `components.md` links them.
- [x] T059 Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/` (services, modules index, desktop component docs, Core module doc, unit and headless UI test suite docs), matching names to what was built.
  - *Changed:* applied with `ApiAdapters/` (not `Api/`) for Core's adapter folder throughout; also fixed a stale `JsonSystemFolderStore` mention in the headless UI suite's intro.
- [x] T060 Run `dotnet build VizArchitect.sln` and `dotnet test VizArchitect.sln`; no warnings, all pass.
- [x] T061 Run the app (`dotnet run --project src/Apps/VizArchitect.App.Desktop`) and confirm it starts and opens a system; note anything that differs from before.
  - *Changed:* the app was launched with `dotnet run` and ran without errors (startup now goes through `AddVizArchitectCore`) until stopped after 20 seconds. Opening a system by hand couldn't be done from this session; the open, save and code location flows are covered by the UI tests (against the fakes) and Core's adapter, unit and integration tests. A manual pass is left to the user.

## Dependencies

```text
Setup → Foundational (2a → 2b → 2c → 2d)
  → A1 Startup ─┐ (T020–T021 pass once A2, A3 are in)
  → A2 New ─────┤
  → A3 Open ────┤
  → A4 Save     │
  → A5 Details  │   A4–A8 are independent of each other
  → A6 Code loc │
  → A7 Components
  → A8 Build units
A1–A8 → A9 App switch → Polish
```

- 2a before everything: the moved types are used by the Api contract.
- A9 needs every `IOpenSystem` method implemented (A2–A8), since the app uses all of them.

## Parallel examples

- **Setup:** T003 and T004 together.
- **Foundational:** T011 and T012 together; T015–T017 together.
- **A1:** T020 (unit) and T021 (integration) together.
- **A4–A8:** each phase works on its own methods in `OpenSystemApi`; their RED tasks (T030–T031,
  T034, T037, T040, T043) can be written together, then the GREENs done one after another (same
  file).
- **A9:** T046 and T047 together (fakes) while T048–T051 switch the app.
- **Polish:** T058 and T059 together.

## Implementation strategy

1. **Smallest useful increment:** Setup and Foundational 2a. Domain.Common exists and the shared
   types live there; nothing else changes and every test still passes.
2. Then 2b–2d and A1–A8: the whole Core.Api exists and is implemented and tested in Core, while the
   app still calls Core directly. Shippable at any point.
3. Then A9 in one go: the app and its tests switch to the Api. Don't ship halfway through A9.
4. Then Polish.

## Summary

| Action | Tasks |
|---|---|
| Setup | 5 |
| Foundational | 14 |
| A1 Startup | 4 |
| A2 New system | 3 |
| A3 Open system | 3 |
| A4 Save and leave | 4 |
| A5 Edit system details | 3 |
| A6 Code location | 3 |
| A7 Components | 3 |
| A8 Build units | 3 |
| A9 App switch | 12 |
| Polish | 4 |
| **Total** | **61** |

No test suite's **When to use** is missing or `TBD`.

## Completion checks

Re-run after implementation, against the task list as built.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every
  RED task names its suite.

**Fixed while checking (planning):**
- C1: the map-keeps-up flow (request 8, 9) is the app side of the switch, so it's A9's phase; the
  Core side of `Changed` is in Foundational 2d (T016).
- C2: `ItemKind`, `OpenSystemChangedEventArgs` and `FolderCheckDto` were folded into T009;
  `CannotShareReason` has its own test (T017).
- C4: Foundational 2a and A9 change no behavior, so they have no RED tasks; they end with the full
  suite (T008, T056) and A9's guards are the existing app tests moved onto the fakes.
- C5: `AddVizArchitectCore` wires a real settings file, so it gets an integration test (T021) as
  well as a unit test (T020). No headless UI test is new: nothing users see changes.

**Changed during implementation (still passing C1–C5):**
- C2: Core's adapters are in `ApiAdapters/` (namespace `VizArchitect.Core.ApiAdapters`), not
  `Api/`, so an app `using VizArchitect.Core.Api;` can't reach them (T013). The code location
  mapping is `SystemMapper.CodeLocationsOf` (T018). `FakeOpenSystem.StartWithCodeLocations` and
  `FakeSystemSessions.PutSystem` / `FailOpenWith` were added for test setup (T046, T047).
- C4: T021 needed A4 and A6 as well as A2 and A3 to pass; it passed after A6 (noted on T022).
  Three app tests that relied on Core's rules now script the failure (T053), and the save and open
  UI tests check the fakes instead of real files (T054); real file handling stays covered by
  Core's integration tests.
- T061 only confirmed the app starts; a hands-on pass is left to the user.
