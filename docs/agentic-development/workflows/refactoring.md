# Refactoring Workflow

How to take a refactor (a change to how the code is structured, not to what the product does) from a Jira ticket or a description to built, tested code with the harness's `mich-*` skills.

**Use it for** restructuring code: splitting or merging services, modules or classes, moving to a new pattern or framework, cleaning up a messy area. A refactor's one functional requirement is that **no behavior changes**. If you want the product to do something new or different, use the [request-development workflow](request-development.md). If something works wrong, use the [bug-fixing workflow](bug-fixing.md).

**Prerequisites**

- Claude Code, opened at the repo root.
- A git branch for the work.
- For Jira-tracked refactors: an authenticated Atlassian MCP session, so Claude can read the ticket.

## The flow

```mermaid
flowchart LR
  RR["/mich-request-refactor"] -- "runs it automatically<br/>when every check passes" --> AR["/mich-architect"]
  RR -- "open questions" --> CL["/mich-clarify-request"]
  CL --> AR
  AR --> TK["/mich-tasks<br/>(optional)"]
  TK --> IM["/mich-implement"]
  AR --> IM

  subgraph refactor["Refactor-specific"]
    RR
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
| 1 | `/mich-request-refactor <KEY>-### \| description` | States the refactor goal, breaks down the behavior that must stay the same, asks you to approve or reject each behavior change the refactor would cause, and gathers non-functional requirements. Then runs `/mich-architect` itself, if every check passes. | `specs/<KEY>-<short-name>/request.md` (or `specs/NNN-<short-name>/`) |
| 2 | `/mich-clarify-request <spec dir>` *(when there are open questions)* | Asks each open question, including any behavior change you haven't approved or rejected yet, then reworks the request. | Updates `request.md` |
| 3 | `/mich-architect <spec dir>` | Designs the new structure, keeping every behavior you didn't approve changing. Runs automatically from step 1 when nothing is open. | `architecture/` (with `decisions/`) |
| 4 | `/mich-tasks <spec dir>` *(optional)* | Writes the full task list up front. | `tasks.md` |
| 5 | `/mich-implement <spec dir>` | Builds it task by task, and updates the docs. | Code and test changes; `tasks.md`; `docs/` edits |

Every step also works with `--context`, as in the [request-development workflow](request-development.md).

## How this relates to the request flow

`/mich-request-refactor` is the refactor's version of `/mich-request`. It writes a `request.md` in the same format, with two extra sections:

- **Refactor goal**: what changes in the code's structure, and why. It's the only part of the request allowed to name code, since a refactor is about code.
- **Behavior changes**: each change the refactor would cause, marked `Approved` or `Rejected (keep current behavior)`.

Its breakdown lists the actions in the part of the product being refactored. They're all marked **A** (already built), since they must keep working the same. Only an approved behavior change marks an action **B**.

From there, the spec folder works like any request folder.

## Behavior changes

| What happens | What the skill does |
|---|---|
| You ask for a behavior change (a new feature, a changed feature, a bug fix) | It stops and writes nothing. Use `/mich-request` or `/mich-record-bug` instead. |
| The refactor's approach would change behavior (for example, a save that now finishes in the background) | It explains the change and asks you. **Approve** it to let the refactor change that behavior. **Reject** it, and the architect must find an approach that keeps today's behavior. |
| You don't answer | The change becomes an open question. `/mich-architect` won't run until you answer it with `/mich-clarify-request`. |

The request's completion checks include a **behavior gate**: every behavior change is approved or rejected, and nothing changes behavior without your approval. `/mich-request-refactor` only hands off to `/mich-architect` once it passes, along with the other checks.

## Step by step

### 1. Request the refactor: `/mich-request-refactor`

```text
/mich-request-refactor PROJ-123
/mich-request-refactor Move the report generation out of the web app into its own background worker
```

- Asks what words like "all" or "every" really mean, as `/mich-request` does.
- Reads the code the refactor touches to find the behavior to keep and the changes it would cause, but describes them in business terms.
- Non-functional requirements (how often, how fast, who may see what) are gathered exactly as `/mich-request` does. Many refactors are driven by one, such as speed, so state it in the request.
- If every check passes, it goes straight on to `/mich-architect`. Otherwise it lists what's failing and tells you to run `/mich-clarify-request`.

### 2–5. Clarify, architect, tasks, implement

The same commands as the [request-development workflow](request-development.md), pointed at the spec folder. `/mich-implement` builds test-first, so the existing tests are what prove the behavior stayed the same.

## Reference

- Skill details: [mich-request-refactor](../../../.claude/skills/mich-request-refactor/README.md)
- [Request-development workflow](request-development.md): the rest of this flow
