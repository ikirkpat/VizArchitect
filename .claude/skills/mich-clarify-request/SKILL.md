---
name: mich-clarify-request
description: Clarifies a mich-request outcome (from mich-request, mich-request-refactor or mich-debug), either request.md in a spec directory or the request in the conversation. Applies any feedback given as arguments, then asks the user each unanswered open question, recording every answer under its question, and reworks the whole breakdown, domain model, domain changes and non-functional requirements with the new answers, repeating until no open question is left unanswered. Use after mich-request, mich-request-refactor or mich-debug, before mich-architect, when a request has open questions or feedback to fold in.
argument-hint: "[spec directory] [feedback]"
user-invocable: true
disable-model-invocation: false
---

<!--
Authoring constraints for this skill:
- Keep it short and succinct.
- Reference docs/skills; don't rehash their content.
- Add only what's asked. Ask before adding anything else.
-->

# Clarify Request

## User Input

```text
$ARGUMENTS
```

It may contain:

- **A spec directory** (or the Jira key in its name) holding the `request.md` written by
  `mich-request`, `mich-request-refactor` or `mich-debug` in file mode.
- **Feedback** to apply to the request.

**Mode**: with a spec directory, use file mode and work on its `request.md`. Without one, use
context mode and work on the most recent request outcome already in the conversation. If there's
neither, ask the user for the spec directory.

Below, "the request" means `request.md` in file mode, and the request in the conversation in
context mode.

## Steps

### 1. Apply the feedback

If there is feedback, update the request to reflect it, following the breakdown and Output rules
in the `mich-request` skill. If the feedback answers an open question, record it the way step 2
does.

### 2. Ask the open questions

Go through the **Open questions** section of the request and ask the user each question that has
no answer yet, one at a time. Add each answer under its open question.

Stop if the user stops answering.

### 3. Rework the request

Once the user has answered, run steps 3 to 8 of the `mich-request` skill again for the whole
request, now considering the new answers, and update the request to match its Output rules. This
reruns its completion checks too. For a refactor (the request has a **Refactor goal** section), run
steps 4 to 9 of the `mich-request-refactor` skill instead.

If this leaves any open question unanswered, go back to step 2.

### 4. Gate

The request is ready to move on (e.g. to `mich-architect`) only when every item in its
**Completion checks** section is checked (`[x]`). If any isn't, say the request is not ready, list
those items, and don't recommend or start the next step.

## Output

Report which open questions are still unanswered (or `None`), which completion checks still fail
(or `None`), and:

- **File mode**: the path of `request.md`, edited in place.
- **Context mode**: the full reworked request, in a fenced `markdown` block, so the next step can
  read it from the conversation. Write no files.
