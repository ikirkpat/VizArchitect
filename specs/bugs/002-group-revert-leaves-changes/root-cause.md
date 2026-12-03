- **Verdict**: valid
- **Severity**: low — plan bookkeeping only: nothing in the actual state or on disk is lost, and the
  planner can revert the package's own change by itself. It's confusing, though: the change list and
  the group's "modified" status promise that reverting the group takes the package back, and it
  doesn't (or fails with an error). New in request 014, not yet released to anyone else.

# Root Cause

## Found

Yes

## Summary

"What's inside a package group" means three different things in three places. The change list
and the group's "modified" status count a package that **left** the group in the plan as part of
the group it left. Revert Change on the group only collects changes for packages **in** the group
now, so the package's leave change is never part of reverting the group. And both the change list
and the status match the group the package left by its ID in the actual state, so after the plan
changes the group's ID they stop matching it at all. The bug title's theory (reverting an ID change
leaves packages pointing at the new ID) is **wrong**: that case cleans up correctly. The changes
that stay listed come from packages taken out of the group.

## Detailed Explanation

**Repro (throwaway test, run then removed).** Actual state: group `logging` holds Serilog and
Dapper; NLog is in no group. A plan is open. For each scenario, the test printed the plan's
entries, the shown groups, the group's plan status, and the change tree, then ran Revert Change on
the group:

| Scenario | Before revert | After reverting the group |
|---|---|---|
| Change the ID only (`logging` → `log`), the symptoms' steps | group renamed | **clean**: no entries left |
| Move NLog in, then change the ID (either order) | NLog listed under the group | **clean**: NLog's move reverted too |
| Take Dapper out only | change list: Shop › Logging › Dapper; group status "Modified" | **error**: "The plan doesn't change this item or anything inside it." |
| Take Dapper out, then change the name only | Shop › Log writers › Dapper | name reverted, but **Dapper's change stays**, listed under Logging; group still "Modified" |
| Take Dapper out and change the ID (either order) | Shop › Logging and Dapper side by side (Dapper no longer under the group); status "Renamed" only | ID reverted, but **Dapper's change stays**, now listed under Logging again; group "Modified" |

So the Actual Behavior ("membership changes stay listed after reverting the group") is real, but
it comes from a package taken out of the group, with or without an ID change. The symptoms'
reproduction steps (an ID change alone) don't reproduce it; step 3 needs "take a package out of
the group" added.

**Why.** The three definitions of "inside the group":

1. **Change list** (`PlanChangeTree.TreeParentOf`): a membership whose package is in no group in
   the shown system goes under the group it was in in the actual state, if a shown group has that
   same ID.
2. **Status** (`PlannedSystem.FindPlacesHoldingChanges`): a package leaving a group marks the group
   with its actual ID as holding a change ("modified").
3. **Revert** (`RevertPlanItemChange.ApplyTo` → `PlannedSystem.EntriesInside`): an entry is inside
   the group only if `PlanItemRef.ParentOf` in the shown system says so, and for a membership that
   is the group the package is in **now**. A package that left is in no group, so its parent is the
   system.

Definitions 1 and 2 include the package that left; 3 doesn't. That's why reverting a group that
only lost a package finds nothing to revert, and why reverting a group with its own change leaves
the leave change behind. Definitions 1 and 2 also compare against the group's **actual** ID, so
once the plan changes the group's ID, the package that left is no longer listed under the group or
counted in its status (the "Renamed" only status and the side-by-side listing above).

**Not the cause:** `PlanEditor.WithMembershipsFollowingGroupId` carries membership entries along
with a group ID change correctly, and revert drops entries whose package is in the group now, so
no entry is ever left naming the new ID.

## Suspected Code Paths

- `src/Core/VizArchitect.Core/Editing/Changes/RevertPlanItemChange.cs:54` — `ApplyTo` reverts only `planned.EntriesInside(shownPlace)`, and throws `NothingToRevertReason` when that's empty.
- `src/Core/VizArchitect.Core/Planning/PlannedSystem.cs:99` — `EntriesInside` decides "inside" with `IsInside(shownPlace, Shown)`, i.e. the shown parent only.
- `src/Core/VizArchitect.Core/Planning/PlanItemRef.cs:174` — `ParentOf`: a membership's parent is the group holding the package in the given system, so a package that left a group has the system as parent.
- `src/Core/VizArchitect.Core/Planning/PlannedSystem.cs:194` — `FindPlacesHoldingChanges` marks the group a package left, by its actual ID, as holding a change.
- `src/Core/VizArchitect.Core/Planning/PlanChangeTree.cs:114` — `TreeParentOf` lists a package that left under the group it left, matched by actual ID against shown group IDs.
- `src/Core/VizArchitect.Core/Planning/PlanEditor.cs:122` — `WithMembershipsFollowingGroupId`; checked and ruled out.

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-03

Read `PlanEditor.Fold`, `RevertPlanItemChange.ApplyTo`, `PlannedSystem.EntriesInside` and
`PlanChangeTree.TreeParentOf`. Wrote a throwaway theory test in
`tests/Core/VizArchitect.Core.Tests/ApiAdapters/OpenSystemApiPlanTests.cs` (removed afterwards)
covering seven scenarios through the public API: ID change only; package moved in then ID change and
the reverse; package taken out only; package taken out then name change; package taken out with an
ID change in both orders. Results are in the table above.

Ruled out: the reporter's lead that memberships keep pointing at the new ID. No scenario leaves an
entry naming the new ID. Found instead: packages taken out of the group are part of the group in
the change list and its status, but not when the group is reverted.

On the checklist item "fits the Reproduction Steps": the steps as recorded (ID change alone) do
**not** reproduce the bug. It reproduces when step 3 also takes a package out of the group. This
is recorded here rather than by editing `symptoms.md`.

### Attempt 2 — 2026-12-03

Not a new investigation: the root cause (the change list and status tie a package to the group it
left, while revert doesn't) still stands. The user's feedback settled which side is right: "once it
moves out of A, nothing done to A may effect that package." So the fix is to remove the tie to the
group a package left (`PlannedSystem.cs:194` and `PlanChangeTree.cs:114` above), not to make revert
follow it.

