---
name: mich-review-code-style
description: Review a change set (a pull request, a commit range, or an area of the codebase) against the application's code style conventions in docs/conventions/*code-style.md, and comment each violation on the pull request if there is one. Use when asked to check a PR, branch, commits, or folder for code style or coding-convention problems.
---

# Review: Code Style

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set> [--no-post [--out <path>]]` — see
[Arguments](../mich-review-change-set/review-procedure.md#arguments).

Dimension tag for findings and comments: `mich-review-code-style`.

## Governance

Every file matching `docs/conventions/*code-style.md`, found by globbing at run time. This skill
does not know the application's style rules; everything it checks comes from those docs. If none
exist, say so and stop — post nothing.

Each doc's intro states its scope (for example, all code in the repo, or only backend code under a
given path). Apply each doc only to the files it says it covers.

**Not this skill's job:** rules about testing in these docs (see
[Who owns which rule](../mich-review-change-set/review-procedure.md#who-owns-which-rule)) — leave them to
`mich-review-test-coverage`. Architecture, authorization, and testing docs belong to the other `mich-review-*`
skills.

## Steps

Follow the [shared review procedure](../mich-review-change-set/review-procedure.md) with these
additions.

1. **Resolve and scope** the change set (procedure steps 1–2).
2. **Load governance** (procedure step 3). For each doc, note the files it applies to, then build
   the checklist from every bullet and paragraph — style docs are mostly flat lists of rules, and
   every bullet is a rule. Sort the rules into two groups:
   - **Mechanical** — rules a text search can find candidates for (e.g. banned calls such as print
     or debug-logging statements, comment formats, indentation, banned words or patterns in
     comments). For each, write down the grep patterns that would find violations.
   - **Judgment** — rules that need the code read in context (e.g. naming, function shape and
     length, duplication, return types, comment quality, language- or layer-specific patterns).

   Do not add rules the docs don't state.
3. **Mechanical pass** over added/changed lines (area reviews: whole files) using the patterns from
   step 2, limited to the files each rule's doc covers. Every hit is only a candidate until checked
   against the rule's exact wording, including any exceptions it allows.
4. **Reading pass.** For every changed file, check each applicable judgment rule. For rules against
   duplication, search the codebase for the existing helper or infrastructure before flagging, and
   name it in the finding.
5. **Verify, write suggestions, and post or return** (procedure steps 5–7).
