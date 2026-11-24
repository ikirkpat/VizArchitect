# mich-request-refactor

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

The first step of the refactor flow, and the refactor's version of [mich-request](../mich-request/SKILL.md). A refactor changes how the code is structured, not what the product does, so its one functional requirement is that **no behavior changes**. The skill:

- states the **refactor goal**: what changes in the code's structure, and why. This is the only part of the output allowed to name code.
- breaks down the **behavior to preserve**: the actions in the part of the product the refactor touches, as "How will …?" questions, all marked **A** (already implemented).
- finds each **behavior change** the refactor's approach would cause, and asks the user to approve or reject it, one at a time.
- models and maps the domain, and gathers the non-functional requirements, exactly as `mich-request` does.
- runs `mich-request`'s completion checks plus two of its own, then **invokes `/mich-architect` itself** once they all pass.

It produces a normal `mich-request` outcome (`request.md`), so `mich-clarify-request` and `mich-architect` read it like any other request.

**Invocation:** `/mich-request-refactor [--context] <Jira key or URL | description>`.

## Behavior changes

| Situation | What happens |
|---|---|
| The request asks for a behavior change (new feature, changed feature, bug fix) | It halts, writes nothing, and points to `/mich-request` or `/mich-record-bug`. Same if the user asks for one later in the run. |
| The refactor's approach would cause a behavior change | The user is asked about it. **Approve**: the affected action is marked **B** and the change may go ahead. **Reject**: the current behavior must be kept, and the architect has to find an approach that keeps it. |
| The user doesn't answer | The change becomes an open question, and the gate below fails. |

## Flow

```mermaid
flowchart TD
    G["1. Gather the request"]
    H{"2. asks for a<br/>behavior change?"}
    STOP["halt: use /mich-request<br/>or /mich-record-bug"]
    AB["3. Clarify absolute terms"]
    GOAL["4. State the refactor goal"]
    B["5. Break down behavior to preserve<br/>(all marked A)"]
    BC["6. Ask the user about each<br/>behavior change: approve / reject"]
    M["7. Model and map the domain<br/>(mich-request steps 4–6)"]
    NFR["8. Non-functional requirements<br/>(mich-request step 7)"]
    CK["9. Completion checks<br/>C1–C5 + C6 behavior gate + C7"]
    PASS{"all pass?"}
    AR["10. invoke /mich-architect"]
    CL["stop: run /mich-clarify-request,<br/>then /mich-architect"]

    G --> H
    H -- yes --> STOP
    H -- no --> AB --> GOAL --> B --> BC --> M --> NFR --> CK --> PASS
    PASS -- yes --> AR
    PASS -- no --> CL
```

## Completion checks

The `mich-request` checks C1–C5 (C5, "no code references", skips the **Refactor goal** section), plus:

- **C6 (behavior gate)**: every behavior change the goal causes is listed and approved or rejected by the user, and every **B** or **C** answer comes from an approved one.
- **C7**: every domain change comes from an approved behavior change.

## Output

The `mich-request` Output, with **Refactor goal** and **Behavior changes** sections added after the source. File mode (default) writes `specs/<KEY or NNN>-<short-name>/request.md`; `--context` keeps it in the conversation.

## See also

- **[mich-request](../mich-request/SKILL.md)**: the steps this skill reuses.
- **[mich-clarify-request](../mich-clarify-request/SKILL.md)**: answers open questions, including unanswered behavior changes, by rerunning this skill's steps.
- **[mich-architect](../mich-architect/SKILL.md)**: the next step, invoked automatically.
