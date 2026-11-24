---
name: mich-write-code
description: Loads the application's code conventions before any code is written — every component conventions doc (docs/architecture/components/*/conventions.md), every module doc (docs/architecture/modules/*.md), and every code-style doc (docs/conventions/*code-style.md) — and uses them to set the style, organization, and layout of the code about to be written. Use whenever code is about to be written or changed, including implementing a task or story, fixing a bug, refactoring, or writing tests.
---

# Write Code

## User Input

```text
$ARGUMENTS
```

Optional: what is about to be written (e.g. a task ID, a file, or a short description). If it's
empty, use the task already in progress.

## Governance

Every file in these three sets, found by globbing at run time. This skill does not know the
application's conventions; everything it applies comes from these docs.

| Set | Glob | Skip |
|---|---|---|
| Component conventions | `docs/architecture/components/*/conventions.md` | `component.template/` |
| Module conventions | `docs/architecture/modules/*.md` | `README.md`, `*.template` |
| Code style | `docs/conventions/*code-style.md` | `*.template` |

Read the current version of each file every time. Don't rely on an earlier read in the session;
these docs change.

If none of the three sets has any files, say so and carry on writing the code by matching the
code around it.

**Not this skill's job:** testing rules (`docs/architecture/test-suites/`) and authorization rules
(`docs/architecture/components/*/authorization.md`). Follow those too when the code touches them,
but they are owned by the `test-driven-development` skill and the `mich-review-test-coverage` and
`mich-review-authorization` skills.

## Steps

1. **Find the docs.** Glob the three sets above and list the files found.
2. **Load every doc.** Read each one in full.
3. **Work out which rules apply.** Each doc says what it covers in its title or intro:
   - A component's `conventions.md` covers the code of that component (its `README.md` in the same
     folder says where that code lives).
   - A module doc covers the code of that module.
   - A code-style doc states its own scope, such as all code in the repo, one language, or one
     path.

   Match those scopes against the files about to be written or changed. A doc that doesn't cover
   any of them doesn't apply to this change.
4. **Note the rules before writing.** From the docs that apply, write down the rules that affect
   this change, grouped as:
   - **Organization** — which component, module, layer, and folder each new piece belongs in, and
     how responsibilities are split between files.
   - **Layout** — file names, file structure, and the order of members within a file.
   - **Style** — naming, formatting and indentation, comments, and language-specific patterns.

   Do not add rules the docs don't state. Where the docs say nothing, match the code around the
   change.
5. **Resolve conflicts.** If two docs disagree, a doc that says it overrides another wins (for
   example, an `override-code-style.md`). Otherwise the more specific doc wins: a module or
   component doc over a general code-style doc, and a language-specific style doc over a general
   one. Say which rule you followed and why.
6. **Write the code** following the rules from steps 4 and 5.
7. **Check the result.** Before handing the change back, compare the code you wrote with the rules
   from step 4 and fix anything that misses. The `mich-review-code-style` and
   `mich-review-code-architecture` skills check the same docs at review time, so a miss here
   becomes a review finding later.
8. **Report** in a line or two: which docs applied, and any rule you didn't follow on purpose,
   with the reason. If the docs and the existing code disagree, mention it rather than silently
   picking one.
