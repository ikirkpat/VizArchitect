# Request Development Workflow

How to take a request (a feature, story, or change) from a Jira ticket or a description to built, tested code with the harness's `mich-*` skills. It breaks the request into the actions it needs, models the domain behind them, and designs the architecture before building it.

**Use it for** new features and changes to existing ones. For bugs, use the [bug-fixing workflow](bug-fixing.md): it replaces `/mich-request` with `/mich-record-bug` and `/mich-debug`, then joins this flow at `/mich-clarify-request`. For refactors, use the [refactoring workflow](refactoring.md): it replaces `/mich-request` with `/mich-request-refactor`.

**Prerequisites**

- Claude Code, opened at the repo root.
- A git branch for the work.
- For Jira-tracked requests: an authenticated Atlassian MCP session, so Claude can read the ticket.

## The flow

```mermaid
flowchart LR
  RQ["/mich-request"] --> CL["/mich-clarify-request<br/>(if open questions)"]
  CL --> AR["/mich-architect"]
  RQ --> AR
  AR --> TK["/mich-tasks<br/>(optional)"]
  TK --> IM["/mich-implement"]
  AR --> IM
```

| Step | Command | What it does | Writes |
|---|---|---|---|
| 1 | `/mich-request <KEY>-### \| description` | Breaks the request into "How will …?" actions, models and maps its domain, lists the domain changes, and gathers non-functional requirements and open questions. | `specs/<KEY>-<short-name>/request.md` (or `specs/NNN-<short-name>/`) |
| 2 | `/mich-clarify-request <spec dir>` *(when there are open questions)* | Asks each open question, then reworks the whole request with the answers. Repeats until none are left. | Updates `request.md` |
| 3 | `/mich-architect <spec dir>` | Reads the existing code behind already-built actions, then designs the services, modules and classes, fitted to the project's conventions. Writes up each architecture decision and asks you about it. | `architecture/` (with `decisions/`) |
| 4 | `/mich-tasks <spec dir>` *(optional)* | Writes the full, dependency-ordered, test-first task list up front, one phase per action. | `tasks.md` |
| 5 | `/mich-implement <spec dir>` | Builds it test-first, task by task, checking each off. Without `tasks.md`, it writes each task just before doing it. Ends by updating `docs/architecture/` and `docs/domain/`. | Code and test changes; `tasks.md`; `docs/` edits |

Every step also works with `--context`: it reports in the conversation instead of writing files, and the next step picks it up from there (leave out the spec directory too). That's handy for a quick change done in one session, but it's lost if the session is cleared.

## Completion checks and gates

Steps 1, 3 and 4 each end by checking their own output against what they were given, for example "every action has a flow chart" or "every endpoint has a task". When a check fails, the step fixes its output and checks again. The result goes at the end of the output as a **Completion checks** list, each item `[x]` (passes) or `[ ]` (still fails).

The next step doesn't repeat those checks. It only reads the list, and won't start while an item is unchecked:

| Step | Reads the completion checks of | If one fails |
|---|---|---|
| `/mich-architect` | the request (`request.md`) | Run `/mich-clarify-request` |
| `/mich-request-refactor`, before it runs `/mich-architect` | its own request, including the behavior gate | Run `/mich-clarify-request`, then `/mich-architect` |
| `/mich-tasks` | the architecture (`architecture/system-architecture.md`) | Run `/mich-architect` again |
| `/mich-implement`, with `tasks.md` | the task list (`tasks.md`) | Run `/mich-tasks` again |
| `/mich-implement`, without `tasks.md` | the architecture | Run `/mich-architect` again |

Some checks need you: the request's "every open question has an answer", and the architecture's "no decision is deferred".

## Step by step

### 1. Request: `/mich-request`

```text
/mich-request PROJ-123
/mich-request Let district admins hide duplicate classes, and restore them later
```

- Each action becomes a question ("How will badges get associated with students?") with an answer marked **A** (already built), **B** (built, needs to change) or **C** (new).
- The **Domain model** lists each concept (documented or new) and, per action, its relationships, business policies and business events.
- The **Domain changes** list each concept the request adds, renames, redefines or retires. A new concept is recorded as a `/mich-docs-init-domain-concept` command; a changed one lists its doc updates in the `docs/domain/` template's format. `/mich-implement` applies these to `docs/domain/` at the end.
- Non-functional requirements are only recorded when the request states or clearly implies them, as business needs.
- It may read the code to understand the product, but the request stays in business and domain terms: it never cites code or says which parts of the codebase are involved. That's left to `/mich-architect`.

### 2. Clarify: `/mich-clarify-request` *(when needed)*

Run it when the request has open questions, or to fold in feedback (`/mich-clarify-request <spec dir> <feedback>`). It asks the questions one at a time and reruns the breakdown with your answers, which can change the domain model and domain changes too. It also reruns the request's completion checks.

### 3. Architect: `/mich-architect`

Produces a system architecture diagram; per changed service, a class diagram, an entity relationship diagram, an API contract for the endpoints it adds, changes or removes, and a flow chart per action; and the architecture doc changes. A new service, module or test suite is recorded as the `/mich-docs-init-*` command that documents it; a changed one lists its doc updates in the `docs/architecture/` templates' format. Everything new, changed or removed is marked `[NEW]`, `[CHANGED]` or `[REMOVED]`.

**Architecture decisions.** When the conventions allow more than one valid way to do something, or when no feasible way follows them, it's a decision:

- It writes each one up: the question, what's fixed either way, why it matters, the options (each with its changes, trade-offs and diagrams), and a recommendation.
- It asks you one at a time, with the recommended option first. You can pick one, amend one ("A, but …"), or choose **Decide later**.
- It finishes the design from your choices. A deferred decision keeps its actions out of the design and blocks the next steps until you run `/mich-architect` again and decide it.
- In a headless run, it picks the recommended option and records that it did.

### 4. Tasks: `/mich-tasks` *(optional)*

Run it when you want to see or edit the whole task list before any code is written. Skip it to let `/mich-implement` work out the tasks as it goes.

### 5. Implement: `/mich-implement`

- Loads the conventions (`/mich-write-code`), and follows test-driven development for every change to behavior: a failing test (`RED:`), then the code (`GREEN:`), then a refactor.
- **With `tasks.md`**: works through it in order. If every task is already checked off (for example, after review feedback), it first compares the code with the design and adds tasks for what's missing.
- **Without `tasks.md`**: creates an empty one, then repeats: decide the next task, write it, do it, check it off. You still end up with a checklist of what was done.
- Won't stop until every task is checked off. If it needs a decision only you can make, it pauses and asks.
- Finishes by running the full test suite, applying the planned doc changes to `docs/architecture/` and `docs/domain/` (running the `/mich-docs-init-*` commands for anything new), and recording the task list's completion checks.

The doc changes are planned in steps 1 and 3, but only applied here, once the code is built. If you abandon an implement run partway, the docs aren't updated. Run `/mich-implement` again to finish it.

## What ends up in the request folder

```text
specs/PROJ-123-hide-duplicate-classes/
├── request.md               # /mich-request (+ /mich-clarify-request)
├── architecture/            # /mich-architect
│   ├── decisions/               # one folder per architecture decision
│   │   └── <question>/
│   │       ├── question.md
│   │       └── <option>.md
│   ├── system-architecture.md   # incl. the decisions table and completion checks
│   ├── <service>/
│   │   ├── class-diagram.md
│   │   ├── entity-relationship-diagram.md
│   │   ├── api-contract.md
│   │   └── flows/<action>.md
│   └── doc-changes.md
└── tasks.md                 # /mich-tasks, or written by /mich-implement as it goes
```

Commit the folder with the change, so reviewers can see the reasoning behind the code.

## Reference

- Each skill's `README.md` in `.claude/skills/mich-*/`: how the skill works, for changing it
