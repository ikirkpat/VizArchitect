# mich-record-bug

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

The first step of the bug flow. It records how the bug **manifests** — summary, reproduction steps, expected behavior, actual behavior — in one of two modes:

- **File** (default): it creates the bug's artifact directory under `specs/bugs/` and writes the record to `symptoms.md` there.
- **Context** (`--context`): the symptoms record is printed into the conversation. No files are written.

Before writing, it asks the user about each term in the report that implies an absolute ("all", "any", "none"…), the same way `mich-request` step 2 does, so the symptoms say what was really meant. Its optional research may read the code, but only to list what a term could refer to, and it reports them without citing the code.

It stays at the business and domain level: what users see and do, in their words. It never names code or parts of the codebase, and never investigates or guesses at the cause — that's `mich-debug`'s job, which runs next.

**Invocation:** `/mich-record-bug [--context] MR-###` (or a Jira URL) for a Jira-tracked bug, or `/mich-record-bug [--context] <description of the bug>` for one that isn't.

## Flow

```mermaid
flowchart TD
    G["1. Gather the report<br/>Jira via Atlassian MCP, or pasted text"]
    AT["2. Clarify absolute terms<br/>(mich-request step 2)"]
    M{"--context?"}
    C["3. Load symptoms template<br/>templates/symptoms-template.md"]
    CF["3. Create bug directory<br/>specs/bugs/&lt;KEY or NNN&gt;-&lt;short-name&gt;/symptoms.md"]
    EX{"directory for this<br/>ticket already exists?"}
    ASK{"user: update it?"}
    STOP["stop"]
    W["4. Write symptoms<br/>Summary, Reproduction Steps,<br/>Expected, Actual, Reporter Notes"]
    Q["5. Ask up to 3 questions<br/>for NEEDS CLARIFICATION markers"]
    V["6. Validate against<br/>Symptoms Checklist (up to 3 passes)"]
    R["completion report<br/>record (context) or paths (file)<br/>next step: /mich-debug<br/>(&lt;bug directory&gt; in file mode,<br/>--context in context mode)"]

    G --> AT --> M
    M -- yes --> C --> W
    M -- no --> CF --> EX
    EX -- no --> W
    EX -- yes --> ASK
    ASK -- yes, reuse it --> W
    ASK -- no --> STOP
    W --> Q --> V --> R
```

## Directory naming (file mode)

Done by the agent in step 3:

| Bug | Directory |
|---|---|
| Jira-tracked | `specs/bugs/<KEY>-<short-name>`, e.g. `specs/bugs/MR-857-winter-plan-disappears` |
| Not tracked in Jira | `specs/bugs/<NNN>-<short-name>`, the next 3-digit number among untracked bugs, e.g. `specs/bugs/001-login-button-dead` |

The short name describes the symptom, not a suspected cause. A Jira ticket gets exactly one directory: rerunning for the same ticket asks whether to update the existing record, and if so reuses its directory (whatever short name it was created with) and leaves `symptoms.md` in place.

## Symptoms record schema

Built from the skill's `templates/symptoms-template.md`:

```markdown
- **Bug**: [BUG_ID — Jira key, or NNN for bugs not tracked in Jira]
- **Created**: [DATE]
- **Source**: [Jira link, or "reported directly"]

# Summary

[One or two sentences: what goes wrong, for whom, and where in the app — described as the user sees it]

# Reproduction Steps

1. [Step]
2. [Step]
3. [Step]

# Expected Behavior

[What should happen after the last step]

# Actual Behavior

[What happens instead — exact error messages, what's shown or missing on screen]

# Reporter Notes

[Anything the reporter suggested about the cause, quoted and marked unverified — or "None". Kept separate so the sections above stay about what was observed.]

# Symptoms Checklist

- [ ] Describes only what was observed — no root cause, code paths, or fix
- [ ] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [ ] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [ ] Expected and actual behavior are both stated, and clearly differ
- [ ] Actual behavior quotes any error messages exactly as reported
```

- **Reporter Notes** exists so a reporter's guesses about the cause ("I think it's the cache") aren't lost, while the other sections stay strictly about what was observed. `mich-debug` treats them as unverified leads.
- **Symptoms Checklist** is the quality gate. Every item should be checked before handing off; items still failing after 3 fix-up passes are named in the completion report. The items come from the template, so editing the template changes them.

## Extension points

| Extension point | How to use it |
|---|---|
| `templates/symptoms-template.md` | The symptoms layout, including the Symptoms Checklist items. Edit it in the skill. |

## See also

- **[mich-debug](../mich-debug/SKILL.md)** — the next step; finds the root cause of the symptoms recorded here (`root-cause.md`), then turns both into a `mich-request` outcome for the fix: this file's Expected Behavior actually happening.

## Operational notes

- **Atlassian MCP auth:** Jira-tracked bugs are read via the Atlassian MCP tools, so they need an authenticated Atlassian MCP session. Untracked bugs don't.
- **Context mode is ephemeral:** the record exists only in the conversation, so it's lost if the session is cleared or compacted away before `/mich-debug` uses it. Leave out `--context` when the bug will be worked across sessions.
