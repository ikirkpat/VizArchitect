# mich-tasks

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

Turns the outcomes of [mich-request](../mich-request/SKILL.md) and [mich-architect](../mich-architect/SKILL.md) into a full, dependency-ordered, test-first task list, one phase per action, **before** any code is written.

It's **optional**. [mich-implement](../mich-implement/SKILL.md) can write the tasks as it goes instead. Run this when you want to review or edit the whole task list up front.

**Invocation:** `/mich-tasks [--context] [spec directory]`.

**Gate:** every item in the `mich-architect` outcome's **Completion checks** section must be checked. It reads the list but doesn't run the checks again. Since `mich-architect` can't start until the request's checks pass, this one gate covers both.

## Task list layout

| Phase | Contents |
|---|---|
| 1: Setup | Shared initialization |
| 2: Foundational | Blocking prerequisites every action needs |
| 3+: one per action | In dependency order: its goal, how to test it on its own, then its RED/GREEN/REFACTOR tasks |
| Final: Polish | Cross-cutting concerns |

A header above the phases gives the repository's focused and full-suite test commands, and notes that a RED task failing for its stated reason has succeeded. Then a dependency section, parallel examples per action, and an implementation strategy (smallest useful increment first).

Each task is one line with an exact file path:

```text
- [ ] T001 [P] [A1] RED: Description with file path
```

`T001` is the order, `[P]` means it can run in parallel, `[A1]` is the action it belongs to, and `RED:` / `GREEN:` / `REFACTOR:` is the test-first step. `mich-implement` uses the same format and layout when it writes tasks itself.

## Test first

Tests aren't optional. Following the [test-driven-development](../test-driven-development/SKILL.md) skill, every change to behavior is split into a `RED:` task (one failing test, saying why it should fail today), a `GREEN:` task (the code that makes it pass), and a `REFACTOR:` task. A test that passes as soon as it's written is marked as a guard test. Work that changes no behavior needs no RED task, and ends by re-running the suite.

Which test suites a change gets tests in comes from the **When to use** section of each suite's `description.md` under `docs/architecture/test-suites/`. Step 1 loads them all, and step 2 gives a change a RED task in every suite whose When to use calls for one. A suite whose When to use is missing or `TBD` isn't guessed at; it's named in the report. These rules live in steps 2 and 3, which `mich-implement`'s incremental mode also follows, so they apply whether or not this skill runs.

## Completion checks

Step 4 checks its own task list: every action has a phase, every class, table, endpoint and chosen decision option has a task, every task traces back to the design, every behavior change is covered test-first, and every change has tests in each suite its When to use calls for. It fixes what it can and records each check as `[x]` or `[ ]`. `mich-implement`'s planned mode only reads that list.

## Output

| Mode | Selected by | What it does |
|---|---|---|
| Context | `--context` | Prints the task list, a summary (task counts, parallel opportunities, first increment) and the completion checks. No files are written. |
| File | default | Writes `tasks.md` in the spec directory. |

## Authoring constraints

`SKILL.md` opens with an HTML comment listing constraints for anyone editing it: keep it short; reference other docs/skills rather than rehashing them; add only what's asked; keep it project-agnostic.

## See also

- **[mich-implement](../mich-implement/SKILL.md)**: works through this task list (planned mode), or writes its own (incremental mode).
