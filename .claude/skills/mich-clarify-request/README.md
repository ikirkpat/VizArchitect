# mich-clarify-request

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

Takes a request written by `mich-request` (or by `mich-debug` for a bug, or `mich-request-refactor` for a refactor) and gets it ready for [mich-architect](../mich-architect/SKILL.md). It folds in any feedback you give it, asks you each unanswered open question one at a time, and then reruns `mich-request`'s breakdown, domain, domain changes and non-functional requirements steps with the new answers. It repeats until every open question has an answer. For a refactor, it reruns `mich-request-refactor`'s steps 4–9 instead, so the behavior-change gate is checked again.

It works in either of the modes those skills use:

| Mode | Selected by | Works on |
|---|---|---|
| File | a spec directory | `request.md` in that directory, edited in place |
| Context | no directory | the most recent request in the conversation; the reworked request is printed back there and no files are written |

If there's no directory and no request in the conversation, it asks for the directory.

**Invocation:** `/mich-clarify-request [spec directory] [feedback]`.

## Flow

```mermaid
flowchart TD
    F["1. Apply feedback, if any"]
    Q["2. Ask each unanswered open question<br/>(one at a time; answer recorded under it)"]
    R["3. Rerun mich-request steps 3–8<br/>with the new answers"]
    OPEN{"any open question<br/>still unanswered?"}
    READY["4. Gate: ready for /mich-architect<br/>once every completion check is [x]"]

    F --> Q --> R --> OPEN
    OPEN -- yes --> Q
    OPEN -- no --> READY
```

Step 3 reruns `mich-request`'s completion checks too. One of them is "every open question has an answer", so the request's **Completion checks** section only passes once you've answered everything. If you stop answering, it stops too. The gate then says the request isn't ready and lists the checks that still fail.

## Output

Reports any open questions still unanswered and any completion checks still failing (or `None`). In file mode it edits `request.md` in place and reports its path; in context mode it prints the full reworked request in the conversation.

## Authoring constraints

`SKILL.md` opens with an HTML comment listing constraints for anyone editing it: keep it short; reference other docs/skills rather than rehashing them; add only what's asked.

## See also

- **[mich-request](../mich-request/SKILL.md)**: writes the request this skill clarifies, and owns its format and steps.
- **[mich-debug](../mich-debug/SKILL.md)**: writes a request in the same format for a bug fix.
- **[mich-request-refactor](../mich-request-refactor/SKILL.md)**: writes a request in the same format for a refactor.
- **[mich-architect](../mich-architect/SKILL.md)**: the next step, which refuses to start until every completion check in the request passes.
