# Architecture Decisions

How `mich-architect` step 2 finds, writes up, asks about and records architecture decisions.

## 1. What is a decision

An **architectural choice** is any choice about the structure of the code or the system, not only
data flow. For example:

- where logic or a rule lives (which layer, project, or feature folder);
- how data flows, and what the interface between layers or components is (ports, DTOs, response
  shapes, events);
- the shape of an endpoint (a new route or extending an existing one, what it carries);
- how data is stored (a new table or column, the schema shape, the migration approach);
- whether to reuse or extend an existing abstraction, or add a new one;
- how frontend code is organized and shared (components, hooks, view models, styling);
- integration and runtime patterns (sync or background job, caching, retries, how an external
  system is called);
- how something is made testable (what is mocked, which test tier covers it).

Judge which options are valid from `docs/conventions/` and `docs/architecture/` only. A choice is
a **decision** when either:

- **Several valid options**: the conventions allow more than one way to do it.
- **No valid option**: no feasible way to do it follows the conventions. The options are the
  feasible ways. Each names the convention it breaks, and the recommendation is the one that
  breaks the least.

A choice with exactly one valid option isn't a decision: design it as normal.

A product or behavior question (what the user sees, wording, scope) isn't a decision. Add it to
the `mich-request` outcome's **Open questions**, uncheck its completion check C4, stop, and tell
the user to run `/mich-clarify-request`.

If there are no decisions, say so in one line and carry on.

## 2. Write each decision up

Write up every decision, in both modes and whether or not a user is present. Number them D1, D2, …
in the order you'll ask them. Use kebab-case short names.

**Question** (`architecture/decisions/<question-short-name>/question.md`), in this order:

1. `# D<n>: <the question in plain words>`
2. **What this decision is solving**: the need, plus a table of the current state with `file:line`
   references.
3. What's fixed no matter which option is picked, to keep the question narrow.
4. **The question**, as a quoted sentence.
5. **Why it matters**: what's at stake, citing the convention or architecture doc that applies.
   For a no-valid-option decision, say why no option can follow the conventions.
6. **Options**: a table of option, file, one-line summary, and (for a no-valid-option decision)
   the convention it breaks.
7. **Recommendation**: which option and why, in two or three sentences, plus when another option
   would be the better choice.

**Option** (`architecture/decisions/<question-short-name>/<option-short-name>.md`), one per option. It holds
what the main artifacts would hold if that option were picked:

- a **changes table**: the files per layer and what changes in each;
- the **API contract change**, if any (in the API contract's form);
- **trade-offs**, with ✅ for gains and ⚠️ for costs;
- for each action the option touches, a class diagram and a flow chart, plus an ER diagram if it
  touches the database, in the main artifacts' form. If the choice doesn't map to an action (e.g.
  a test-tier or code-organization choice), show its shape another way, such as a folder tree or
  a short example.

**Context mode:** print each write-up in the conversation. **File mode:** write the files above in
the spec directory, under `architecture/`.

## 3. Ask

After every decision is written up, ask them **one at a time**, in order:

- Before each, say in one or two sentences what is fixed no matter which option is picked, and
  point to its write-up.
- Offer the options with the recommended one first, marked "(Recommended)". Always add **"Decide
  later"**.
- The user may **amend** an option ("A, but …"). Record it as `Decided: <option>, amended`, apply
  your reading of the amendment, and say how you read it so they can correct you.
- If the user wants to clarify something first, answer, then ask the same question again.

**Headless** (no user to ask): don't ask. Pick the recommended option for each decision and record
it as `Decided: <option> (headless, recommended)`. If that option breaks a convention, update the
conventions docs to record it as an exception to the convention (not a new convention).

## 4. Record

- Add a `## Decision (<date>)` section at the top of the question, naming the option and any
  amendment, or `Deferred`. Keep the option write-ups as the record of what was considered.
- Keep a **Decisions** table in the system architecture artifact: ID, question, link to the
  write-up, and status (`Decided: <option>`, `Decided: <option>, amended`,
  `Decided: <option> (headless, recommended)`, or `Deferred`).
- Build the main artifacts from the chosen options only, edited to match any amendment. Leave the
  actions a deferred decision affects out of them. Their designs stay in the option write-ups
  until it's decided.

## 5. Re-running

If decisions already exist (from an earlier run in the conversation, or `architecture/decisions/`
in the spec directory), keep the decided ones and their write-ups. Ask only the deferred ones and any new ones.
