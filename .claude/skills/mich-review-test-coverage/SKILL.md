---
name: mich-review-test-coverage
description: Review a change set (a pull request, a commit range, or an area of the codebase) against the application's testing conventions in docs/architecture/test-suites/ — whether changed behavior has tests at the right level, and whether the tests follow the conventions for each kind of test — and comment each violation on the pull request if there is one. Use when asked to check a PR, branch, commits, or folder for missing tests or test-convention problems.
---

# Review: Test Coverage

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set> [--no-post [--out <path>]]` — see
[Arguments](../mich-review-change-set/review-procedure.md#arguments).

Dimension tag for findings and comments: `mich-review-test-coverage`.

## Governance

**Rules** — every `*.md` file in each suite directory under `docs/architecture/test-suites/`
(skip `test-suite.template/`), found by globbing at run time. This
skill does not know how the application is tested; everything it checks comes from those docs. If
none exist, say so and stop — post nothing.

Each suite's `README.md` states which kind of test it governs (for example unit, integration, or
end-to-end) and where those tests live. Apply each suite's docs only to the tests it says it
covers.

**Also owned here** — any testing rule in another `docs/conventions/` doc that
[Who owns which rule](../mich-review-change-set/review-procedure.md#who-owns-which-rule) assigns to
`mich-review-test-coverage` (typically rules in the style docs that say *when* tests are needed).

**Not this skill's job:** whether entry points have their authorization test cases (unauthenticated,
forbidden) — `mich-review-authorization` owns that.

## Things that are not findings

- **Anything the docs say doesn't need a test**, or should be tested only at a different level (for
  example, a kind of class the docs say is covered only by integration tests). Note these exclusions
  while loading the docs.
- **Tests the docs advise against** — e.g. tests asserting that nothing else changed, when the docs
  say not to write them.
- **New test infrastructure** in a suggestion, when the docs say to reuse what exists.
- Don't start CI pipelines to check coverage without the user's approval.

## Steps

Follow the [shared review procedure](../mich-review-change-set/review-procedure.md) with these
additions.

1. **Resolve and scope** the change set, and load the docs above (procedure steps 1–3). From the
   docs, write down in your working notes:
   - each kind of test, what it is for, which tools it uses, and where its files live (folder
     layout, naming, mirroring of the source tree);
   - the rules for *when* each kind of test is required, and what level edge cases belong at;
   - the exclusions — what does not need a test;
   - the conventions each kind of test must follow.

   Do not add rules the docs don't state.
2. **List the behavior changes.** Go through the production code in the change set (not the tests)
   and list each unit of new or changed behavior — for example an endpoint, a command or query, a
   domain rule, a data-access method, an external-system adapter, a UI component or service, or a
   user-facing flow. Pure renames, moves, and formatting are not behavior changes. If the change set
   only touches tests (common for "fix the tests" PRs), there's nothing to cover — skip to step 5.
3. **Decide what tests each change needs**, using only what the docs say: which kinds of test a
   whole new feature needs versus a smaller change, which level edge cases and fine-grained rules
   belong at, and whether a user-facing flow calls for end-to-end coverage.
4. **Find the tests.** Look where the docs say each kind of test lives. Search by class, function,
   and component name too, since tests are sometimes elsewhere. For each behavior change, decide:
   covered, partly covered (e.g. the test still only asserts the old behavior), or missing.
5. **Check the tests in the change set** against the conventions for their kind — structure,
   naming, folder layout, assertion style, test data and fixtures, reuse of existing helpers and
   infrastructure, and anything else the docs require.
6. **Check that each test proves what its name says.** For every test added or changed in the
   change set, read its name, its setup and assertions, and the production code it calls. This needs
   no doc rule — a test that doesn't prove its name is a defect in any suite. It's a finding when:
   - the name promises a case or effect the test never checks (e.g. "start or save" but only start
     is sent; "can end X" but only the status code is asserted);
   - the assertion would pass for another reason (e.g. a 403 the caller gets anyway without the setup
     the name describes; a "not shown" check on a label the UI never renders);
   - the setup doesn't create the state the name describes (e.g. "in a view-only session" without
     marking the session view-only).

   Suggest a tighter assertion, a paired control case, or a rename.
7. **Verify, write suggestions, and post or return** (procedure steps 5–7). For a missing test, the
   suggestion should name the test file path (following the docs' layout rule or the nearest
   precedent), the scenarios to cover, and the existing helpers or fixtures to reuse. A missing-test
   finding with no single changed line to anchor on goes on the production method's signature line,
   or in the review body if that line isn't in the diff.
