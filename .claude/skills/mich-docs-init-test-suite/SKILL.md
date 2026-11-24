---
name: mich-docs-init-test-suite
description: Generates the docs for one test suite (e.g. unit, endpoint/integration, end-to-end) — what the tests protect against, their granularity, how a test is structured, the framework, how setup, execution, and assertions are written, naming and organization, the test infrastructure, test-specific code style, and how to run them — by copying docs/architecture/test-suites/test-suite.template/ to docs/architecture/test-suites/<suite>/ and filling it in, then lists the suite in docs/architecture/test-suites/README.md. Takes either a path to a set of existing tests to discover the suite from, or a description of the suite from the user. Use when documenting a kind of test for the first time.
argument-hint: "<path to a set of tests> | <description of the test suite>"
metadata:
  author: "MiCH Development"
user-invocable: true
disable-model-invocation: false
---

# Mich Docs Init: Test Suite

Write the docs for one test suite in this repo, so that someone writing that kind of test knows
what it's for, how much it covers, how to write and organize it, what framework and
infrastructure to use, the code style specific to it, and how to run it. Then list the suite in
the test suites index. Don't skip steps.

A **test suite** here is one kind of test, set apart by how much of the system one test covers
and what it runs against, sharing a framework, a structure, infrastructure, and a way of being
run (e.g. backend unit tests, endpoint tests, end-to-end tests).

## User Input

```text
$ARGUMENTS
```

The input **MUST** be one of:

- **A path to a set of tests** — a directory or file of existing tests of one kind, relative to
  the repository root or absolute, e.g. `Tests/EndpointTests` or `src/App/EndToEndTests`. The
  conventions are discovered from these tests. If the path doesn't exist, stop and say so.
- **A description of the suite** — the user's own account of a kind of test, e.g. "unit tests
  for the frontend, written in Vitest, one file beside each component, with every API call
  mocked". Use this when the tests don't exist yet or the user wants to set the conventions
  themselves. The conventions come from the description, checked against whatever the repo
  already has.

The input may include both. If it's empty, **stop and ask for one**. Don't infer the tests from
the conversation, the open file, or the repository layout, and don't suggest a guess.

## The Template

The suite's docs start from the template folder
`docs/architecture/test-suites/test-suite.template/`, which holds five templates:

| Template | Becomes |
|---|---|
| `README.md.template` | `README.md` — where the suite's code lives, the command that runs it, and the contents |
| `description.md.template` | `description.md` — Purpose, Granularity and When to use: what the tests exist to prove, what they're not for, how much one test covers, and when an agent should create new tests in this suite |
| `architecture.md.template` | `architecture.md` — Test structure, Framework, Setup, Execution, Assertion, Naming and organization, and Test infrastructure |
| `code-style.md.template` | `code-style.md` — code conventions specific to these tests that the `docs/conventions/*code-style.md` docs don't already cover |
| `usage.md.template` | `usage.md` — how to run the tests, and what must be running alongside them |

A template is Markdown with placeholders wrapped in double curly braces, `{{like this}}`.
Everything outside double braces is **static content**: copy it through exactly as written. A
placeholder is **a prompt, not a value**: it says what to write in that spot. Text inside
`(ex. ...)` is an example from another project; never copy it unless it's true for this suite.
Replace every placeholder, including any `(ex. ...)` text, and leave no prompt text behind.

If `docs/architecture/test-suites/test-suite.template/` doesn't exist, stop and say that the test
suite template is missing from the project's docs.

## Rules

- **Only state what you verified or were told.** With a path, every convention, name, path,
  helper, and command must come from something you read in the tests, their project, or the
  repo's config. With a description, the conventions come from the description, and every name,
  path, helper, and command you add from the repo must be real. Don't fill a gap with what tests
  of this kind usually look like elsewhere.
- **A convention is a pattern the tests repeat**, not one instance of it, and not what a general
  convention doc says the tests *should* do. Read several tests before calling something a
  convention.
- **Show the evidence.** Point to a real test file that follows each convention, or quote a short
  snippet from one. With a description and no tests yet, write the snippets as the description
  implies and say they're illustrative.
- **Explain why, when you know why.** Take the reason for a rule from the description, comments,
  READMEs, specs, ADRs, or existing docs. If you can't find one, state the rule without inventing
  a reason.
- **Inconsistencies are findings, not conventions.** When the tests follow a pattern in some
  places and break it in others, document the pattern they mostly follow and record the
  inconsistency as an open question (see step 5). When a description contradicts the existing
  tests, document the description and record the contradiction.
- **Don't repeat the general code style.** `code-style.md` holds only what the
  `docs/conventions/*code-style.md` docs don't already say. Structure, naming, and organization
  of tests belong in `architecture.md`, not `code-style.md`.
- **When to use comes only from the user.** Always ask the user when an agent should create new
  tests in this suite (see step 4), even if the input description seems to answer it. Never work
  it out from the tests, the code, or other docs, and never fill it in with your own judgment.
- **If you can't determine something**, write `TBD` with a short note on what's missing and
  where it would be found, or what to ask the user.
- **Don't edit source code, tests, or the templates.** Only write and edit the docs named below.

## Steps

### 1. Read the existing docs

Read whatever exists under `docs/architecture/test-suites/`: `README.md`, every file in
`test-suite.template/`, and every existing suite directory. Read every
`docs/conventions/*code-style.md` doc and `docs/conventions/README.md`. Also read the project's
`CLAUDE.md`/`AGENTS.md`, and skim `docs/architecture/` for the services and data stores the
tests might need running.

From these, note:
- the suites already documented, and how this one differs from each, so the docs can point to
  each other where their responsibilities meet;
- what each template placeholder asks for;
- the general code style conventions that still apply to the tests, so `code-style.md` can link
  them and cover only what's specific to this suite.

### 2. Identify the suite

Work out the suite's name. Use the name the repo itself gives these tests (its project, folder,
or suite name, e.g. `EndpointTests` → Endpoint Tests), or the name in the description. If the
repo's name differs from the common one (e.g. its "endpoint tests" are integration tests), note
both. If you can't tell what to call it, ask.

Work out the suite's directory name: the suite name in kebab-case, e.g. Endpoint Tests →
`endpoint-tests`. If `docs/architecture/test-suites/<name>/` already exists, stop and ask whether
to overwrite it.

If the path holds more than one kind of test (e.g. unit and integration tests side by side),
stop, say what kinds you found, and ask which one to document. Document one suite per run.

### 3. Investigate the tests

With a path, read the tests broadly enough to see their patterns, not just one file. With a
description, read whatever the repo already has that the description touches (the test project,
fixtures, CI config, the code under test) so the docs name real paths and commands.

1. **Project and framework** — the test project or package file, the test framework and
   assertion, mocking, and fixture libraries, with versions.
2. **Purpose** — what the tests exercise and what failures they'd catch: logic branches,
   wiring between layers, authorization, serialization, UI journeys. Note what they deliberately
   leave to another suite.
3. **Granularity** — the unit under test, which parts are real and which are mocked or faked,
   and how many tests a unit typically has.
4. **Structure** — read several tests of each shape and note how setup, execution, and
   assertions are written and marked (Given / When / Then, Arrange / Act / Assert), how data is
   seeded, how the current user is set, and what assertions check (return values, responses,
   persisted state, mock calls, the page).
5. **Naming and organization** — how the folder layout maps to the code under test, and how
   files, classes or suites, and test methods are named.
6. **Infrastructure** — shared fixtures, base classes, builders, fakes, mocked third-party
   services, and helper files, and where feature-specific helpers live.
7. **Code style** — conventions in the test code that the general code style docs don't cover,
   or that deliberately differ from them for tests: naming of variables and helpers, how test
   data values are written, language features used or avoided.
8. **Running** — the commands to run the suite, one file, and one test (from the project file,
   `package.json` scripts, README, or CI config), where CI runs them, and everything that must be
   running alongside them (a database, a cache, a container, the app itself, a browser) and who
   starts it. Note any environment problem the repo records whose error doesn't name its cause.

### 4. Write the suite's docs

1. Copy `docs/architecture/test-suites/test-suite.template/` to
   `docs/architecture/test-suites/<name>/`, and drop the `.template` extension from each file
   (`README.md.template` → `README.md`, and so on).
2. Fill in every placeholder in each copied file from what you found in steps 1–3, following
   [The Template](#the-template). In `description.md`'s Purpose, link the READMEs of the suites
   that cover what this one doesn't.
3. **Ask the user for When to use.** Ask: "When should an agent create new tests in
   <Suite name>? For example, what kinds of changes call for a new test here, and when should a
   test go in another suite instead?" Don't offer a draft answer or suggest options. Wait for
   the reply, and write `description.md`'s When to use section from it, in the user's meaning:
   tidy the wording, but don't add, drop, or reinterpret anything. If the reply is unclear or
   contradicts itself, ask again rather than guessing. If you're running where nobody can
   answer, write `TBD (ask the user when new tests belong in this suite)` instead.

### 5. Update the other docs

Only touch what concerns this suite, and keep each file's existing static text and formatting. If
a file doesn't exist, skip it and say so in the report.

- **`docs/architecture/test-suites/README.md`** — add a bullet to the Suites list:
  `- [<Suite name>](<name>/README.md) — <what one test covers>, in <where the tests live, in backticks>.`
  If the repo's name for the suite differs from the common one, say what it's the repo's version
  of. Keep the list ordered from the smallest granularity to the largest (unit before
  integration before end-to-end), and don't list `test-suite.template`.
- **Other suites' docs** — where an existing suite's `description.md` says another kind of test
  covers something and this is that kind, link the new suite's README there. Don't otherwise
  change them.
- **`docs/architecture/README.md`** — if it lists the test suites individually, add the new one
  there too.
- **`docs/architecture/open-questions.md`** — add a bullet for each inconsistency or unresolved
  finding, naming the suite and the files involved.

### 6. Check your work

- No `{{...}}` placeholders or `(ex. ...)` examples are left in any of the suite's docs, and the
  static content matches the templates.
- The When to use section says only what the user told you, or is `TBD` if nobody could answer.
- Every convention is one the tests repeat or the description states, and each points to a real
  file, quotes real code, or is marked illustrative.
- `code-style.md` repeats nothing from the `docs/conventions/*code-style.md` docs.
- Every path, helper, and command named is real. Run the command for one test if it's cheap and
  needs nothing extra running; otherwise say in the report that it wasn't run.
- Relative links resolve, and the new suite is listed in `docs/architecture/test-suites/README.md`.

## Report

Reply with:
- the files you created and updated;
- each `TBD` you left and what would resolve it;
- the open questions you recorded, one line each;
- whether you ran the tests, and what happened.
