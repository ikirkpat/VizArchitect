---
name: mich-implement
description: Implements a request's design (the mich-request and mich-architect outcomes, in the conversation or a spec directory) task by task, checking each task off as it is done. Works from the mich-tasks task list if there is one; otherwise starts an empty tasks.md and writes each task just before doing it. Does not finish until every task is checked off and the design is fully built. Use after mich-architect (or mich-tasks), when it is time to write the code.
argument-hint: "[spec directory] [constraints]"
user-invocable: true
disable-model-invocation: false
hooks:
  Stop:
    - hooks:
        - type: command
          command: "\"$CLAUDE_PROJECT_DIR\"/.claude/skills/mich-implement/scripts/stop-gate.sh"
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
- Keep it project agnostic; no coupling to MiRead.
-->

# Implement

## User Input

```text
$ARGUMENTS
```

Required:
- The outcomes of the `mich-request` and `mich-architect` skills: a spec directory containing
  `request.md` and `architecture/`, or, if no directory is given, their reports already in the
  conversation. If either is missing, stop and tell the user to run the missing skill first.

Optional:
- The `mich-tasks` outcome (`tasks.md` in the spec directory, or its report in the conversation).
  With it, the run works through that task list (**planned mode**). Without it, the run writes
  the tasks as it goes (**incremental mode**).
- Any other text: constraints for the implementation.

**Gate**: read one **Completion checks** section, without running the checks again:

- **Planned mode**: the task list's. If an item is unchecked (`[ ]`) or the section is missing,
  tell the user to run `/mich-tasks` again.
- **Incremental mode**: the `mich-architect` outcome's (in its system architecture artifact). If
  an item is unchecked or the section is missing, tell the user to run `/mich-architect` again.

If the gate fails, stop before step 1 and list the failing items.

## Rule: not done until the mode's finish step runs

Do not stop, summarize, or hand back to the user until the mode's finish step has run. A Stop hook
enforces this: it refuses to end the turn while the tracked task list has an open task (`- [ ]`),
and in incremental mode until `track.sh finish` runs.

The only exception is a decision that is truly the user's to make (the design, request and
conventions don't answer it, and no sensible default exists). Then run `track.sh block`, ask,
and on the user's answer run `track.sh resume` and carry on.

## Tracking

`"${CLAUDE_SKILL_DIR}/scripts/track.sh" <command> "${CLAUDE_SESSION_ID}" ...`, where `<command>` is
`start` (the mode file says how), `status`, `block "<question>"`, `resume` or `finish`.

The task list file is:
- **Spec directory**: its `tasks.md`.
- **Conversation**: `${CLAUDE_SKILL_DIR}/.state/${CLAUDE_SESSION_ID}.tasks.md`. Show the user its
  path.

## Steps

### 1. Load the inputs

- **Required**: the `mich-request` outcome and the `mich-architect` outcome (including its
  decisions and API contracts).
- **If it exists**: the `mich-tasks` task list.
- **Always, in both modes**: the test suites' **When to use** sections, as `mich-tasks` step 1
  describes. They decide which suites each change needs tests in (`mich-tasks` step 2), whether
  this run writes the tasks itself or adds a task to an existing list.

### 2. Prepare to write code

- Invoke the `mich-write-code` skill before the first line of code.
- Follow the `test-driven-development` skill for every task that changes behavior, with these
  additions:
  - **An expected RED failure isn't a halt.** When a `RED:` task's test fails for the reason the
    task states, the task has succeeded: check it off and carry on. It's a real failure only if
    the test passes when it shouldn't (unless it's marked as a guard test), or fails for another
    reason.
  - **Refactor after every GREEN task**, even when no `REFACTOR:` task follows it. If no cleanup
    is needed, say so in one line.

### 3. Pick the mode

- **Planned**: a `mich-tasks` task list exists. Read and follow
  [modes/planned.md](modes/planned.md).
- **Incremental**: no task list exists. Read and follow
  [modes/incremental.md](modes/incremental.md).

Read only the chosen mode's file.

### 4. Update the docs

Do this in the mode's finish step, after the last task. `mich-request` and `mich-architect`
already planned the documentation, so don't work it out again: move what they planned into the
real docs directories. Change it only where the built code ended up different from the plan (a
task that was changed or added along the way).

- **Architecture** (`docs/architecture/`): from the **Architecture doc changes** artifact of the
  `mich-architect` outcome, run each skill invocation it lists for a new service, module or test
  suite, and apply each change it lists for an existing one. A change inside one service's logic
  needs no architecture doc change.
- **Domain** (the domain docs directory; default `docs/domain/`): from the **Domain changes**
  section of the `mich-request` outcome, add, rename, redefine or retire each concept it lists.
  Add each new concept by running the `mich-docs-init-domain-concept` skill with the concept and
  domain area category the outcome gives. Apply renames, redefines and retires as the outcome
  lists them. A behavior fix that doesn't change what a concept means needs no domain doc change.
- **How to edit**: keep each file's existing structure, entry format and diagram style. Keep the
  edits small. Don't touch unrelated entries.

If nothing is in scope, change nothing. Either way, name the files changed (or why none were) in
the mode's report.

### 5. Record the completion checks

Do this in the mode's finish step, after the docs. Run the completion checks in `mich-tasks` step 4
against the task list as it now stands, since this run may have changed or added tasks. When one
fails, add the missing tasks, do them, check them off, and check again. Then write the list as the
task list's **Completion checks** section, replacing any earlier one. A later run's planned-mode
gate reads it.
