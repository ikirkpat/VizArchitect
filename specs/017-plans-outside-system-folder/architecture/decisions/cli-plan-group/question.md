# D4: Where do the command-line app's plan management commands live?

## Decision (2026-12-07)

Decided: A. A `plan` command group (the user's call, request OQ26). The CLI convention "plan-level
actions are options and verbs on what's there" is replaced, not given an exception: see
[doc-changes.md](../../doc-changes.md).

## What this decision is solving

The request adds plan actions to the command line: start in a place, copy, list recent plans, and
name a plan by its file. Today plan management is spread across `system`: options on
`system edit`, parts of `system show`, and `system revert`.

| Today | Where |
|---|---|
| Starting, editing and deleting a plan are options on `system edit` | `src/Apps/VizArchitect.App.Cli/Commands/SystemCommands.cs:104-161`, `Commands/PlanOptions.cs`, `Commands/PlanEdit.cs` |
| The plan list, the plan's details and its change tree are parts of `system show` | `Output/OutputMapper.cs:39-52`, `Output/SystemOutput.cs` |
| Emptying a plan is `system revert` | `docs/cli/commands.md:136-146` |
| The convention: "Plan-level actions are options and verbs on what's there" (decision D5 of request 012) | `docs/architecture/components/vizarchitect-app-cli/conventions.md:64-68` |

## Fixed whatever is picked

- `--plan` (an ID or a `.vap` path), `VIZARCHITECT_PLAN` and `--no-plan` keep picking the plan
  other commands run under.
- Per-item reverts and plan-only item commands stay in their groups.
- Core.Api is the same either way.

## The question

> "Do the plan management commands stay as options and verbs on `system`, or move to their own
> `plan` group?"

## Why it matters

Option A breaks the current CLI convention, which is the reason this is written up. The user asked
for A (request OQ26), so the convention changes. Nothing has shipped, so no old command is kept
as an alias.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| A. `plan` group | [plan-group.md](plan-group.md) | `plan list / show / start / edit / remove / copy / revert`; the plan is the first argument | "Plan-level actions are options and verbs on what's there" (replaced) |
| B. Stay on `system` | [on-system.md](on-system.md) | `system edit --start-plan --plan-path …`, `system copy-plan`, `system show` lists plans | None |

## Recommendation

**A**, as the user chose. Each action gets its own command, with its own options and failures,
the way components and build units already work. `system edit` stops mixing system edits with
plan management, and so do the usage checks that come with that. B would be better only if
scripts already depended on the `system` forms, and none ship yet.
