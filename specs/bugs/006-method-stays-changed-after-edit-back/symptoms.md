- **Bug**: 006
- **Created**: 2026-12-15
- **Source**: reported directly

# Summary

When a planner changes the parameters of a method that came from the code, under a plan, and then
types its original parameters back in, the plan still holds a change for the method. Its type, its
callers, the line into it and the steps in its callers' method flows all stay modified until the
change is reverted.

# Reproduction Steps

1. Open the MiRead sample system and start a new plan.
2. In the build unit MiRead.Business, find the method `DisplayText(string, string)` on the type
   `DisplayFormatting`. The method `Compose(LegacyReadingPlan, IReadOnlyList<StudentAssessment>)` on
   `LegacyReadingPlanDocumentComposer` calls it.
3. Under the plan, edit `DisplayText(string, string)` and set its parameters to `string text`,
   `string fallback` and `bool trim`. The method is now shown as
   `DisplayText(string, string, bool)`, and `Compose`, the line into `DisplayFormatting` and the
   steps in `Compose`'s flow that use it are shown as modified, as expected.
4. Edit `DisplayText(string, string, bool)` again and set its parameters back to `string text` and
   `string fallback`. (Observed with the command-line app's `code edit … --detail parameters=…`;
   [NEEDS CLARIFICATION: whether the same thing happens when editing the parameters in the desktop
   app.])
5. Look at the plan's change list, at the map scoped into `LegacyReadingPlanDocumentComposer`, and at
   `Compose`'s method flow.

# Expected Behavior

The method is back to how it is in the code, so the plan drops its change, as it does for any item
changed back to its actual state. The change list is empty. `DisplayFormatting`, `Compose`, the line
from `Compose` to `DisplayFormatting` and the steps in `Compose`'s flow that use `DisplayText` are
all unchanged.

# Actual Behavior

- The method is shown as `DisplayText(string, string)` again, but the plan still holds a change for
  it, recording its parameters as `string text` and `string fallback`.
- The change list still shows `DisplayFormatting` as modified.
- On the map scoped into `LegacyReadingPlanDocumentComposer`, the `Compose` box and the line from
  `Compose` to `DisplayFormatting` are still shown as modified (yellow).
- In `Compose`'s method flow, all 38 steps that use `DisplayText` are still shown as modified.
- Reverting the method's change puts everything back to unchanged and empties the change list.
- Setting the parameters to nothing instead doesn't put it back either: the method is then shown as
  `DisplayText()` (see bug 005).

# Reporter Notes

None.

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
