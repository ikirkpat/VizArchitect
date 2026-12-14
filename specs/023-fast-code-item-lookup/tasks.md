# Tasks: Fast code item lookup by key

**Spec:** [request.md](request.md), [architecture/](architecture/system-architecture.md)

| Run | Command |
|---|---|
| Focused (Core unit) | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Timing (Release) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` (the performance tests are explicit, so they're skipped) |

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Phase 1: Setup (baseline timings)

- [x] T001 Baseline (performance, guard): run the timing suite in Release (`MIREAD_SOURCE` set to MiRead's source) and record today's numbers, to compare after the change. The existing `MapActionTimingTests` already cover the slow paths, so they're the before/after measure.
  - *Changed:* a new `PlanChange_ThenTheWholeSystemsCodeMap_TakesASecondAtMost` was tried first and dropped: the system-level map took 33 ms, since it doesn't work out code link statuses, so it doesn't measure this change.
  - *Baseline (Release, two runs, ms):* Core component map, cold: 310 / 342. Plan change, then the component map: 307 / 298. Remove 20 build units: 325 / 316. Component map with diff marks: 150 / 155. Call targets: 30 / 26. Twenty package groups, component level: 53 / 51. Flow edit, then the flow: 19 / 12. All 17 timing tests pass with their real targets and `MIREAD_SOURCE` set.
  - *Probe:* a throwaway key lookup in `CodeNodeOf` (not kept) brought the cold component map to 131 / 147, the plan change to 202 / 167 and the removal to 160 / 156. The diff-marks map rose to 337 / 300, so it needs watching once the real design is in.

## Phase 2: Foundational (find a code item by key inside its owner, D2)

- [x] T002 [P] RED (unit): in a new `tests/Core/VizArchitect.Core.Tests/Systems/BuildUnitCodeTests.cs`: `NodeOf_AKeyItHolds_ReturnsThatNode`, `NodeOf_AKeyItDoesNotHold_ReturnsNull`, `NodeOf_TwoNodesWithTheSameKey_ReturnsTheFirst`. And the same three in a new `tests/Core/VizArchitect.Core.Tests/Systems/ExternalPackageTests.cs`. Fails today: `NodeOf` doesn't exist (build error).
- [x] T003 GREEN: add `src/Core/VizArchitect.Core/Systems/CodeNodeLookup.cs` (internal static, `FirstByKey(nodes)`: a dictionary by key, first node wins). In `BuildUnitCode.cs` and `ExternalPackage.cs`, add a thread-safe `Lazy` of it, made from `Nodes`, and `NodeOf(CodeKey)`. Run the T002 tests.
- [x] T004 REFACTOR: tidy `CodeNodeLookup.cs`, `BuildUnitCode.cs`, `ExternalPackage.cs`. Run `dotnet test tests/Core/VizArchitect.Core.Tests`.
  - No cleanup needed: three small members, one shared rule. Core unit suite: 1,022 passed.

## Phase 3: Foundational (find the owner directly, D1)

- [x] T005 [A8] RED (unit, **guard tests**): in a new `tests/Core/VizArchitect.Core.Tests/Systems/SoftwareSystemCodeLookupTests.cs`, each test looks a code item up once *before* the write, so a remembered lookup would go stale: `CodeNodeOf_AfterSetBuildUnitCode_FindsTheNewContents`, `CodeNodeOf_AfterAPlannedNodeIsAdded_FindsIt`, `CodeNodeOf_AfterTheBuildUnitMoves_FindsItOnlyUnderItsNewComponent`, `CodeNodeOf_AfterTheComponentIsRemoved_ReturnsNull`, `CodeNodeOf_AfterSetExternalPackages_FindsTheNewPackagesNode`, `CodeNodeOf_AfterAPackageIsRenamed_FindsItOnlyUnderItsNewKey`, `CodeNodeOf_OnACopy_StillFindsItAfterTheOriginalChanges`, `CodeNodesOf_ForAComponent_IsEmpty`. They pass today and keep "lookups see the new contents" (action 8) while the lookup changes.
- [x] T006 GREEN: add `src/Core/VizArchitect.Core/Systems/OwnerCodeLookup.cs` (internal sealed: build unit code by `CodeOwner` and packages by key, first wins; `NodesOf`, `NodeOf`). In `SoftwareSystem.cs`, add an `ownerCode` `Lazy` and the private helpers `PutComponent`, `AppendComponent`, `RemoveComponentAt` and `NewOwnerCode`. In `SoftwareSystem.Code.cs`, add `PutPackage`, `AppendPackage` and `ReplacePackages`, and make `CodeNodeOf` and `CodeNodesOf` read `ownerCode`. Route all 22 writes to `components` and `externalPackages` (in `SoftwareSystem.cs`, `.Code.cs`, `.Planning.cs`, `.CodeMoves.cs`, `.Plans.cs` `Copy`) through the helpers. Run the T005 tests, then the Core unit suite.
- [x] T007 REFACTOR: tidy the routed writes (a blank line after the multi-line `new Component(…)` and around the loop in `Copy`; clear names for the two writes in `MoveBuildUnit`). Check nothing else writes to the two lists. Run `dotnet test tests/Core/VizArchitect.Core.Tests`.

## Phase 4: Behavior to preserve (actions 1–8)

The refactor changes no behavior, so each action's phase re-runs the existing tests that cover it (no RED task, per `mich-tasks` step 2). Each runs on its own with `dotnet test tests/Core/VizArchitect.Core.Tests --filter <classes>`.

- [x] T008 [P] [A1] Plan status tags on code boxes and links, and what a code item sits inside: run `PlannedSystemTests`, `PlanItemRefTests`, `CodeMapBuilderPlanTests`, `DiffFocusTests`. 51 passed.
- [x] T009 [P] [A2] The plan's change list names and labels code items: run `PlanChangeTreeTests`, `OpenSystemApiPlanTests`. 59 passed.
- [x] T010 [P] [A3] Planned changes kept or flagged against the actual code: run `OverlayMergeTests`, `PlanEditorTests`. 47 passed.
- [x] T011 [P] [A4] Moving a code item ("There's no code item with the key …"): run `SoftwareSystemCodeMoveTests`, `CodeMoveLinksTests`, `OpenSystemApiCodeMoveTests`. 48 passed.
- [x] T012 [P] [A5] A member's method flow: run `SoftwareSystemFlowTests`, `FlowStepTests`. 9 passed.
- [x] T013 [P] [A6] Starting a link, a planned link or a comment checks the code item exists: run `SoftwareSystemPlannedCodeTests`, `OpenSystemApiNotesTests`, `OpenSystemApiTests`. 96 passed.
- [x] T014 [P] [A7] The first code item with a key wins: run `BuildUnitCodeTests`, `ExternalPackageTests` (T002). 6 passed.
- [x] T015 [P] [A8] Lookups see the new contents after each write, also from background threads: run `SoftwareSystemCodeLookupTests` (T005), `SoftwareSystemCopyTests`, `OpenSystemApiThreadingTests`. 16 passed.

## Phase 5: Polish

- [x] T016 (performance) Run the timing suite in Release with `MIREAD_SOURCE` set, with the real targets, and record the after numbers next to the T001 baseline (same method: a local, uncommitted run with the targets at zero, to print every time).
  - All 17 timing tests pass in Release with their real targets.
  - *After (Release, two runs, ms; T001 baseline in brackets):* Core component map, cold: 112 / 112 [310 / 342]. Plan change, then the component map: 164 / 158 [307 / 298]. Remove 20 build units: 133 / 130 [325 / 316]. Call targets: 26 / 26 [30 / 26]. Twenty package groups, component level: 51 / 50 [53 / 51]. Flow edit, then the flow: 14 / 14 [19 / 12]. Component map with diff marks: 296 / 292 [150 / 155].
  - *Changed (the diff-marks number):* that test times a warm map plus a Diffs Only map right after one cold map. A throwaway probe (not kept) showed the warm map at 70–200 ms after the change against a steady 70 ms before, with the same garbage collection counts, and no lookup rebuilt during a warm map. With tiered JIT off (`DOTNET_TieredCompilation=0`), warm maps take the same time before and after (about 58 ms), and the first map after a plan change drops from about 540 ms to about 215 ms. So the rise is the runtime not having fully optimized the hot code yet, because the cold map is now so much shorter. It isn't extra work, and the test stays well under its 1 s target.
- [x] T017 Run the full suite, `dotnet test VizArchitect.sln`, and fix anything that fails.
  - 2,501 passed, none failed: Core 1,030, Core integration 134, CLI 238, desktop 781, desktop integration 2, UI 269, C# adapter integration 47.
- [x] T018 Docs: apply `architecture/doc-changes.md` to `docs/architecture/modules/VizArchitect.Core.md` (Project layout → `Systems/`), using the names as built: `OwnerCodeLookup`, and the helpers `PutComponent`, `AppendComponent`, `RemoveComponentAt`, `PutPackage`, `AppendPackage`, `ReplacePackages`. No domain doc changes (the request has none).
  - *Changed:* the design named the helpers `SetComponent…` / `SetPackage…` and the lookup `OwnerCode`. They were built as `PutComponent`, `AppendComponent`, `RemoveComponentAt`, `PutPackage`, `AppendPackage`, `ReplacePackages` and `OwnerCodeLookup`, and the doc uses the built names.

---

## Dependencies

```mermaid
flowchart LR
  S[Setup T001] --> F1[Foundational: key lookup T002-T004]
  F1 --> F2[Foundational: owner lookup T005-T007]
  F2 --> A[Actions 1-8 T008-T015]
  A --> P[Polish T016-T018]
```

T008–T015 can run in parallel: each re-runs its own test classes.

## Completion checks

- [x] C1 every action with a flow chart has a phase. (Actions 1–8 share Phase 4, one task each, since the refactor changes no behavior.)
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task. (`CodeNodeLookup`, `BuildUnitCode`, `ExternalPackage`: T003. `OwnerCodeLookup`, `SoftwareSystem` and its helpers: T006. D1 A: T006. D2 A: T003. No tables or endpoints.)
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first. (No behavior changes. The new code has RED tasks: T002, and T005 as guard tests. Each GREEN has a REFACTOR: T004, T007.)
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite. (Unit: T002, T005. Performance: T001 baseline and T016 after, using the existing timing tests as guards. Integration, headless UI and release don't apply: no file reads or writes, nothing new on screen, no dependency changes.)

Fixed while checking: none.
