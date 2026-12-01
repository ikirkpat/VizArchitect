# D5: Where do the plan-level actions go on the command line?

## Decision (2026-12-01)

**B. `revert` per group.**

## What this decision is solving

With no `plan` command group (request OQ3, OQ21), the command-line app still needs ways to list
plans, start one, show its details and its change tree, edit and delete it, and revert one change.
The request says these are "options on existing commands", with the exact shape settled in design.

| Today | Where |
|---|---|
| Commands are `<group> <verb>`; an item's identity is positional, everything else is an option | `docs/architecture/components/vizarchitect-app-cli/conventions.md:42` |
| `system show` and `system edit` act on the open system | `src/Apps/VizArchitect.App.Cli/Commands/SystemCommands.cs` |
| Boxes are named with prefixed forms (`component:`, `build-unit:`, `external-system:`, `package:`, `node:`) | `src/Apps/VizArchitect.App.Cli/Running/ScopeText.cs:18` |
| Links are named by their two ends (`link remove <source> <target>`) | `docs/cli/commands.md:326` |

## What's fixed no matter which option

- Every command takes `--plan <planId>` and `--no-plan`; `VIZARCHITECT_PLAN` is the fallback, read
  the way `VIZARCHITECT_SESSION` is (`PlanChoice`, beside `SessionToken`).
- Every answer under a plan, success or failure, carries `planId` at its root.
- `system show` always lists the folder's plans (`plans: [{ id, title }]`), and under a plan adds
  the plan's details and its change tree (`plan`, `changes`).
- Editing the open plan's details uses options named apart from the system's own (`--plan-title`,
  `--plan-description`, `--plan-link`), because under a plan `system edit --name` plans a change to
  the system's name.
- New commands for code items and packages (`code add`, `code edit`, `code move`, `code remove`,
  `package add`, `package edit`, `package remove`) and code ends on `link add` / `link remove` are
  needed either way.

## The question

> "Should starting, deleting and reverting all be options on `system edit`, or should revert be a
> `revert` verb in each item's group?"

## Why it matters

The user's goal is a small command-line surface (OQ3 feedback). The CLI conventions say an item's
identity is positional and everything else is an option, and that each group has its own verbs.

## Options

| Option | File | Summary |
|---|---|---|
| A. All on `system edit` | [all-on-system-edit.md](all-on-system-edit.md) | `system edit --start-plan <id>`, `--delete-plan`, `--revert <item>` (one item form for boxes and links). Zero new verbs for plan-level actions. |
| B. `revert` per group | [revert-per-group.md](revert-per-group.md) | Start, edit and delete as in A, but each group gains a `revert` verb (`component revert <id>`, `link revert <source> <target>`, …): six new verbs. |

## Recommendation

**A. All on `system edit`.** It adds no verbs, which is what the user asked for, and one item form
(the same prefixed forms `map show` and `find` already print) works for every change, so an agent
can copy a change's `ref` from `system show` straight into `--revert`. B would be better if agents
mostly revert while working inside one group, since `component revert orders` reads more naturally.
