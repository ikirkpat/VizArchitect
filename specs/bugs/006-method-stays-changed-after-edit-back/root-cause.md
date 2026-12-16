- **Verdict**: valid
- **Severity**: medium — a plan kept a change the planner had undone, and marked the method's callers modified, until the change was reverted by hand. No data lost; revert worked.

# Root Cause

## Found

Yes

## Summary

Same root cause as bug 005 (`specs/bugs/005-method-edit-renames-method/root-cause.md`). A member
read from the code had no `parameters` detail, so typing its parameters back stored a
`parameters` detail the actual member didn't have, and the plan, which drops a field only when it
equals the actual state, kept the change. Fixed by the bug 005 fix (commit `d969349`): members read
from the code now carry their parameters and return type, so typing them back matches the actual
member and the plan drops the change.

## Detailed Explanation

`PlanEditor.FoldEdit` keeps only the fields that differ from the actual member. Before the fix the
actual member had no details, so `detail.parameters` always differed, and the edit's name and ID
were rebuilt from the typed parameters too. See bug 005's root cause for the full trace.

Checked after the fix with the command-line app on a scratchpad copy of MiRead, with
`MiRead.Business` refreshed (its `DisplayText` parameters as read: `string value`,
`string emptyState = "Not recorded."`):

1. `code edit … --detail parameters=…` with three parameters (adding `bool trim`): the plan holds
   the new ID, name `DisplayText(string, string, bool)` and the three parameters.
2. The same with the two original parameters: the plan's entries are empty.

Setting the parameters to nothing (last bullet of the symptoms) now gives `DisplayText()` as a
real signature change, which is the expected result of removing both parameters.

Members of a build unit read before the fix have no details until it's refreshed (bug 005, D2).

## Suspected Code Paths

- `src/Core/VizArchitect.Core/Planning/PlanEditor.cs:113-152` — `FoldEdit` keeps fields that differ from the actual member.
- `src/Adapters/VizArchitect.CodePort.Net/MemberDetails.cs` — now gives read members their parameters and return type (the fix).

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-16

Found while investigating and designing bug 005, which shares its cause. Closed as fixed by commit
`d969349`, confirmed by the hand check above.
