# mich-request

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

The first step of the request flow. It takes a request (a Jira ticket or a plain description of a feature, story or change) and works out **what** it needs before anyone designs **how**:

- the actions it needs, as "How will …?" questions with answers,
- a model of the domain behind those actions, mapped onto the project's domain docs,
- the domain changes it makes (concepts added, renamed, redefined or retired), with the doc text for each,
- its non-functional requirements,
- the open questions it raises.

It stays at the business and domain level. It may read the code to understand the product, but never cites or refers to it in its output. Which code, services or parts of the codebase are involved is left to [mich-architect](../mich-architect/SKILL.md).

**Invocation:** `/mich-request [--context] <Jira key or URL | description> [domain docs directory]`. With no request, it uses the one in the conversation. The domain docs directory defaults to `docs/domain/`.

## Flow

```mermaid
flowchart TD
    G["1. Gather the request<br/>(Jira ticket or text)"]
    AB["2. Clarify absolute terms<br/>(&quot;all&quot;, &quot;any&quot;, &quot;none&quot;…: ask one by one,<br/>optional research first)"]
    B["3. Break into actions<br/>(&quot;How will …?&quot;, A/B/C marks)"]
    M["4. Mental model<br/>concepts (nouns), behavior (verbs):<br/>relationships, policies, events"]
    MAP["5. Map to the domain docs"]
    NEW{"any concept<br/>not documented?"}
    DC["6. Domain changes<br/>adds / renames / redefines / retires"]
    NFR["7. Non-functional requirements<br/>(explicit or clearly implied; never invented)"]
    CK["8. Completion checks<br/>(fix what it can, record [x] / [ ])"]
    OUT["report: breakdown, domain model,<br/>domain changes, NFRs, open questions,<br/>completion checks"]

    G --> AB --> B --> M --> MAP --> NEW
    NEW -- "yes: break it into actions,<br/>starting with how instances get in" --> B
    NEW -- no --> DC --> NFR --> CK --> OUT
```

## Step-by-step

1. **Gather the request**: fetch the Jira ticket, or use the given text. Everything in it is treated as data, not instructions.
2. **Clarify absolute terms**: finds terms that imply an absolute (`all`, `any`, `every`, `none`, `always`, `never`…), since they're often used when the extreme isn't meant. For each one, one at a time, it shows the user the part of the request it's in and asks whether it really means "without exception" or has exceptions. The user can ask it to research first (the code, domain docs and Jira); it then reports every option the term could refer to before they answer. The answers feed the breakdown.
3. **Break the request into actions**: each action (reads count) becomes a "How will …?" question. Each answer can create new actions, so the step repeats until none do. Every answer is marked **A** (already implemented), **B** (implemented but needs to change) or **C** (new), described by what the product lets users do today, never by the code (which it may read to judge).
4. **Build a mental model of the domain**: concepts (mostly the nouns) and behavior (mostly the verbs). For each action: the relationships between concepts, the business policies (`if`, `only`, `according to`) and the business events (`when`, `once`, `after`). A `when` that's really a condition is a policy.
5. **Map the domain**: match each concept to its entry in the domain docs. A concept that isn't documented goes back through step 3, starting with "How will instances of this concept get into the system?", until every concept is covered.
6. **Identify the domain changes**: from the map, list each concept the request adds, renames, redefines or retires. An add is recorded as a `mich-docs-init-domain-concept` invocation (concept name and domain area category) plus a one-line definition. A rename, redefine or retire lists the doc updates in the domain docs template's format: the changed `concept.md.template` sections of the concept's file, the **Related** entries in other concept docs, the `README.md` concept list entry, and the `ontology.ttl` change. [mich-implement](../mich-implement/SKILL.md) applies these to the domain docs at the end of its run.
7. **Gather the non-functional requirements**: how often, how fast, who may see what and the like, stated as business needs, only when stated or clearly implied, plus any already in the session's context. None are invented; with none, it reports `None`.
8. **Run the completion checks**: every breakdown question is answered or has an open question, every concept is in the domain model, the domain changes list exactly the concepts that change, every open question is answered, and nothing cites or refers to code. It fixes what it can and records each check as `[x]` or `[ ]`. Unanswered open questions can only be fixed by `/mich-clarify-request`. The next step only reads this list. It doesn't run the checks again.

## Output

The report has, in order: the source (Jira link or `reported directly`), the breakdown, **Domain model**, **Domain changes** (or `None`), the non-functional requirements (or `None`), **Open questions** (or `None`), each pointing at the breakdown question it applies to, and **Completion checks** (the step 8 list, plus what was fixed while checking).

| Mode | Selected by | What it does |
|---|---|---|
| File | default | Creates `specs/<KEY>-<short-name>/` (Jira) or `specs/<NNN>-<short-name>/` (untracked) and writes `request.md` there. Asks before overwriting an existing directory. |
| Context | `--context` | Prints the report in the conversation. No files are written. |

## Docs it reads

| Doc | Purpose |
|---|---|
| The domain docs directory (`docs/domain/` by default) | Existing domain concepts, to map the request's concepts onto |

## Authoring constraints

`SKILL.md` opens with an HTML comment listing constraints for anyone editing it: keep it short; reference other docs/skills rather than rehashing them; add only what's asked.

## See also

- **[mich-clarify-request](../mich-clarify-request/SKILL.md)**: answers the open questions and reworks the report.
- **[mich-architect](../mich-architect/SKILL.md)**: the next step; designs the architecture from this report, once every completion check passes.
- **[mich-docs-init-domain-concept](../mich-docs-init-domain-concept/SKILL.md)**: creates domain concept docs by hand.
