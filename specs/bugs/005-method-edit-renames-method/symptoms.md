- **Bug**: 005
- **Created**: 2026-12-15
- **Source**: reported directly

# Summary

When a planner edits a method that came from the code, under a plan, the method gets renamed even if
the only thing they changed was its description: `DisplayText(string, string)` becomes
`DisplayText()`. Its callers are then shown as modified on the map and in its callers' method flows,
as though the method's signature had changed.

# Reproduction Steps

1. Open the MiRead sample system and start a new plan.
2. In the build unit MiRead.Business, find the method `DisplayText(string, string)` on the type
   `DisplayFormatting`. The method `Compose(LegacyReadingPlan, IReadOnlyList<StudentAssessment>)` on
   `LegacyReadingPlanDocumentComposer` calls it.
3. Under the plan, edit `DisplayText(string, string)` and change only its description (for example,
   to "Formats text for display."), leaving its name, kind and details as they are. (Observed with
   the command-line app's `code edit … --description`; [NEEDS CLARIFICATION: whether the same thing
   happens when editing the description in the desktop app.])
4. Look at the plan's change list, at the map scoped into `LegacyReadingPlanDocumentComposer`, and at
   `Compose`'s method flow.

# Expected Behavior

The method keeps its name, `DisplayText(string, string)`. The plan records only the new
description. Only the method's type, `DisplayFormatting`, is shown as modified. The line from
`Compose` to `DisplayFormatting`, the `Compose` box and the steps in `Compose`'s flow that use
`DisplayText` stay unchanged, because a description change doesn't change what callers call.

# Actual Behavior

- The plan records a new name, `DisplayText()`, for the method, as well as the new description.
- On the map scoped into `LegacyReadingPlanDocumentComposer`, the `Compose` box and the line from
  `Compose` to `DisplayFormatting` are shown as modified (yellow).
- In `Compose`'s method flow, all 38 steps that use `DisplayText` are shown as modified.
- The change list shows only `DisplayFormatting` as modified.
- Reverting the method's change puts everything back to unchanged.
- [NEEDS CLARIFICATION: whether every caller of an edited method is marked, or only some. Only
  `Compose` was checked.]

# Reporter Notes

None.

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
