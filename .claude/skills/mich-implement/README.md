# mich-implement

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

The last step of the request flow. It builds the design from [mich-request](../mich-request/SKILL.md) and [mich-architect](../mich-architect/SKILL.md) task by task, checks each task off in a task list as it's done, and finally moves the planned documentation into `docs/`. It doesn't stop until every task is checked off.

**Invocation:** `/mich-implement [spec directory] [constraints]`. With no directory, it works from the reports in the conversation.

**Gate:** it reads one **Completion checks** section and doesn't run the checks again: the task list's in planned mode, or `mich-architect`'s in incremental mode. If an item is unchecked, it stops and says which skill to run again.

## Two modes

`SKILL.md` holds what both modes share, then sends the agent to read only one mode file:

| Mode | When | File | How tasks are made |
|---|---|---|---|
| Planned | A [mich-tasks](../mich-tasks/SKILL.md) task list exists | [modes/planned.md](modes/planned.md) | Works through the existing list in order |
| Incremental | No task list exists | [modes/incremental.md](modes/incremental.md) | Starts an empty `tasks.md`, then repeats: pick the next task, write it, do it, check it off |

Either way, the task list ends up as a checklist of what was done.

In both modes, step 1 loads every test suite's **When to use** section, the same way `mich-tasks` does. In incremental mode, those sections decide which suites each change gets RED tasks in, since there's no task list to have decided it already. The finish step's completion checks include `mich-tasks`' C5 (tests in every suite a change calls for), so a missed suite is caught and fixed before the run ends in either mode.

## Flow

```mermaid
flowchart TD
    G{"gate: previous step's<br/>completion checks all [x]?"}
    STOP["stop: re-run /mich-tasks<br/>or /mich-architect"]
    L["1. Load request + architecture<br/>(+ task list if any)"]
    P["2. Load conventions (mich-write-code)<br/>and test-driven-development"]
    M{"task list<br/>exists?"}
    PL["planned.md: work the list<br/>(all checked off? compare code with<br/>the design and add what's missing)"]
    IN["incremental.md: write a task,<br/>do it, check it off, repeat"]
    FIN["finish: full build + tests,<br/>4. update docs, 5. completion checks,<br/>track.sh finish, report"]

    G -- no --> STOP
    G -- yes --> L --> P --> M
    M -- yes --> PL --> FIN
    M -- no --> IN --> FIN
```

## Test first

Every task that changes behavior follows the [test-driven-development](../test-driven-development/SKILL.md) skill, always. Two rules are added on top: a `RED:` task whose test fails for the reason it states has succeeded (it's not a reason to stop), and every GREEN task is followed by a refactor, even when the task list has no `REFACTOR:` task for it. Incremental mode writes its tasks with the same test-first rules `mich-tasks` uses, and starts the task list with the same header (the test commands and the RED note).

## Re-running after the work is done

If the task list is already fully checked off (for example, after review feedback or a change to the design), planned mode first compares the code with the design and adds tasks for whatever isn't built or no longer matches. Then it works through them as usual.

## Updating the docs (step 4)

The docs were planned earlier, so this step moves them over instead of working them out again:

| Docs | Source |
|---|---|
| `docs/architecture/` | The **Architecture doc changes** artifact of the `mich-architect` outcome: runs its `mich-docs-init-*` invocations for new services, modules and test suites, and applies its changes to existing ones |
| `docs/domain/` | The **Domain changes** section of the `mich-request` outcome |

A change inside one service's logic, or a behavior fix that doesn't change what a concept means, needs no doc change.

## Completion checks (step 5)

At the finish, it runs `mich-tasks`' completion checks against the task list as it now stands (this run may have added or changed tasks), fixes any that fail by adding and doing the missing tasks, and writes the list into the task list. So a task list written by either mode passes the planned-mode gate on a later run.

## Not stopping early

A `Stop` hook in the skill's front matter runs `scripts/stop-gate.sh`, which refuses to end the turn while the run isn't done. `scripts/track.sh` tells it which task list to watch:

| Command | Effect |
|---|---|
| `start <session> <file> [--incremental]` | Start watching a task list |
| `block <session> "<question>"` | Pause, so the agent can stop and ask the user |
| `resume <session>` | Clear the pause |
| `status <session>` | Print the open task count |
| `finish <session>` | Stop watching; refused while any task is open |

The gate blocks while any task is open (`- [ ] T###`). In incremental mode it also blocks while no task is open, until `finish` runs, because an empty list doesn't mean the work is done.

State lives in `.state/` inside the skill folder (git-ignored). In conversation mode, the task list is written there too.

## Authoring constraints

`SKILL.md` opens with an HTML comment listing constraints for anyone editing it: keep it short; reference other docs/skills rather than rehashing them; add only what's asked; keep it project-agnostic.

## See also

- **[mich-tasks](../mich-tasks/SKILL.md)**: the optional task list for planned mode; also owns the task format both modes use.
- **[mich-write-code](../mich-write-code/SKILL.md)** and **[test-driven-development](../test-driven-development/SKILL.md)**: loaded before the first line of code.
