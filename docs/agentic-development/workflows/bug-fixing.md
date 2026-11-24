# Bug-Fixing Workflow

How to take a bug from "someone reported it" to "it's fixed and tested" with Claude Code, using the harness's `mich-*` skills. You run a short series of slash commands. Each one writes a document into the bug's own folder, and the next command picks up from there.

**Use it for** any bug in your application: a Jira ticket (`<KEY>-###`, where `<KEY>` is your Jira project key), or something reported directly that isn't tracked in Jira.

**Prerequisites**

- Claude Code, opened at the repo root.
- A git branch for the fix.
- For Jira-tracked bugs: an authenticated Atlassian MCP session, so Claude can read the ticket.
- For bugs that need reproducing in the browser: the app and its local dependencies (database, storage, and so on), started with the `run_app` tool from the project's MCP server. Check the project's `CLAUDE.md`/`AGENTS.md` for how to set it up.

## The flow

```mermaid
flowchart LR
  RB["/mich-record-bug"] --> DB["/mich-debug"]
  DB --> CL["/mich-clarify-request<br/>(if open questions)"]
  CL --> AR["/mich-architect"]
  DB --> AR
  AR --> TK["/mich-tasks<br/>(optional)"]
  TK --> IM["/mich-implement"]
  AR --> IM

  subgraph bug["Bug-specific"]
    RB
    DB
  end
  subgraph request["Same as the request-development workflow"]
    CL
    AR
    TK
    IM
  end
```

| Step | Command | What it does | Writes |
|---|---|---|---|
| 1 | `/mich-record-bug <KEY>-###` (or a description) | Records how the bug **shows up**: summary, reproduction steps, expected vs. actual behavior. First asks what words like "all" or "any" really mean. Reads code only to research those words, and never guesses at the cause. | `specs/bugs/<KEY>-<short-name>/symptoms.md` (or `specs/bugs/NNN-<short-name>/`) |
| 2 | `/mich-debug <bug dir>` | Finds and **proves** the root cause, then turns symptoms + root cause into a request for the fix. | `root-cause.md`, `request.md` |
| 3 | `/mich-clarify-request <bug dir>` *(when there are open questions)* | Asks each open question, then reworks the whole request with the answers. | Updates `request.md` |
| 4 | `/mich-architect <bug dir>` | Designs the fix from the request and `root-cause.md`, fitted to the project's conventions. | `architecture/` |
| 5 | `/mich-tasks <bug dir>` *(optional)* | Writes the full, dependency-ordered task list up front. | `tasks.md` |
| 6 | `/mich-implement <bug dir>` | Builds the fix task by task, test-first where the project requires it, and updates the docs. | Code and test changes; `tasks.md`; `docs/` edits |

### How this relates to the request flow

The two bug skills are the bug's version of `/mich-request`. Instead of breaking a feature description into actions, they record the symptoms, prove the root cause, and then write a `request.md` in the same format `/mich-request` produces:

- The request is the **expected behavior actually happening**: the user follows the reproduction steps and gets the expected behavior instead of the actual behavior.
- The action the root cause breaks is marked **B** (built, needs to change), described in business terms. Like any request, it never cites code: the suspected code paths stay in `root-cause.md`, which `/mich-architect` reads alongside the request.
- Open `[NEEDS CLARIFICATION]` markers from the symptoms become open questions.

From there, the bug folder works like any request folder, so `/mich-clarify-request`, `/mich-architect`, `/mich-tasks`, and `/mich-implement` run exactly as they do in the [request-development workflow](request-development.md).

## Step by step

By default, each step writes its files into the bug folder, so the work can span sessions and be reviewed. Every step also works with `--context`: it reports in the conversation instead, and the next step picks it up from there (leave out the folder path too). That's handy for a quick fix done in one session, but it's lost if the session is cleared.

### 1. Record the bug — `/mich-record-bug`

```text
/mich-record-bug PROJ-123
/mich-record-bug When a user goes to log out, they get a message that says "This is an invalid logout."
```

- Creates the bug's folder:
  - `specs/bugs/<KEY>-###-<short-name>/` for a Jira ticket,
  - `specs/bugs/NNN-<short-name>/` (next number) for an untracked bug.
- Writes `symptoms.md`: Summary, Reproduction Steps, Expected Behavior, Actual Behavior, and **Reporter Notes**. Reporter Notes holds any guesses about the cause, marked unverified, so the other sections stay purely about what was observed.
- Asks you **at most 3 questions** about anything unclear (which application or component, which user role, what exactly appears on screen). If you don't know, it leaves a `[NEEDS CLARIFICATION]` marker instead of guessing.
- If a Jira ticket was recorded before, it asks whether to update the existing record.
- Ends by telling you the folder to pass to `/mich-debug`.

### 2. Debug — `/mich-debug`

```text
/mich-debug specs/bugs/001-invalid-logout-message
/mich-debug specs/bugs/001-invalid-logout-message the stack trace in our error tracker points at the order summary page
```

Pass the bug folder first; if you leave it out, it lists the folders under `specs/bugs/` and asks. Anything you add after the folder is treated as extra evidence to check.

- Reads `symptoms.md` (never edits it) and the Jira ticket, if there is one.
- Investigates **code first**: code reading, logs, and a failing test or repro script where useful. Only if that isn't enough does it start the app locally (via the `run_app` tool) and reproduce the bug in the browser.
- Writes `root-cause.md`: summary, detailed explanation with evidence, suspected code paths (`file:line — why`), verdict, severity, and an append-only investigation log.
- A root cause must pass a **4-item checklist** before it counts as found: it's a cause and not a symptom, it has evidence, it explains every symptom, and it fits the reproduction steps.
- For a real bug, it finishes by writing `request.md` (see [above](#how-this-relates-to-the-request-flow)).

Debug ends in one of three ways:

| Outcome | What you get | What to do next |
|---|---|---|
| **Root cause found** | `root-cause.md` + `request.md` | `/mich-architect` (or `/mich-clarify-request` first, if the request has open questions) |
| **Not a bug** (expected behavior, misuse, duplicate, out of scope) | `root-cause.md` with the reason; no request | Close the ticket with that reason |
| **Stuck** | A hand-off message: what was ruled out, best leads, and what it needs from you | Investigate, then tell Claude what you found. Once it passes the root cause checklist, it counts as found, credited to you, and debug carries on to write `request.md` |

### 3–6. Clarify, architect, tasks, implement

These are the same commands as the [request-development workflow](request-development.md), pointed at the bug folder:

```text
/mich-clarify-request specs/bugs/001-invalid-logout-message
/mich-architect specs/bugs/001-invalid-logout-message
/mich-tasks specs/bugs/001-invalid-logout-message
/mich-implement specs/bugs/001-invalid-logout-message
```

`/mich-architect` won't start until every completion check in the request passes (see [Completion checks and gates](request-development.md#completion-checks-and-gates)). One of them is "every open question has an answer", so run `/mich-clarify-request` first when the request has any. `/mich-tasks` is optional; without it, `/mich-implement` works out the tasks as it goes.

## What ends up in the bug folder

```text
specs/bugs/001-invalid-logout-message/
├── symptoms.md              # /mich-record-bug — how the bug shows up
├── root-cause.md            # /mich-debug — the proven cause + investigation log
├── request.md               # /mich-debug (+ /mich-clarify-request) — the fix as a request
├── architecture/            # /mich-architect
│   ├── decisions/               # one folder per architecture decision
│   ├── system-architecture.md
│   ├── <service>/
│   │   ├── class-diagram.md
│   │   ├── entity-relationship-diagram.md
│   │   ├── api-contract.md
│   │   └── flows/<action>.md
│   └── doc-changes.md
└── tasks.md                 # /mich-tasks, or written by /mich-implement as it goes
```

Commit the folder with the fix, so the PR carries the full story: what was reported, why it happened, and how it was fixed.

## Worked example

An illustrative run through the whole flow, for a bug folder like `specs/bugs/001-invalid-logout-message/`:

1. **Record:** "log out shows *This is an invalid logout.*" became `symptoms.md`. Three questions pinned it down to the affected application, every user role, and every time.
2. **Debug:** found the message in exactly one place, a stray `throw` at the top of the log-out endpoint that runs before the user is signed out. It proved the full chain from the frontend to the error handler. The request's breakdown marks "How will a user log out?" as **B**, pointing at the endpoint, and adds the two error pages that use the same log-out.
3. **Architect:** no new services or modules; the class diagram marks the endpoint `[CHANGED]` and adds a unit test, placed where the project's test conventions say.
4. **Implement:** the test was written first and failed with the exact bug message. Then the line was removed, the test passed, and the full unit suite stayed green.

## Things to know

- **Pass the bug folder to each step.** Nothing tracks an "active" folder, so each command after `/mich-record-bug` needs the folder path.
- **Debug never changes product code.** Throwaway repro scripts are deleted, or listed in the investigation log. Fixing is `/mich-implement`'s job.
- **To restart an investigation, delete `root-cause.md`** and run `/mich-debug` again. An existing file is resumed, never overwritten. Debug also asks before regenerating an existing `request.md`, since it may have been refined with `/mich-clarify-request`.
- **Not every bug needs every step.** For a truly trivial fix the full flow is a lot of paperwork, but it leaves a clear record and a regression test.

## Extending the workflow

Each skill keeps its templates in its own `templates/` folder. Edit them there:

| Template | Use it to |
|---|---|
| `mich-record-bug/templates/symptoms-template.md` | Change the `symptoms.md` layout and its checklist |
| `mich-debug/templates/root-cause-template.md` | Change the `root-cause.md` layout and the Root Cause Checklist |
| `mich-debug/templates/debug-handoff-template.md` | Change the "stuck" hand-off message |
| `mich-debug/templates/debug-report-template.md` | Change debug's completion report |

The `request.md` format comes from `/mich-request`, so changing that skill changes what debug writes too.

## Reference

- Skill details: [mich-record-bug](../../../.claude/skills/mich-record-bug/README.md), [mich-debug](../../../.claude/skills/mich-debug/README.md)
- [Request-development workflow](request-development.md): the second half of this flow
