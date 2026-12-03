- **Bug**: 002
- **Created**: 2026-12-03
- **Source**: reported directly

# Summary

When an architect, with a plan open, changes a package group's ID and then reverts that change,
the group goes back to its old ID but its packages are still recorded in the plan as belonging to
the group under the new ID, which no longer exists.

# Reproduction Steps

1. Open a system in the desktop app that has a package group (for example "Logging", ID
   `logging`) holding at least one external package.
2. Open a plan (or start a new one).
3. Edit the package group and change its ID (for example to `log`). Save the edit.
4. In the plan's change list, revert the change to the package group.
5. Look at the group and its packages on the code level, and at the plan's change list.

# Expected Behavior

The group is back to its old ID (`logging`), holds the same packages it held before step 3, and the
plan has no changes left for the group or its packages.

# Actual Behavior

The group is back to its old ID, but the plan still records each of its packages as belonging to
the group under the new ID (`log`), a group that no longer exists.
The packages' membership changes stay in the plan's change list (or are flagged as a problem) after
the group's change is reverted, so the plan still looks changed.

# Reporter Notes

Found during implementation of request 014, not seen in the app. Unverified: "reverting a group
rename leaves its memberships pointing at the new ID."

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
