# Tasks: a package taken out of a group has nothing more to do with it (bug 002)

Design: [request.md](request.md), [root-cause.md](root-cause.md),
[architecture/](architecture/system-architecture.md) (no decisions).

**Test commands**

| What | Command |
|---|---|
| Focused (one class or test) | `dotnet test tests/Core/VizArchitect.Core.Tests --filter "FullyQualifiedName~<Class>.<Test>"` |
| Core unit tests | `dotnet test tests/Core/VizArchitect.Core.Tests` |
| Performance (Release, on demand) | `dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only` |
| Full suite | `dotnet test VizArchitect.sln` |

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Suites, from each suite's When to use**

| Suite | Needed? | Why |
|---|---|---|
| unit | yes | The change is logic in single Core classes (`PlannedSystem`, `PlanChangeTree`), reached through `OpenSystemApi`. |
| headless UI | no | No menu item, dialog or desktop code changes. The UI tests run against a fake system, so they can't see the Core fix; the desktop's revert call is already covered by `PlanChangesTests.RevertChange_FromABoxMenu_RevertsIt`. |
| integration | no | No storage or settings code changes; the plan file format is unchanged. |
| performance | no | The final fix only removes work (two lookups per membership change). The existing suite runs in Polish to confirm. |

All test paths below are under `tests/Core/VizArchitect.Core.Tests/`. Every test uses the same actual
state: group `logging` ("Logging") holding Serilog and Dapper, NLog in no group, a plan open.

## Phase 1: Setup

None.

## Phase 2: Foundational

`PlannedSystem.GroupLeftBy`, which both actions use.

- [x] T001 [P] RED (unit): `PlannedSystemTests.GroupLeftBy_APackageTakenOutOfARenamedGroup_GivesTheGroupsShownPlace` in `Planning/PlannedSystemTests.cs`: the plan takes Dapper out and changes the group's ID to `log`; expects `PlanItemRef.ForPackageGroup(log)` for Dapper's membership place. Fails: the method doesn't exist (doesn't compile).
- [x] T002 [P] RED (unit): `PlannedSystemTests.GroupLeftBy_APackageStillInItsGroup_GivesNull` in the same file: the plan moves NLog into `logging`; expects null for NLog (in no actual group) and for a Serilog membership kept in `logging`. Fails: the method doesn't exist.
- [x] T003 GREEN: Add `public PlanItemRef? GroupLeftBy(PlanItemRef shownPlace)` to `src/Core/VizArchitect.Core/Planning/PlannedSystem.cs` with an XML doc. For a `PackageGroupMember` place: `left = actual.GroupOfPackage(name)`; return `ShownPlaceOf(PlanItemRef.ForPackageGroup(left.Id))` when `left` exists, `Shown` has a group with that shown ID, and `Shown.GroupOfPackage(name)` isn't that group; otherwise null.
- [x] T004 REFACTOR: Tidy `GroupLeftBy` (small private helpers if it reads better), then re-run Core unit tests.

## Phase 3: A1 — Revert a package group's change (request action 1)

**Goal:** Revert Change on a group takes back its own change and the changes of packages taken out
of it. **Test on its own:** the `OpenSystemApiPlanTests` below through `RevertPlanItem`.

- [x] T005 [P] [A1] RED (unit): `OpenSystemApiPlanTests.RevertPlanItem_AGroupThatOnlyLostAPackage_PutsThePackageBack` in `ApiAdapters/OpenSystemApiPlanTests.cs`: take Dapper out of `logging`, revert `ForPackageGroup(logging)`; expect no plan entries and `logging` holding Serilog and Dapper. Fails today: throws "The plan doesn't change this item or anything inside it."
- [x] T006 [P] [A1] RED (unit): `OpenSystemApiPlanTests.RevertPlanItem_ARenamedGroupThatLostAPackage_LeavesNoEntries` in the same file: take Dapper out, change the ID to `log`, revert `ForPackageGroup(log)`; expect no plan entries and `logging` holding Serilog and Dapper. Fails today: Dapper's membership entry stays.
- [x] T007 [P] [A1] RED (unit): `PlannedSystemTests.EntriesInside_AGroup_IncludesPackagesThatLeftIt` in `Planning/PlannedSystemTests.cs`: take Dapper out and change the name; expect `EntriesInside(ForPackageGroup(logging))` to hold both the group entry and Dapper's membership entry. Fails today: only the group entry.
- [x] T008 [A1] GREEN: In `PlannedSystem.EntriesInside` (`src/Core/VizArchitect.Core/Planning/PlannedSystem.cs`), also keep a pair when `GroupLeftBy(pair.Place) == shownPlace`. `RevertPlanItemChange` needs no change.
- [x] T009 [A1] REFACTOR: Keep the `Where` readable (a private `IsUnder(place, shownPlace)` if needed); re-run Core unit tests.

## Phase 4: A2 — See a group's changes (request action 2)

**Goal:** the change list lists a package taken out under the group it left, and that group is
"modified", even after the plan changes the group's ID. **Test on its own:** `PlanChangeTreeTests`
and `PlannedSystemTests` below.

- [x] T010 [P] [A2] RED (unit): `PlannedSystemTests.StatusOf_ARenamedGroupThatLostAPackage_IsModifiedAndRenamed` in `Planning/PlannedSystemTests.cs`: take Dapper out, change the ID to `log`; expect `StatusOf(ForPackageGroup(log))` to hold Modified and Renamed. Fails today: only Renamed (the group is marked by its actual ID).
- [x] T011 [P] [A2] RED (unit): `PlanChangeTreeTests.Build_APackageTakenOutOfARenamedGroup_IsListedUnderTheGroup` in `Planning/PlanChangeTreeTests.cs`: same plan; expect Dapper's node as a child of the group's node. Fails today: Dapper is listed beside the group.
- [x] T012 [A2] GREEN: In `PlannedSystem.FindPlacesHoldingChanges`, add `GroupLeftBy(changedPlace)` (when not null) instead of `PlanItemRef.ForPackageGroup(left.Id)`. In `PlanChangeTree` (`src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs`), pass the `PlannedSystem` to `TreeParentOf` and use `planned.GroupLeftBy(place)` for a membership whose package is in no group in `Shown`, dropping its own actual-ID comparison.
- [x] T013 [A2] REFACTOR: Remove what's now unused in `PlanChangeTree` (the `actual` parameter of `TreeParentOf`, if nothing else needs it); re-run Core unit tests.

## Phase 5: A3 — Reverting an ID change leaves no package naming the new ID (request action 3)

**Goal:** keep today's correct behavior. **Test on its own:** the guard test below.

- [x] T014 [A3] RED (unit, **guard test**): `OpenSystemApiPlanTests.RevertPlanItem_ARenamedGroupWithAPackageMovedIn_LeavesNoEntryNamingTheNewId` in `ApiAdapters/OpenSystemApiPlanTests.cs`: move NLog into `logging`, change the ID to `log`, revert `ForPackageGroup(log)`; expect no plan entries and `logging` holding Serilog and Dapper. Passes already.

## Phase 6: Polish

- [x] T015 [P] Apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md` (the Planning paragraph's membership sentence).
- [x] T016 Run `dotnet test VizArchitect.sln` and the performance suite in Release; all must pass.

## Phase 7: Rework from feedback (2026-12-03)

The user's rule: once a package is out of a group, nothing done to that group may affect it. Phases
2–4 built the opposite (reverting a group took back packages taken out of it), so this phase undoes
that and also removes request 014's link from a package to the group it left. T001–T013 stay
checked as history; their tests are replaced or deleted below. T014 (guard) still holds.

- [x] T017 [P] [A2] RED (unit): Replace `PlanChangeTreeTests.Build_APackageTakenOutOfARenamedGroup_IsListedUnderTheGroup` with `Build_APackageTakenOutOfAGroup_IsListedUnderTheSystem` in `tests/Core/VizArchitect.Core.Tests/Planning/PlanChangeTreeTests.cs` (Dapper leaves `logging`, the group's name changes; expect the system's children to be the group, with no children, and Dapper). In `Tree_ListsMembershipChangesUnderTheirGroup`, change the leave case to expect Serilog directly under the system. Fails today: Dapper and Serilog are listed under the group they left.
- [x] T018 [P] [A2] RED (unit): Replace `PlannedSystemTests.StatusOf_ARenamedGroupThatLostAPackage_IsModifiedAndRenamed` with `StatusOf_AGroupThatOnlyLostAPackage_IsUnchanged` in `tests/Core/VizArchitect.Core.Tests/Planning/PlannedSystemTests.cs` (Dapper leaves `logging`; expect `StatusOf(logging)` to be Unchanged). Fails today: Modified.
- [x] T019 [P] [A1] RED (unit): Replace `PlannedSystemTests.EntriesInside_AGroup_IncludesPackagesThatLeftIt` with `EntriesInside_AGroup_LeavesOutPackagesThatLeftIt` in the same file (Dapper leaves, the group's name changes; expect only the group's entry). Fails today: Dapper's entry is included.
- [x] T020 [P] [A1] RED (unit): Replace `OpenSystemApiPlanTests.RevertPlanItem_ARenamedGroupThatLostAPackage_LeavesNoEntries` with `RevertPlanItem_ARenamedGroupThatLostAPackage_LeavesThePackageOut` in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs` (Dapper leaves, ID changes to `log`, revert the group; expect only Dapper's entry left and `logging` holding Serilog only). Delete `RevertPlanItem_AGroupThatOnlyLostAPackage_PutsThePackageBack` (that group now has no change to revert; T018 covers it). Fails today: Dapper's entry is reverted too.
- [x] T021 GREEN: In `src/Core/VizArchitect.Core/Planning/PlannedSystem.cs`, delete `GroupLeftBy` and `IsUnder`, put `EntriesInside`'s filter back to `shownPlace.Kind == ItemKind.System || pair.Place == shownPlace || pair.Place.IsInside(shownPlace, Shown)`, and drop the "group it leaves" block from `FindPlacesHoldingChanges`. In `src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs`, make `TreeParentOf(place, shown)` with no membership special case. Delete the `GroupLeftBy_*` tests.
- [x] T022 REFACTOR: Remove anything now unused (test constants, helpers, usings, `TreeParentOf`'s planned/actual parameter); re-run Core unit tests.
- [x] T023 [P] Docs: apply [architecture/doc-changes.md](architecture/doc-changes.md) to `docs/architecture/modules/VizArchitect.Core.md` (replacing T015's sentence), and the two redefines in [request.md](request.md) "Domain changes" to `docs/domain/map/package-group.md` and `docs/domain/planning/plan-change.md`.
- [x] T024 Run `dotnet test VizArchitect.sln` and the performance suite in Release; all must pass.

## Dependencies

```text
Foundational (T001–T004) ──► A1 (T005–T009) ──► A3 (T014)
                         └─► A2 (T010–T013)
                                        all ──► Polish (T015–T016)
```

A1 and A2 both need `GroupLeftBy` and touch different methods; they can run in either order. A3 is
a guard and only needs to come after A1 so it checks the final revert.

## Parallel examples

- Foundational: T001 and T002 (same file, independent tests; write together).
- A1: T005, T006 and T007 (two files).
- A2: T010 and T011 (two files).
- Polish: T015 while T016 runs.

## Implementation strategy

1. **First increment:** Foundational + A1. That fixes what the planner hits: reverting a group takes
   back packages taken out of it, and the "nothing to revert" error goes away.
2. Then A2, so the change list and status match what revert does after an ID change.
3. Then the A3 guard and Polish.

## Report

- **Total:** 24 tasks. Foundational 4, A1 5, A2 4, A3 1, Polish 2, Rework 8.
- **Rework:** Phases 2–4 were built to the first request; the user's feedback reversed the rule, so
  Phase 7 replaced their tests and removed `GroupLeftBy`. `CodeMapBuilderPlanTests.Build_UnderAPlan_GivesTheGroupBoxItsPlanStatus`
  (from request 014) was changed in T021: it used a package leaving the group to make the group
  "modified", which the new rule forbids, so it now uses a change to the group's description.
- **Suites with missing When to use:** none.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking:** C5: considered a headless UI test for the revert; left it out with the
reason in the suites table (no desktop change, and the UI suite's fake system can't see the fix).
C2: `RevertPlanItemChange` and `ShownPlaces` appear in the class diagram but don't change; they're
covered through T005–T008 and T003.

**Fixed while checking (implementation run):** Added Phase 7 (T017–T024) from the user's feedback
of 2026-12-03, each traced to the reworked request and design, RED before GREEN with a REFACTOR
after. C2: `GroupLeftBy` is now removed in the design and has its removal task (T021). Re-ran C1–C5
against the finished list: all pass.
