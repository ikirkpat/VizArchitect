# mich-architect

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

The second design step of the request flow. It takes the outcome of [mich-request](../mich-request/SKILL.md) (the action breakdown, domain model, domain changes and non-functional requirements) and designs the architecture that builds it: services, then modules, then classes/interfaces/functions, with their dependencies, fitted to the project's established conventions.

It doesn't break the request down or model the domain itself. `mich-request` does that, so the domain is worked out once and every later step reads it from the same place.

**Invocation:** `/mich-architect [--context] [spec directory]`. With no directory, it plans from the `mich-request` report already in the conversation.

**Bug fixes:** when the request came from [mich-debug](../mich-debug/SKILL.md), it also reads the root cause record (`root-cause.md` next to `request.md`, or the record in the conversation). The request is business-only, so that's where the technical findings live, and the fix is designed to remove the root cause, starting from its `Suspected Code Paths`.

**Gate:** every item in the `mich-request` outcome's **Completion checks** section must be checked. It reads the list but doesn't run the checks again. If one isn't checked, it stops and points to [mich-clarify-request](../mich-clarify-request/SKILL.md).

## Flow

```mermaid
flowchart TD
    IN["mich-request outcome<br/>(spec directory or conversation)"]
    GATE{"every request<br/>completion check [x]?"}
    STOP["stop: run /mich-clarify-request"]
    D["1. Design: services → modules →<br/>classes/interfaces/functions"]
    FIND["2. Find decisions: several valid options,<br/>or none that follows the conventions"]
    WRITE["write each one up<br/>(question + one write-up per option)"]
    HEADLESS{"user present?"}
    ASK["ask one at a time<br/>(recommended first, or Decide later)"]
    PICK["pick the recommended option;<br/>record a convention exception if it breaks one"]
    REC["record decisions;<br/>finish the design from the chosen options"]
    CK["3. Completion checks<br/>(fix what it can, record [x] / [ ])"]
    OUT{"--context?"}
    CTX["artifacts in the conversation"]
    FILE["architecture/ (with decisions/)<br/>in the spec directory"]

    IN --> GATE
    GATE -- no --> STOP
    GATE -- yes --> D --> FIND --> WRITE --> HEADLESS
    HEADLESS -- yes --> ASK --> REC
    HEADLESS -- "no (headless)" --> PICK --> REC
    REC --> CK --> OUT
    OUT -- yes --> CTX
    OUT -- no --> FILE
```

## Architecture decisions

[decisions.md](decisions.md) holds the rules. A **decision** is an architectural choice where either the conventions allow more than one valid option, or no feasible option follows them. A choice with exactly one valid option is simply designed.

- **Every decision is written up**, in both modes and even when headless: a question (what it solves, what's fixed either way, why it matters, the options and a recommendation), plus one write-up per option with its changes, API contract change, trade-offs and diagrams.
- **The user is asked one at a time**, with the recommended option first and a "Decide later" choice. They can amend an option.
- **Headless**, it picks the recommended option. If that breaks a convention, it records the exception in the conventions docs.
- **The design is finished from the chosen options only.** A deferred decision keeps its actions out of the main artifacts and fails completion check C6, which blocks `/mich-tasks` and `/mich-implement`.
- A product question isn't a decision. It goes back to the request as an open question, for `/mich-clarify-request`.

## Completion checks

Step 3 checks its own outcome: every action has a flow, every concept is in a diagram, every endpoint is in an API contract (and the reverse), every needed `docs/architecture/` change is listed, the design follows the conventions except where a decision chose otherwise, and no decision is deferred. It fixes what it can and records each check as `[x]` or `[ ]` in the system architecture artifact. `/mich-tasks` and `/mich-implement` only read that list.

## Output

| Artifact | Form |
|---|---|
| System architecture | One Mermaid flowchart of the services involved and how they interact, then the **Decisions** table and the **Completion checks** |
| Decision write-ups | Per decision, the question and one write-up per option (see [Architecture decisions](#architecture-decisions)) |
| Class diagram, per changed service | One `classDiagram` merging every action in the service; interfaces, not concrete adapters |
| Entity relationship diagram, per changed service | One `erDiagram` of the tables the service's actions touch (omitted if none) |
| API contract, per changed service | Each endpoint added, changed or removed: method and route, request shape, response shape per status, error statuses (omitted if no endpoint changes) |
| Flow chart, per action | A `flowchart` from the caller through each layer to the data store or external API, grouped by layer |
| Architecture doc changes | For a new service, module or test suite, the `mich-docs-init-*` skill invocation that creates its docs. For a changed or removed one, the changed sections of each `docs/architecture/` file, in that file's template format |

Everything new, changed or removed is marked (`[NEW]`, `[CHANGED]`, `[REMOVED]`). [mich-implement](../mich-implement/SKILL.md) applies the architecture doc changes at the end of its run.

| Mode | Selected by | What it does |
|---|---|---|
| Context | `--context` | Prints the decision write-ups and the artifacts in the conversation. No files are written. |
| File | default | Writes, under `architecture/` in the spec directory: `decisions/<question>/` (`question.md` and one file per option), `system-architecture.md`, and per service `class-diagram.md`, `entity-relationship-diagram.md`, `api-contract.md`, `flows/<action>.md`, plus `doc-changes.md`. |

The only other files it may change are the conventions docs (a headless exception) and the `mich-request` outcome (a product question that comes up while designing).

## Docs it reads

| Doc | Purpose |
|---|---|
| `docs/architecture/` | The current services, components, modules and test suites the design must fit |
| `docs/conventions/` | The conventions the design should follow; updated only for a headless exception |
| The existing code behind actions marked A or B | What's already there to reuse, extend or change. It shows what exists, not what's allowed: the docs above still decide that |

## Authoring constraints

`SKILL.md` opens with an HTML comment listing constraints for anyone editing it: keep it short; reference other docs/skills rather than rehashing them; add only what's asked; keep it project-agnostic.

## See also

- **[mich-request](../mich-request/SKILL.md)**: the step before; produces the breakdown and domain model this skill designs from.
- **[mich-tasks](../mich-tasks/SKILL.md)** (optional) and **[mich-implement](../mich-implement/SKILL.md)**: the steps after.
- **[mich-review-code-architecture](../mich-review-code-architecture/SKILL.md)**: reviews code against the same architecture docs this skill designs to.
