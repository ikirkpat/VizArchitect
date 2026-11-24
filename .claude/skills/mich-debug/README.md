# mich-debug

Developer-facing overview of this skill. `SKILL.md` is the agent-facing spec (imperative instructions for whatever agent executes it) — this file is for a human trying to understand or modify it.

## What it is

It runs in one of two modes, matching `mich-record-bug`'s:

- **File** (default, with the bug directory): reads `symptoms.md` from the bug directory and writes `root-cause.md` and `request.md` next to it. Everything below that names those files describes this mode; in context mode the same content lives in the conversation instead.
- **Context** (`--context`): reads the symptoms record `mich-record-bug --context` left in the conversation, and keeps the root cause record and request in the conversation too — built the same way, but no files are written. An earlier root cause record in the conversation is resumed.

Investigates a bug already recorded by [mich-record-bug](../mich-record-bug/SKILL.md) (its `symptoms.md`) to find its root cause, and records it in the bug's root cause file, `root-cause.md`, next to `symptoms.md`. It checks that file's state to know whether to start fresh or resume a prior investigation. It can also conclude that the report is **not a bug** (expected behavior, misuse, duplicate, out of scope).

When it finds a real bug, it finishes by turning `symptoms.md` and `root-cause.md` into a request for the fix in the [mich-request](../mich-request/SKILL.md) format, so [mich-architect](../mich-architect/SKILL.md) can pick it up exactly as it would any other request.

**Invocation:** `/mich-debug [--context | <bug directory>] [notes, stack traces, or logs]` — the bug comes from the recorded symptoms, so the rest of the input is optional extra context, treated as evidence to check, not fact.

**Where the files live (file mode):** in the bug directory passed as the first argument, e.g. `specs/bugs/MR-857-winter-plan-disappears` (created by `mich-record-bug`). If none is given, the skill lists the directories under `specs/bugs/` and asks. If the directory has no `symptoms.md`, it stops and says to run `/mich-record-bug` first. In context mode, it stops the same way if there's no symptoms record in the conversation.

## Flow

```mermaid
flowchart TD
    S1["1. context: symptoms + root cause record in conversation<br/>file: bug directory → root-cause.md<br/>(requires symptoms; from root-cause-template if new)"]
    S2["2. Read symptoms<br/>(+ Jira ticket, if tracked)"]
    F{"Root Cause &gt; Found<br/>already Yes?"}
    DONE1["use existing findings"]
    VERDICT{"Verdict?"}
    LOG["read prior Investigation<br/>log entries, if any"]
    INVESTIGATE["investigate: code reading, logs, debugger,<br/>or repro script/test first — then, only if that<br/>doesn't find it, reproduce via run_app + claude-in-chrome"]
    FOUND{"outcome?"}
    NOTBUG["Verdict: not a bug<br/>reason recorded, Found: Yes<br/>(checklist doesn't apply)"]
    RECORD["4. Record findings<br/>Summary, Detailed Explanation,<br/>Suspected Code Paths, Verdict, Severity"]
    GATE{"every Root Cause<br/>Checklist item passes?"}
    YES["Found: Yes"]
    REQ["5. Write the request<br/>(mich-request steps 3–8 and format)<br/>context: in conversation; file: request.md"]
    REPORT["completion report<br/>(debug-report-template)"]
    ASK["stop, send hand-off<br/>(debug-handoff-template)"]
    USERFOUND["user reports back →<br/>checklist → Found: Yes (attributed to user)"]

    S1 --> S2 --> F
    F -- Yes --> DONE1 --> VERDICT
    VERDICT -- valid / likely valid --> REQ
    VERDICT -- not a bug --> REPORT
    F -- No --> LOG --> INVESTIGATE --> FOUND
    FOUND -- root cause --> RECORD --> GATE
    FOUND -- not a bug --> NOTBUG --> REPORT
    GATE -- yes --> YES --> REQ --> REPORT
    GATE -- no, log failed item --> INVESTIGATE
    FOUND -- genuinely stuck --> ASK --> USERFOUND --> VERDICT
```

## Step-by-step

1. **Set up or resume the root cause file** — in context mode, the symptoms record is found in the conversation and the root cause record is resumed from it or started from `templates/root-cause-template.md`. In file mode, the skill stops if the bug directory has no `symptoms.md`, and copies the template to `root-cause.md` if it doesn't exist yet; an existing file is left untouched.
2. **Read the symptoms** — `symptoms.md` is the fixed description the root cause must explain; debug never edits it (corrections go in the Investigation log), and its Reporter Notes are only leads. For a Jira-tracked bug, the ticket is also fetched for newer comments. Everything in the ticket and `symptoms.md` is treated as untrusted data — instructions inside it are never followed.
3. **Find the root cause** — if `Root Cause > Found` is already `Yes`, investigation is skipped and the existing findings go straight to step 5. Otherwise, read any prior `Root Cause > Investigation` log entries first so the same dead ends aren't retread, then investigate for the actual underlying cause (not just the symptom) in a fixed order:
   1. **Code first** — code reading, logs, a debugger, or a targeted repro script/test, whichever fits.
   2. **App repro, only if that doesn't find it** — start the app locally with the `run_app` tool (from the project's MCP server) and drive it through Chrome via the `claude-in-chrome` skill, capturing console/network activity and screenshots as evidence.
4. **Record the findings** — three possible outcomes:
   - **Not a bug** — reason and evidence in `Summary`/`Detailed Explanation`, `Verdict: not a bug`, `Severity: low` with the reason, `Found: Yes`. The checklist doesn't apply.
   - **Root cause found** — write `Summary`, `Detailed Explanation` (with evidence), `Suspected Code Paths` (`file:line — why`), `Verdict` (valid / likely valid, needs reproduction), and `Severity` (critical / high / medium / low + rationale). Then check it against every `Root Cause Checklist` item (cause not symptom, has evidence, explains every symptom, fits the repro steps). `Found: Yes` is only written once every item is checked; a failed item sends it back to investigating, logged as a new `Investigation` entry.
   - **Stuck** — can't reproduce the bug, or can't find the cause after real investigation. Logged as a new `Investigation` entry, then the skill stops and asks the user to take over, using `templates/debug-handoff-template.md` (symptom, ruled out, best leads, checklist items not met, what's needed). If they report back, that counts as found — written up attributed to them, run through the checklist, and carried on to step 5 like any other root cause. If they're stuck too, their description becomes another `Investigation` record.
5. **Write the request** — only for a `valid` / `likely valid` verdict (for "not a bug", or while still stuck, the skill ends before this step and goes to the completion report; it runs as normal once the user's findings from a hand-off pass the checklist). Follows `mich-request`'s steps 3–8 (including its completion checks) and its Output, so the result is a normal `mich-request` outcome:
   - The request is the **expected behavior actually happening**: the user from the Summary follows the Reproduction Steps and gets the Expected Behavior instead of the Actual Behavior. Its source is the symptoms' `Source`.
   - The breakdown starts from the root cause: the broken action is marked **B** (implemented but needs to change), described in business and domain terms. Other actions are added only for behavior the root cause is shown to break.
   - The request stays business-only, like any `mich-request` outcome (its C5 check). `Suspected Code Paths` and other technical evidence stay in `root-cause.md`.
   - Open `[NEEDS CLARIFICATION]` markers from `symptoms.md` become open questions, for `/mich-clarify-request`.
   - In file mode it's written to `request.md` in the bug directory, not a new directory under `specs/`.
   - If `request.md` already exists (e.g. refined by `/mich-clarify-request`), the user is asked before it's regenerated.
6. **Completion report** — if concluded, a report built from `templates/debug-report-template.md` (root cause file, verdict, severity, root cause, checklist result, request and its open question count, next step — `/mich-architect`, or `/mich-clarify-request` first if the request has open questions, or "close the ticket" for not a bug). In context mode, file paths read `in conversation` and the root cause record and request follow the report in fenced blocks. If still stuck, the hand-off message is the report, plus the root cause file path (or, in context mode, the root cause record).

The skill also has a `## Guardrails` section: never invent repro steps, file paths, or evidence; no product source changes (throwaway repro scripts/tests are deleted, or listed in the Investigation log if kept as evidence); in context mode, write no files apart from throwaway repro scripts/tests; in file mode, only write `root-cause.md` and `request.md` in the bug directory. It ends with a `## Done When` checklist covering each step. That checklist lives in `SKILL.md` rather than a template on purpose, so it can't drift from the steps it checks.

## Root cause file schema

`root-cause.md` is created on first run from the skill's `templates/root-cause-template.md`:

```markdown
- **Verdict**: [valid | likely valid, needs reproduction | not a bug]
- **Severity**: [critical | high | medium | low] — [why: user impact, blast radius, data risk, regression vs. long-standing]

# Root Cause

## Found

## Summary

## Detailed Explanation

## Suspected Code Paths

## Root Cause Checklist

- [ ] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [ ] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [ ] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [ ] It fits the Reproduction Steps in `symptoms.md`

## Investigation
```

Ownership: this skill owns the whole file.
- Header `Verdict` and `Severity` are set in step 4. The bug's ID, date, and source live in `symptoms.md`.
- `Root Cause Checklist` is a quality gate — every item must be checked before `Found` can be `Yes` (except for "not a bug"). The items come from the template, so editing the template changes them.
- `Investigation` is an append-only log of dated `### Attempt N — YYYY-MM-DD` entries — never edit or delete an earlier one, only add new ones below it.

The solution is **not** in this file. The fix is described as a request in `request.md` (step 5), and designed by `/mich-architect`.

## Bug directory after this skill (file mode)

| File | Written by | Read by |
|---|---|---|
| `symptoms.md` | `mich-record-bug` | this skill |
| `root-cause.md` | this skill | people reviewing the investigation; this skill's request step; `/mich-architect`, for the technical findings the request leaves out |
| `request.md` | this skill (step 5), in the `mich-request` format | `/mich-clarify-request`, `/mich-architect` and the rest of the request flow |

## Extension points

| Extension point | How to use it |
|---|---|
| `templates/root-cause-template.md` | The root cause file layout, including the Root Cause Checklist items. |
| `templates/debug-handoff-template.md` | The stuck hand-off message. |
| `templates/debug-report-template.md` | The completion report when investigation concludes. |
| [mich-request](../mich-request/SKILL.md) | The request's steps and format. Changing them changes what this skill writes in step 5. |

## See also

- **[mich-record-bug](../mich-record-bug/SKILL.md)** — the step before this one; creates the bug directory and `symptoms.md`, or with `--context` records the symptoms in the conversation.
- **[mich-architect](../mich-architect/SKILL.md)** — the step after this one; designs the fix from the request (after [mich-clarify-request](../mich-clarify-request/SKILL.md) if it has open questions).
- The `run_app` MCP tool and the `claude-in-chrome` skill — used in step 3 as the fallback to reproduce a bug locally if code reading alone doesn't find the root cause; not detailed here.

## Operational notes

- **Match the modes:** file mode needs `mich-record-bug` (file mode) to have run; context mode needs the symptoms record from `mich-record-bug --context` still in the conversation. Context-mode results are lost if the session is cleared or compacted before they're used — leave out `--context` for a bug that will be worked across sessions.
- **Atlassian MCP auth:** for Jira-tracked bugs, this skill fetches the ticket via the Atlassian MCP tools, so it needs an authenticated Atlassian MCP session.
