---
name: mich-request-refactor
description: Turns a refactor request (a change to how the code is structured, not to what the product does) into a mich-request outcome for mich-architect. Its only functional requirement is that no behavior changes. It states the refactor goal, breaks down the behavior to preserve, and asks the user to approve or reject each behavior change the refactor would cause, then gathers non-functional requirements as mich-request does. Halts if the user asks for a behavior change, pointing to mich-request or mich-record-bug. Writes request.md in a new directory under specs/ (default), or with --context reports it in the conversation, then runs mich-architect once every behavior change is approved and every completion check passes. Use when starting a refactor.
argument-hint: "[--context] Jira key or URL, or a description of the refactor"
user-invocable: true
disable-model-invocation: false
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
-->

# Request Refactor

Work out what a refactor must keep the same, so `/mich-architect` can design it. The functional
requirement of every refactor is that **no behavior changes**. A behavior change is allowed only
when the refactor's approach causes it and the user approves it.

This skill produces a `mich-request` outcome (read `../mich-request/SKILL.md`), with the refactor
goal and the behavior changes added. Outside the **Refactor goal** section, everything follows
that skill's rules: domain language only, never citing code.

## User Input

```text
$ARGUMENTS
```

It should contain a Jira ticket (key or URL, optionally with extra context) or a description of
the refactor. If it's empty, use the refactor from the conversation. If there isn't one, ask the
user to describe it.

**Mode**: if the input contains `--context`, strip it and use context mode. Otherwise use file mode.
See [Output](#output).

## Steps

### 1. Gather the request

Follow step 1 of the `mich-request` skill.

### 2. Halt on requested behavior changes

If the request explicitly asks to change behavior (add or change what users can see or do, or fix
something that works wrong), stop. Write nothing, and tell the user this isn't a refactor: use
`/mich-request` for a new feature or change, or `/mich-record-bug` for a bug. Do the same at any
later step if the user asks for a behavior change (as opposed to accepting one in step 6).

### 3. Clarify absolute terms

Follow step 2 of the `mich-request` skill.

### 4. State the refactor goal

State what the refactor changes in the code's structure and why, as the request gives it. This is
the only section that may name code (services, modules, classes, patterns, frameworks). Don't
design the new structure; that's `/mich-architect`'s job. Anything about the goal that's unclear
becomes an open question.

### 5. Break down the behavior to preserve

Follow step 3 of the `mich-request` skill for the behavior in the part of the product the refactor
touches: the actions that work today and must keep working the same. Read the code the goal
touches to find them, but describe them in domain terms. Every answer is marked A, unless step 6
changes it.

### 6. Approve behavior changes

Find each behavior change the refactor goal would cause: anything users would notice (what they
see or can do, results, timing, who may see or do what, error messages). Research the code the
goal touches. Don't invent changes the goal doesn't imply.

For each one, one at a time, show the user the change, the action it affects and why the refactor
causes it, and ask them to:

- **Approve** it: mark the affected answer B, and follow step 3 of the `mich-request` skill for any
  new action it creates.
- **Reject** it: the current behavior must be kept. `/mich-architect` must find an approach that
  keeps it.

If the user doesn't answer, add the change as an open question.

### 7. Model and map the domain

Follow steps 4 to 6 of the `mich-request` skill. Only an approved behavior change can change a
domain concept.

### 8. Gather the non-functional requirements

Follow step 7 of the `mich-request` skill.

### 9. Run the completion checks

Follow step 8 of the `mich-request` skill, with C5 not applying to the **Refactor goal** section,
and these added:

- **C6**: every behavior change the refactor goal causes is in **Behavior changes**, approved or
  rejected by the user, and every answer marked B or C comes from an approved one.
- **C7**: every domain change comes from an approved behavior change.

C6 is the behavior gate: only the user can approve a change. One that still needs their answer is
an open question (so C4 fails too), answered through `/mich-clarify-request`.

### 10. Hand off to the architect

If every completion check passes, invoke the `mich-architect` skill: with the spec directory in
file mode, or with `--context` in context mode.

Otherwise, don't invoke it. List the failing checks and tell the user to run
`/mich-clarify-request`, then `/mich-architect`.

## Output

The `mich-request` skill's Output, with two sections added after the source:

- **Refactor goal**: from step 4.
- **Behavior changes**: each change from step 6, the action it affects, and `Approved` or
  `Rejected (keep current behavior)`; or `None`.

File mode and context mode are the same as in the `mich-request` skill.
