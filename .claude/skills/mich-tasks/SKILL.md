---
name: mich-tasks
description: Turns a request's design (the mich-request and mich-architect outcomes, in the conversation or a spec directory) into an actionable, dependency-ordered, test-first task list, organized by action. Writes tasks.md in the spec directory (default), or with --context reports it in the conversation. Use after mich-architect, before writing code, when the full task list is wanted up front; optional, since mich-implement can write the tasks as it goes.
argument-hint: "[--context] [spec directory]"
user-invocable: true
disable-model-invocation: false
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
- Keep it project agnostic; no coupling to MiRead.
-->

# Tasks

## User Input

```text
$ARGUMENTS
```

Required:
- The outcomes of the `mich-request` and `mich-architect` skills: a spec directory containing
  `request.md` and `architecture/`, or, if no directory is given, their reports already in the
  conversation. If either is missing, stop and tell the user to run the missing skill first.

**Gate**: read the **Completion checks** section of the `mich-architect` outcome (its system
architecture artifact). Don't run the checks again. If any item is unchecked (`[ ]`), or the
section is missing, stop before step 1, list those items, and tell the user to run
`/mich-architect` again first.

Optional:
- `--context`: output in context mode. Defaults to file mode. See [Output](#output).
- Any other text: constraints for task generation.

## Steps

### 1. Load the design

- **Required**: the `mich-request` outcome (breakdown, decisions, answered open questions,
  non-functional requirements) and the `mich-architect` outcome (system architecture, its
  decisions and their chosen options, and per service its class diagram, entity relationship
  diagram, API contract and flows).
- Load the `test-driven-development` skill. Find the repository's focused and full-suite test
  commands the way it says to.
- Read the **When to use** section of every test suite's `description.md` under
  `docs/architecture/test-suites/` (skip `test-suite.template/`). Each says when a change needs
  new tests in that suite. If a suite's section is missing or `TBD`, don't guess when to use that
  suite: name it in the report and tell the user to fill it in.

### 2. Generate the tasks

- Take the actions from the architecture flows. Each action gets its own phase.
- Map the classes, tables, endpoints and services from the diagrams and API contracts to the
  actions that need them. A piece shared by several actions goes in the earliest of them, or in
  Foundational if all need it.
- Take setup work from the decisions and answered open questions.
- Order the action phases by dependency: an action that others rely on comes first.
- Build a dependency graph of action completion order, and parallel examples per action.
- **Test first**, following the `test-driven-development` skill, for every change to behavior.
  Tests aren't optional. Each step of its cycle is its own task:
  - A `RED:` task writes one failing test. It names the test and says **why it should fail
    today**. A test that passes as soon as it's written (a guard for behavior that already works)
    is marked as a **guard test**.
  - **Pick the suites from their When to use sections.** For each change, consider every suite's
    When to use. Give the change a RED task in each suite that calls for one; one change can
    need tests in several suites. Each RED task names its suite.
  - A `GREEN:` task writes the code that makes it pass.
  - A `REFACTOR:` task follows each GREEN task, or each small group of GREEN tasks in one slice.
  - Work that changes no behavior (a pure refactor, config, docs) needs no RED task. It ends with
    a task that re-runs the existing suite.
- Check completeness: each action has every task it needs and can be tested on its own.

### 3. Lay out the task list

- **Header**: the repository's focused and full-suite test commands, and this note: "A RED task
  whose test fails for the reason it states has succeeded. It isn't a failure to stop on."
- **Phase 1: Setup**: shared initialization.
- **Phase 2: Foundational**: blocking prerequisites for every action.
- **Phase 3+**: one phase per action, in dependency order. Each has its goal, how to test it on
  its own, then its RED/GREEN/REFACTOR tasks.
- **Final phase: Polish**: cross-cutting concerns.
- A dependencies section (action completion order), parallel examples per action, and an
  implementation strategy (smallest useful increment first, then incremental delivery).

Every task uses this format, with an exact file path:

```text
- [ ] T001 [P] [A1] RED: Description with file path
```

- `T001`: sequential ID in execution order.
- `[P]`: only if it can run in parallel (different files, no dependency on unfinished tasks).
- `[A1]`: the action it belongs to. Only in action phases.
- `RED:`, `GREEN:` or `REFACTOR:`: the step of the test-first cycle, for tasks that are part of one.

Each task must be specific enough to complete without more context.

### 4. Run the completion checks

Check the task list against these, in order:

- **C1**: every action with a flow chart has a phase.
- **C2**: every class, table, endpoint and chosen decision option in the design has a task.
- **C3**: every task traces back to the design, a decision or an answered open question.
- **C4**: every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- **C5**: every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite.

When a check fails, fix the task list (add, move, split or remove tasks) and check again.

Record each check as `- [x] C<n> <check>` when it passes, or `- [ ] C<n> <check>` with what still
fails. `/mich-implement` doesn't run these checks again. It only reads this list.

## Output

Report the task list, then: total task count, task count per action, parallel opportunities, how
each action is tested on its own, the suggested first increment, and any test suite whose When to
use is missing or `TBD`. End with a **Completion
checks** section: the step 4 list, then what was fixed while checking (or `None`).

- **Context mode** (`--context`): print it in the conversation. Write no files.
- **File mode** (default): write it to `tasks.md` in the spec directory (ask where if none was
  given), and report the path.
