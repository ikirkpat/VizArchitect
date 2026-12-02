# Tasks: map actions without freezing (bug 001)

**Inputs:** `request.md`, `root-cause.md`, `architecture/` (D1 A, D2 A, D3 A).

**Test commands**

| What | Command |
|---|---|
| Focused, one test | `dotnet test <test project> --filter "FullyQualifiedName~<TestName>"` |
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Desktop unit tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| Headless UI tests | `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests` |
| Performance tests (Release only) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` (the performance tests are explicit, so they're skipped) |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop
> on.

**Suites used**
- **Unit:** changed logic in one Core class or one desktop view model.
- **Headless UI:** a user action that changes what the map shows.
- **Performance:** new, from D3. Times Core in Release against a copy of MiRead.
- **Integration:** not used. No `Storage`, `Settings` or adapter code changes.

---

## Phase 1: Setup

- [x] T001 Create `tests/Core/VizArchitect.Core.PerformanceTests/VizArchitect.Core.PerformanceTests.csproj` (xUnit v3, same package versions as `tests/Core/VizArchitect.Core.IntegrationTests`). Reference `VizArchitect.Core`, `VizArchitect.Core.Api` and `VizArchitect.CodePort.Net`, and add the project to `VizArchitect.sln` (D3).
- [x] T002 Add `tests/Core/VizArchitect.Core.PerformanceTests/MiReadCopy.cs`. It copies `sample_systems/MiRead` to a new temporary folder, opens its `.vas` file through a `ServiceCollection` with `AddCSharpCodeAdapter` and `AddVizArchitectCore` (settings file in the temporary folder), starts and opens an empty plan, and deletes the folder on `Dispose`. It also gives `SisService`'s constructor as a `LinkEndRef`, and the "reference" source point ID (D3).
- [x] T003 Build the solution: `dotnet build VizArchitect.sln`.

## Phase 2: Foundational (blocks every action)

**Goal:** Core reads that are safe from any thread (D1), and a `MapActivity` every level can run
its slow work through.

### Core: one unchanging copy of the state per change (D1)

- [x] T004 [P] RED (unit): `Snapshot_KeepsPlansAndIsUnchangedByLaterEdits` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCopyTests.cs`. It takes a snapshot of a system with a plan, adds a component to the original, and checks the snapshot still has the plan and not the new component. Fails today: `SoftwareSystem.Snapshot()` doesn't exist.
- [x] T005 GREEN: add `SoftwareSystem.Snapshot()` in `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs`, next to `Copy()`. It's the same shallow copy, plans included.
- [x] T006 RED (unit): `CodeMapFor_AfterAChange_ShowsTheChange` and `CodeMapFor_FromAnotherThread_GivesTheSameMap` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiTests.cs`. The second calls `CodeMapFor` through `Task.Run` and compares it with a call on the test thread. The first is a **guard test**, since it works today. The second may pass today too, so mark it a **guard test** if it does. It's kept as the contract D1 adds.
- [x] T007 GREEN: add `src/Core/VizArchitect.Core/ApiAdapters/ReadSnapshot.cs` (internal sealed). It holds the shown system (`PlannedView.Shown`, or `System.Snapshot()` with no plan), the `PlannedSystem?`, a copy of the build units marked new, the code location, and `Lazy<CodeIndex>` and `Lazy<CodeSpotFinder>` (thread-safe mode). In `OpenSystemApi.cs`, build one in the constructor and again in `OnOpenSystemChanged`, swapping the field whole. `CodeMapFor`, `LinkTargetsFor` and `Find` read only the snapshot. Remove the `codeIndex` and `spotFinder` fields.
- [x] T008 REFACTOR: tidy `OpenSystemApi.cs` (one private `Snapshot` getter, no leftover `ShownSystem` use in the three reads). Document in `src/Core/VizArchitect.Core.Api/IOpenSystem.cs` that `CodeMapFor`, `LinkTargetsFor` and `Find` are safe from any thread and show the system as of the last `Changed`. Run `dotnet test tests/Core/VizArchitect.Core.Tests`.

### Desktop: background runner and `MapActivity`

- [x] T009 [P] Add `src/Apps/VizArchitect.App.Desktop/ViewModels/IBackgroundRunner.cs` (`Task<T> Run<T>(Func<T> work)`, `Task Delay(TimeSpan time)`) and `TaskBackgroundRunner.cs` (`Task.Run`, `Task.Delay`), with doc comments. No behavior to test: the class only passes calls through to the framework.
- [x] T010 [P] Add test fakes in `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/`:
  - `InlineBackgroundRunner.cs`: runs work at once, and its delay never ends unless `EndDelays()` is called.
  - `HeldBackgroundRunner.cs`: work and delays finish only when the test calls `FinishWork()` and `EndDelays()`.
- [x] T011 RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapActivityTests.cs`:
  - `Run_WhileWorking_IsBusy`
  - `Run_BeforeTheDelayEnds_HidesTheBar`
  - `Run_AfterTheDelayEnds_ShowsTheBar`
  - `Run_WhenDone_IsNotBusyAndHidesTheBar`
  - `Run_TwoAtOnce_StaysBusyUntilBothEnd`
  - `RunInBackground_GivesTheWorksResult`

  Fail today: `MapActivity` doesn't exist.
- [x] T012 GREEN: add `src/Apps/VizArchitect.App.Desktop/ViewModels/MapActivity.cs`:
  - `ObservableObject` with `IsBusy` and `IsBarShown`;
  - `BarDelay` = 250 ms;
  - `Task Run(Func<Task> work)`, and `Task<T> RunInBackground<T>(Func<T> work)`, which runs through `IBackgroundRunner.Run` inside `Run`;
  - a count of runs in progress, with the bar shown only if the same busy stretch is still going when the delay ends.
- [x] T013 REFACTOR: tidy `MapActivity.cs`, guard clauses and documented members. Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests --filter "FullyQualifiedName~MapActivityTests"`.
- [x] T014 Pass the runner and activity through. This changes no behavior while tests use the inline runner.
  - `MainWindowViewModel` takes an `IBackgroundRunner`.
  - `App.axaml.cs` passes `new TaskBackgroundRunner()`.
  - `SystemMapViewModel` builds one `MapActivity`, exposes it as `Activity`, and passes it to `WorldLevelViewModel`, `SystemLevelViewModel`, `ComponentLevelViewModel` and `CodeLevelViewModel` through a new constructor parameter, stored on `MapLevelViewModel` as `Activity`.
  - Update every construction in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/*.cs` and `tests/Apps/VizArchitect.App.Desktop.UiTests/*.cs` to pass `new InlineBackgroundRunner()`, or `new MapActivity(new InlineBackgroundRunner())`.
- [x] T015 Re-run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` and `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`. Both must pass unchanged.

**Checkpoint:** Core reads are thread-safe, and every level has a `MapActivity`. Nothing looks
different to the planner yet.

---

## Phase 3: A1 — Start a call from a method (breakdown 1, 1.1, 1.2)

**Goal:** call targets are ready within 0.5 s (Release) on MiRead. The click returns at once, and
the targets fill in when ready.

**Tested on its own by:** the performance test T016, the Core unit tests T018 and T019, and the
`LinkingViewModel` and `MapLevelViewModel` unit tests T022 to T024.

### Core: the "already there?" check uses a hash set

- [x] T016 [P] [A1] RED (performance): `CallTargets_FromAMethodUnderAPlan_TakeHalfASecondAtMost` in `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs` (`[Trait("Category", "Performance")]`). It times `LinkTargetsFor(SisService's constructor, reference)` on `MiReadCopy` with a `Stopwatch`, after one warm-up call, and asserts at most 500 ms. Fails today: about 12 s in Release.
  - *Changed while building:* a `Trait` filter alone doesn't stop `dotnet test VizArchitect.sln` from running the tests. So each timing test is `[Fact(Explicit = true)]`, and the suite runs with `-c Release -- xUnit.Explicit=only`. RED confirmed: 12.8–12.9 s.
- [x] T017 [P] [A1] RED (unit): `Identity_IgnoresWhetherItWasFoundInCode` in `tests/Core/VizArchitect.Core.Tests/Systems/IntegrationTests.cs` (new). Two links that differ only in `IsFromCode` have equal `Identity`. Fails today: `Integration.Identity` doesn't exist.
- [x] T018 [P] [A1] RED (unit, **guard test**): `PlannedCodeLinkTargetsFor_TargetCalledInCode_IsRefusedAsAlreadyLinked` in `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemPlannedCodeTests.cs`. A "calls" link found in code (`IsFromCode: true`) between two members makes that target "already linked". It passes today and keeps the rule while the check changes.
- [x] T019 [P] [A1] RED (unit, **guard test**): `PlannedCodeLinkTargetsFor_GivesAVerdictForEveryOtherTypeAndMember` in `SoftwareSystemPlannedCodeTests.cs`. It covers a build unit's and a package's types and members, the source left out, the no-pattern refusal, and allowed targets with their pair. It passes today.
- [x] T020 [A1] GREEN:
  - add `Integration.Identity` (`this with { IsFromCode = false }`) in `src/Core/VizArchitect.Core/Systems/Integration.cs`, and make `IsSameLinkAs` compare identities;
  - in `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs`, have `PlannedCodeLinkTargetsFor` build `HashSet<Integration>` of every link's `Identity` once;
  - have `PlannedCodeVerdictFor` take `IReadOnlySet<Integration>` and check `Contains(link.Identity)`.
- [x] T021 [A1] REFACTOR: use the same identity set wherever a loop checks `AllLinks().Any(…IsSameLinkAs…)` per target in `SoftwareSystem*.cs`, if any. Leave single checks such as `AddCodeLink` alone. Run `dotnet test tests/Core/VizArchitect.Core.Tests`, then the T016 performance test in Release.
  - *Done:* the only other per-target check (`SoftwareSystem.Integrations.cs` `WhyRefused`) scans just the hand-made links across a component's build units, so it stays. Core unit tests: 636 passed. T016 now passes in Release (was 12.9 s).

### Desktop: the click returns at once, targets fill in

- [x] T022 [P] [A1] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/LinkingViewModelTests.cs`:
  - `VerdictFor_WhileTargetsArePending_IsNull`
  - `Fill_ThenVerdictFor_GivesCoresVerdict`
  - `TargetsReady_CompletesWhenFilled`

  Fail today: `LinkingViewModel` takes its targets in its constructor, and has no pending state.
- [x] T023 [P] [A1] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/MapLevelViewModelTests.cs` (or `CodeLevelViewModelTests.cs` for a code level), with `HeldBackgroundRunner`:
  - `StartLinking_BeforeTargetsArrive_StartsLinkingWithNoVerdicts`
  - `StartLinking_WhenTargetsArrive_FillsTheVerdicts`
  - `StartLinking_ChangedBeforeTargetsArrive_DropsThem` (linking stays ended)
  - `FinishLinkingOn_BeforeTargetsArrive_WaitsThenLinks`
  - *Result:* `BeforeTargetsArrive` and `FinishLinkingOn_BeforeTargetsArrive` were RED. `WhenTargetsArrive` and `ChangedBeforeTargetsArrive` already passed, since targets arrived synchronously. They're kept as guard tests.

  Fail today: `StartLinking` calls Core synchronously and sets verdicts at once.
- [x] T024 [A1] GREEN:
  - `LinkingViewModel.cs`: `Targets` nullable, `Fill(LinkTargetsDto)`, and `TargetsReady` (a `TaskCompletionSource`). `VerdictFor` is null while pending.
  - `MapLevelViewModel.StartLinking`: sets `Linking` pending at once, then `Activity.RunInBackground(() => OpenSystem.LinkTargetsFor(source, point))`, and fills only if `Linking` is still that same object.
  - `FinishLinkingOn`: awaits `linking.TargetsReady` before taking the verdict.
  - `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`: draws no target or not-allowed look while `Targets` is null.
  - *Changed while building:* `MapCanvas.Links.cs` needed no change, since `VerdictFor` is already null while pending. Added `LinkingViewModel.Abandon()`, and `FillTargets` always completes `TargetsReady`: a refused start (`DomainRuleException`) ends linking and shows the error, so a waiting finish never hangs.
- [x] T025 [A1] REFACTOR: tidy `StartLinking` and the fill callback, and update `LinkingViewModel`'s doc comments. Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - Desktop unit tests: 414 passed. Also fixed a new nullable warning in `ComponentLevelViewModelTests.cs:359`.
- [x] T026 [A1] Headless UI regression: run `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~LinkTests|FullyQualifiedName~CodeLinkTests|FullyQualifiedName~WorldLinkTests"`. The map shows linking as before, so no new UI test is needed: what the map shows doesn't change.
  - 29 passed.

**Checkpoint:** A1 is usable on its own. Starting a call on MiRead goes from about 12 s (Release)
to under 0.5 s.

---

## Phase 4: A2 — Add, remove or edit under a plan (breakdown 2, 2.1)

**Goal:** a change reloads only the level on screen, in the background, and Core's code map is
faster. Each change takes at most 1 s (Release).

**Tested on its own by:** the performance test T027, the guard unit tests T028 and T029, and the
level unit tests T033 to T035.

### Core: faster code map

- [x] T027 [P] [A2] RED (performance, **guard test**): in `MapActionTimingTests.cs`:
  - `ComponentCodeMap_ForTheCoreComponent_TakesASecondAtMost`
  - `PlanChange_ThenTheShownComponentsCodeMap_TakesASecondAtMost` (`AddComponent` under the plan, then `CodeMapFor` for the Core component)

  Each asserts at most 1000 ms in Release. Today's Release numbers (0.4–0.6 s) likely pass already, so these are guards against a slowdown. If either fails today, record it as RED.
- [x] T028 [P] [A2] RED (unit, **guard test**): `LinksTouching_GivesLinksInTheOrderFound_WithEitherEndHeld` in `tests/Core/VizArchitect.Core.Tests/CodeMaps/CodeIndexTests.cs` (new). It covers links from, to, and between two held owners, each given once, and none for unheld owners. It passes today.
- [x] T029 [P] [A2] RED (unit, **guard test**): `StatusOf_AskedTwice_GivesTheSameStatuses` and `StatusOf_InsideAnAddedItem_IsNew` in `tests/Core/VizArchitect.Core.Tests/Planning/PlannedSystemTests.cs`. Both pass today, and keep the rule while statuses are remembered.
  - Both pass.
- [x] T030 [A2] GREEN: speed up the code map without changing what it shows.
  - **`src/Core/VizArchitect.Core/CodeMaps/CodeIndex.cs`:**
    - index code links by the owner at each end, with their position;
    - have `LinksTouching` gather from those buckets, drop repeats, and sort by position;
    - remember `AncestorsOf(owner, key, grouping)` results in a `ConcurrentDictionary`.
  - **`CodeMapBuilder.cs`:** remember `DeepestShownBoxOf` per `LinkEnd` in a `Dictionary`, for one build.
  - **`src/Core/VizArchitect.Core/Planning/PlannedSystem.cs`:** remember `StatusOf` per `PlanItemRef` in a `ConcurrentDictionary`.
- [x] T031 [A2] REFACTOR: tidy the three classes, with comments on why each remembered result is safe (its owner never changes once built). Run `dotnet test tests/Core/VizArchitect.Core.Tests` and the performance tests in Release.
  - **Changed:** remembering results alone didn't speed up the first map after a change, since every change takes a new snapshot and starts with empty caches. Two more fixes were added: the snapshot's `CodeSpotFinder` now shares the snapshot's `CodeIndex` (new constructor on `CodeSpotFinder`) instead of building a second one, and `OwnerCode`'s children per grouping are kept in a `ConcurrentDictionary`.
  - **Measured (Release, MiRead):** call targets 27–35 ms (was 12.8 s); Core component map 400–480 ms cold after a change, 52–90 ms warm; the plan-change test 377–434 ms. All under their targets (0.5 s and 1 s).
  - **Not done (left for later):** the rest of the cold cost is working out plan statuses for every link the first time (about 1 s across all 33,685 links, less for one component). It comes from linear code node lookups in `SoftwareSystem.CodeNodeOf`. Not needed to meet the target.

### Desktop: only the shown level reloads, in the background (D2)

- [x] T032 [A2] Make the reload async, with no behavior change under the inline runner:
  - in `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`, change `protected abstract void Reload(ItemIdChange?)` to `protected abstract Task ReloadAsync(IReadOnlyList<ItemIdChange> idChanges)`;
  - `ComponentLevelViewModel.cs` and `CodeLevelViewModel.cs` build their `CodeMapRequest` on the UI thread and call `await Activity.RunInBackground(() => OpenSystem.CodeMapFor(request))`;
  - `SystemLevelViewModel.cs` and `WorldLevelViewModel.cs` stay synchronous inside;
  - every reload goes through `Activity.Run`.

  Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - Done. A shared `PreviousKeyOf(idChanges, kind, componentId, id)` on `MapLevelViewModel` replaces the three per-level copies. It follows a chain of ID changes back to the first key. All 414 desktop tests pass.
- [x] T033 [P] [A2] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/ComponentLevelViewModelTests.cs`:
  - `Changed_WhileHidden_DoesNotAskForTheCodeMap` (counts `FakeOpenSystem` code map requests)
  - `IsShown_AfterAChangeWhileHidden_ShowsTheChange`
  - `IsShown_AfterAnIdChangeWhileHidden_KeepsTheBoxsSpot` (the `PreviousKey` is kept)

  Fail today: every `Changed` reloads, and there is no `IsShown`.
- [x] T034 [P] [A2] RED (unit): `Close_ThenChanged_DoesNotReload` in `MapLevelViewModelTests.cs`, and `Changed_WhileHidden_StillEndsLinking`. The first fails today: there is no `Close()`. The second is a **guard test** for "any change ends linking".
  - **Changed:** `Changed_WhileHidden_StillEndsLinking` went in `CodeLevelViewModelTests.cs`, next to the linking helper it needs. It passes (guard). `Close_ThenChanged_DoesNotReload` failed to build (no `Close()`), as expected.
- [x] T035 [P] [A2] RED (unit): `Reload_OlderResultArrivingLast_IsDropped` in `CodeLevelViewModelTests.cs`, using `HeldBackgroundRunner`. It starts two reloads, finishes the second, then the first, and expects the second's boxes. Fails today: no reload counter, and results are applied in arrival order.
  - Failed to build until `IsShown` existed (same test file). Passes after T036.
- [x] T036 [A2] GREEN in `MapLevelViewModel.cs`:
  - `IsShown` (default true): setting it true reloads if out of date;
  - `OnOpenSystemChanged`: ends linking, then reloads if shown, or else sets `isOutOfDate` and keeps `args.IdChange` in `pendingIdChanges`;
  - `Close()`: unsubscribes from `Changed`;
  - `reloadNumber`: each reload takes the next number and applies its result only if it's still the latest;
  - `ReloadAsync` gets `pendingIdChanges` and clears them.

  In `ComponentLevelViewModel.cs` and `SystemLevelViewModel.cs`, read the earlier ID changes in `PreviousKeyOf`.
  - **Changed:** `NextReloadNumber()` and `IsLatestReload(number)` are protected on `MapLevelViewModel`. The component and code levels take a number before their background read and drop the result if a newer reload started. The world and system levels have no background read, so they skip the number.
- [x] T037 [A2] REFACTOR: tidy `MapLevelViewModel.cs` (one private `RequestReload()`), and keep functions short. Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - No more cleanup needed: `RequestReload()` is the single place a reload starts. 420 desktop tests pass.
- [x] T038 [A2] RED (headless UI): `ChangeOnAClassLevel_ThenBackToTheComponent_ShowsTheChange` in `tests/Apps/VizArchitect.App.Desktop.UiTests/PlanTests.cs`. With a plan open, it scopes into a component, then a class, adds a member through the palette, goes back to the component through the breadcrumbs, and sees the new member's roll-up there. It fails until T036 and T041 are both in place, since a hidden level must reload when shown. If it passes after T036 alone, mark it a **guard test**.
  - **Changed:** it went in `PlanPaletteTests.cs`, next to the palette helpers it uses. It passed after T036 alone, so it is a **guard test**. Every level still follows every change until T041 hides the levels that are off screen; the test guards that the hidden level catches up.

**Checkpoint:** A2 works with A1. A change costs one level's reload.

---

## Phase 5: A3 — Scope into or expand a box, or go back to a level (breakdown 2, 2.1)

**Goal:** the system map shows and hides levels, so a level reloads on first show or when it's out
of date, and closed levels stop listening.

**Tested on its own by:** the `SystemMapViewModel` unit tests T039 and T040.

- [x] T039 [P] [A3] RED (unit): in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs`:
  - `OpenCode_HidesThePreviousLevel` (`IsShown` false)
  - `OpenComponent_AgainAfterAChange_ReloadsIt`
  - `OpenCode_ScopeGone_ClosesTheLevel` (it no longer reloads on `Changed`)
  - `GroupingChange_ClosesNodeLevels`

  Fail today: there is no `IsShown` or `Close()`.
  - All four failed as expected: the old level stayed shown, the component reloaded while hidden, and closed levels kept reloading.
- [x] T040 [P] [A3] RED (unit): `Expand_ReloadsInTheBackground_AndShowsTheExpandedBox` in `CodeLevelViewModelTests.cs`, using `HeldBackgroundRunner`. The boxes change only after `FinishWork()`. Fails today: expand reloads synchronously.
  - **Changed:** it passed when written, so it is a **guard test**. T032 already sends every reload, expand included, through the background runner.
- [x] T041 [A3] GREEN in `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`:
  - the `Level` setter sets the old level's `IsShown = false` and the new one's `IsShown = true`;
  - new levels are built hidden, then shown through the setter;
  - `CloseCodeLevel` and `FollowGroupingChange` call `Close()`;
  - closing the system closes every kept level.

  In `CodeLevelViewModel.cs`, expand and collapse request a reload through `Activity.Run`.
  - **Changed:** `OnLevelChanging` now uses the old level. The earlier one-argument version took the *new* level, so an old level never lost its selection handler; this fixes that too. Levels are still built shown: each one is shown right away, except the world level, which is hidden after it's built. `Refresh()` and `ComponentLevelViewModel.FollowIdChange` go through a new protected `ReloadWhenShown()`, so a hidden level only marks itself out of date. Removed component levels are closed too. `SystemMapViewModel.Close()` is new, and `MainWindowViewModel` calls it before closing a system.
- [x] T042 [A3] REFACTOR: one private `CloseLevel(level)` in `SystemMapViewModel.cs`. Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`, then `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~DrillDownTests|FullyQualifiedName~ExpandTests|FullyQualifiedName~BreadcrumbTests|FullyQualifiedName~MapNavigationTests"`, then T038.
  - `CloseCodeLevelQuietly(codeLevel)` is the one place a code level is dropped. 425 desktop tests and all 158 UI tests pass (T038 included).

**Checkpoint:** A1 to A3 together meet the time targets. The bar is still to come.

---

## Phase 6: A4 — The loading bar while a map action runs (breakdown 3, 3.1, 3.2)

**Goal:** a thin bar across the top of the map after 250 ms. While an action runs, only pan and
zoom work.

**Tested on its own by:** the unit tests T043 and T044, and the headless UI test T047.

- [x] T043 [P] [A4] RED (unit): `Commands_WhileBusy_CannotExecute` in `SystemMapViewModelTests.cs` (Edit system, Refresh all code), and `RemoveAndOpen_WhileBusy_CannotExecute` in `MapLevelViewModelTests.cs`. Both use `HeldBackgroundRunner`. Fail today: `CanExecute` ignores `Activity.IsBusy`.
  - Failed to build (no `IsBusy` on the level, same test file), as expected. The system map test opens a component with `HeldBackgroundRunner` to make the map busy. The level test uses `OpenSelectedComponentCommand` for "open", since the double-click `OpenBoxCommand` has no `CanExecute`; the canvas blocks the double-click instead (T048).
- [x] T044 [P] [A4] RED (unit): `IsBusy_FollowsTheActivity` in `MapLevelViewModelTests.cs`. Fails today: there is no `MapLevelViewModel.IsBusy`.
  - Failed to build: there was no `IsBusy`.
- [x] T045 [A4] GREEN:
  - `MapLevelViewModel.IsBusy` mirrors `Activity.IsBusy` and raises `PropertyChanged`, and the level's and `SystemMapViewModel`'s `CanExecute` checks include `!Activity.IsBusy`, re-evaluated when it changes;
  - in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas*.cs`, pointer handlers ignore everything but pan and zoom while `Level.IsBusy`;
  - the palette doesn't take drops while busy (`PaletteViewModel`, or its drop handler);
  - in `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`, add `x:Name="LoadingBar"`: a thin indeterminate `ProgressBar` (about 3 px) docked across the top of the map panel, `IsVisible="{Binding Activity.IsBarShown}"`, which doesn't block the canvas.
  - Done. `CanEdit()` on the level and on `SystemMapViewModel` now includes "not busy", which covers every edit command. Hide, expand, collapse and "open selected" check it too. When `IsBusy` changes, the level re-checks its commands through `NotifySelectionChanged()`, and the system map re-checks its own. The palette drop has a `CanTakeDrop` check, and the canvas shows "no drop" while busy. `SystemMapView.LoadingBarName` is the bar's name. `Close()` also stops listening to the activity.
- [x] T046 [A4] REFACTOR: tidy the busy checks into one private `CanAct()` per view model, if they repeat. Run `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests`.
  - No `CanAct()` needed: each check is a single `!IsBusy` added to an existing condition. `HasSelectedBox` was renamed `CanActOnSelectedBox` in the system and component levels, since it now checks more than the selection. 428 desktop tests pass.
- [x] T047 [A4] RED (headless UI): `SlowMapAction_ShowsTheLoadingBarAfterTheDelay_AndHidesItWhenDone` in `tests/Apps/VizArchitect.App.Desktop.UiTests/LoadingBarTests.cs` (new). It builds the window with `HeldBackgroundRunner`, scopes into a component, and checks:
  - `LoadingBar` is hidden before `EndDelays()`;
  - it shows after `EndDelays()`;
  - it's hidden after `FinishWork()`.

  Fails until T045's bar exists. Run it after T045, and expect it to pass.
  - Passes after T045, as planned.
- [x] T048 [A4] RED (headless UI): `WhileBusy_PanStillWorks_AndAClickOnABoxDoesNothing` in `LoadingBarTests.cs`. Fails until T045's canvas check exists.
  - Passes after T045. Checked it's a real test: with the canvas busy check switched off, it fails. The busy stretch is started with `Map.Activity.RunInBackground`, so the system level's boxes stay on screen to click. All 160 UI tests pass.

**Checkpoint:** every action of the request is done.

---

## Phase 7: Polish

- [x] T049 Run `/mich-docs-init-test-suite` with the description in `specs/bugs/001-map-freezes-on-actions/architecture/doc-changes.md` (performance tests, Release only).
  - Done: `docs/architecture/test-suites/performance-tests/` (README, description, architecture, code style, usage), listed in the suites README. **Changed:** the run command is `-c Release -- xUnit.Explicit=only`, since the tests are explicit. When to use, from the user: add a performance test whenever an operation you add or change could noticeably affect performance on large systems.
- [x] T050 [P] Apply the doc edits in `architecture/doc-changes.md`:
  - `docs/architecture/services.md`
  - `docs/architecture/components/vizarchitect-app-desktop/conventions.md`
  - `docs/architecture/components/vizarchitect-app-desktop/components.md`
  - `docs/architecture/modules/VizArchitect.Core.Api.md`
  - `docs/architecture/modules/VizArchitect.Core.md`
  - Applied, with these updates to the plan: the explicit-test run command; `IBackgroundRunner`, `HeldBackgroundRunner` and `InlineBackgroundRunner` named in the desktop docs; `CodeSpotFinder` sharing the snapshot's `CodeIndex`; `CodeMapBuilder` remembering shown boxes; a pointer from the Core module doc's testing notes to the new suite; and the busy canvas also refusing palette drops.
- [x] T051 [P] Check the user-facing text rule: the bar has no text, so nothing goes in `MapText`. If an automation name is added, it's a documented `const` in `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`.
  - Nothing in `MapText`: the bar has no text. Its control name is the documented `SystemMapView.LoadingBarName` const, like the view's other control names.
- [x] T052 Run the full suite, `dotnet test VizArchitect.sln`, then `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter Category=Performance`. Record the Release timings next to the targets in the final report.
  - **Changed:** the timing command is `-c Release -- xUnit.Explicit=only`. Full suite: 1,462 passed (Core 639, Core integration 82, adapter integration 25, desktop 428, UI 160, CLI 128). Timing suite: 3 passed in Release. Measured during T030 (Release, MiRead): call targets 27–35 ms (target 500 ms, was 12.8 s); Core component map 400–480 ms cold after a change, 52–90 ms warm (target 1 s); plan change plus map 377–434 ms (target 1 s).
- [x] T053 [A3/A4] Tests for two behaviors added along the way (found while re-running the completion checks), in `tests/Apps/VizArchitect.App.Desktop.Tests/ViewModels/SystemMapViewModelTests.cs` (unit):
  - `Close_ThenChanged_NoKeptLevelReloads`, for `SystemMapViewModel.Close()` (T041);
  - `DropFromPalette_WhileBusy_CannotExecute`, for `CanTakeDrop` (T045).
  - Written after the code, not before, so they weren't seen failing first. Both pass; 430 desktop tests pass.

---

## Dependencies

```mermaid
flowchart LR
  S[Setup T001-T003] --> F[Foundational T004-T015]
  F --> A1[A1 Start a call]
  F --> A2[A2 Change under a plan]
  A2 --> A3[A3 Scope in / expand]
  A2 --> A4[A4 Loading bar]
  A3 --> A4
  A1 --> P[Polish]
  A4 --> P
```

- **A1** needs only Foundational. It can run alongside A2.
- **A3** needs A2's async reload and `IsShown`.
- **A4** needs the busy state of A1 to A3 to be meaningful. Its own tasks only need Foundational.
- T038 (UI test for A2) only goes green after T041 (A3).

## Parallel examples

- **Foundational:** T004 (Core), T009 (runner) and T010 (fakes) touch different files.
- **A1:** T016, T017, T018, T019, T022 and T023 are all test files, written together. Then T020 (Core) and T024 (desktop) can be done in parallel.
- **A2:** T027, T028 and T029 (Core tests) alongside T033, T034 and T035 (desktop tests). Then T030 (Core) alongside T036 (desktop).
- **A3:** T039 and T040 together.
- **A4:** T043 and T044 together. Then T047 and T048 after T045.

## Implementation strategy

1. **Smallest useful increment:** Setup, then T004 to T008 (thread-safe reads), then A1's Core part (T016 to T021). That alone takes the call start from about 12 s to well under 0.5 s in Release, the part the reporter called unacceptable.
2. Then Foundational's desktop part and A1's desktop part: the click returns at once.
3. Then A2 and A3: changes and scope-ins reload only the level shown, in the background.
4. Then A4: the bar, and other actions waiting.
5. Polish: docs and the full and performance suites.

## Completion checks

Re-run at the end of `/mich-implement`, against the task list as it now stands.

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking:**
- C2: added `IBackgroundRunner` and `TaskBackgroundRunner` (T009) to the design's class diagram
  and doc changes. They're how `MapActivity` runs work and waits, so tests can control both.
- C2: `SoftwareSystem.Snapshot()` (T004, T005), which `ReadSnapshot` needs because `Copy()` leaves
  out plans.
- C4: the Core speed-ups change no behavior. Each is guarded by guard tests (T018, T019, T028,
  T029) and timed by performance tests (T016, T027). The extra speed-up added in T030
  (`CodeSpotFinder` sharing the snapshot's `CodeIndex`) is guarded by the `OpenSystemApi` and
  `CodeSpotFinder` tests and timed by T027.
- C4: two behaviors added during T041 and T045 (`SystemMapViewModel.Close()`, refusing palette
  drops while busy) had no test. T053 adds them, written after the code.
- C5: A4 changes what the map shows, so it got headless UI tests (T047, T048). A2's
  "back to a level after a change" got one too (T038). A1 shows nothing new, so its UI tests are
  re-run (T026). The new Performance Tests suite's When to use (an operation that could noticeably
  affect performance on large systems) is met by T016 and T027.
