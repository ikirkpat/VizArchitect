---
name: mich-review-change-set
description: Full convention review of a change set (a pull request, a commit range, or an area of the codebase) across every dimension — code style, architecture, authorization, and test coverage — by running the mich-review-code-style, mich-review-code-architecture, mich-review-authorization, and mich-review-test-coverage skills and posting one combined review on the pull request if there is one. Use when asked to review a PR, branch, commits, or folder against the application's conventions in general.
---

# Review: Whole Change Set

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set> [--no-post]` — see [Arguments](review-procedure.md#arguments). With
`--no-post`, this skill merges the findings and prints them instead of posting.

This skill coordinates the dimension skills. It resolves the change set once, runs every dimension
against that same change set without posting, merges what they find, and posts **one** review.

| Dimension skill | Governance |
|---|---|
| `mich-review-code-style` | `docs/conventions/*code-style.md` |
| `mich-review-code-architecture` | `docs/conventions/*architecture.md`, checked against `docs/architecture/` and `docs/domain/` |
| `mich-review-authorization` | `docs/architecture/components/*/authorization.md`, each applied to its own component's code |
| `mich-review-test-coverage` | `docs/architecture/test-suites/*/` |

If a new `.claude/skills/mich-review-*` dimension skill is added, include it here too.

## Steps

1. **Resolve the change set** using [procedure step 1](review-procedure.md#1-resolve-the-change-set),
   and state it in one line. Pin it to something concrete so every dimension reviews exactly the same
   thing: a PR number, a range of two SHAs, or a list of paths. For "current branch, no PR", the
   range is `<merge-base-sha>..<HEAD-sha>` plus the working tree.
2. **Run every dimension with `--no-post --out <file>`**, passing the pinned change set. Make a
   temp folder first (`mktemp -d`, or the session's own temp directory if it has one), and give each
   dimension its own file in it, e.g. `<dir>/mich-review-code-style.json`.
   - **Preferred**: start one subagent per dimension, all in a single message so they run in
     parallel. Each subagent's prompt: *"Invoke the `<skill>` skill (or read
     `.claude/skills/<skill>/SKILL.md` and follow it) with arguments
     `<pinned change set> --no-post --out <dir>/<skill>.json`. Reply with only the file path, the
     finding count, and its short summary."* This keeps each dimension's file reading, and its
     findings, out of the main context.
   - **If subagents aren't available**: invoke each skill in turn with the Skill tool, with the same
     arguments, and collect each result before moving on.
3. **Check the results.** Every dimension must come back with a findings file that parses as a JSON
   array (possibly empty) and whose length matches the count it reported, plus a summary. If one
   failed or returned nothing usable, rerun it once; if it fails again, report that dimension as
   "not reviewed" rather than silently leaving it out.
4. **Merge the findings** from the files, working on the JSON directly (e.g. with a short script)
   rather than retyping findings, so nothing is lost or reworded by accident.
   - Two findings on the same code that describe the same problem become one comment: keep the
     clearest wording, list every dimension in the tag (`mich-review-code-style`, `mich-review-test-coverage`),
     and cite every rule broken.
   - Different problems on the same line stay separate.
   - Order: by file path, then line; change-set-level findings (`"file": null`) last.
5. **Post or report** using [procedure step 7](review-procedure.md#7-post-to-the-pull-request), as a
   single review. The review body starts with one line per dimension — e.g.
   "`mich-review-authorization`: 2 findings" or "`mich-review-code-style`: no findings" — so readers can see
   every dimension ran.
6. **Final report** as in [the procedure](review-procedure.md#final-report), grouped by dimension,
   with the review URL if one was posted.
