# Shared Review Procedure

Every `mich-review-*` skill follows this procedure. Each dimension skill (`mich-review-code-style`,
`mich-review-code-architecture`, `mich-review-authorization`, `mich-review-test-coverage`) adds its own
governance docs and checks on top of it. `mich-review-change-set` uses it to resolve the change set
once and to post one combined review.

## Arguments

```text
<change set> [--no-post [--out <path>]]
```

- `<change set>` — one of:
  - **A pull request**: `#123`, `123`, or a GitHub PR URL.
  - **A commit range**: `A..B`, `A...B`, or a single commit SHA (treated as `SHA^..SHA`).
  - **An area of the codebase**: one or more paths/globs (e.g. `src/orders/checkout`),
    or a plain-English area ("order checkout backend"). Resolve a plain-English area to
    concrete paths by searching the codebase, and state the paths you chose.
  - **Nothing**: the current branch. If the branch has an open PR, review that PR. Otherwise review
    `$(git merge-base origin/main HEAD)..HEAD` plus any uncommitted changes in the working tree.
- `--no-post` — never post to GitHub. Return the findings instead (see
  [Findings format](#findings-format)). `mich-review-change-set` passes this to the dimension skills so it
  can merge their findings and post a single review.
- `--out <path>` — with `--no-post`, write the findings JSON array to this file instead of pasting it
  into your reply. `mich-review-change-set` passes one per dimension, so it can build the review from the
  files exactly as written rather than from retyped text.

## 1. Resolve the change set

State the resolved change set before reviewing, in one line (e.g. "PR #812, `task/ABC-854-…` →
`main`, 14 files, head `c12dc619`").

| Change set | Diff | Files to read | PR for posting |
|---|---|---|---|
| PR | `gh pr diff <n>`. GitHub refuses this for PRs over 300 files; then use the same diff locally: `git fetch origin <baseRefName>`, `git merge-base origin/<baseRefName> <headRefOid>`, and `git diff <merge-base> <headRefOid>` | `gh pr view <n> --json number,url,baseRefName,headRefName,headRefOid,files`; run `git fetch origin pull/<n>/head` and read files with `git show <headRefOid>:<path>` | That PR |
| Commit range | `git diff A..B` (and `git log --oneline A..B` for intent) | `git show B:<path>` | First resolve `B` to a SHA (`git rev-parse B`) — `HEAD` or a local branch name may not match the PR's branch. Then `gh pr list --state open --search <B-sha>`. If exactly one PR matches, post there; if none or several, don't post. |
| Area | None — the whole current content of the area is in scope | Working tree | None |
| Current branch, no PR | `git diff <merge-base>` (includes uncommitted work) | Working tree | None |

Also gather the author's stated intent — PR title/description, commit messages, linked Jira key —
because some rules turn on intent (e.g. "was this new project approved?").

## 2. Decide what is in scope

- **Diff-based change sets** (PR, range, branch): review every changed file, and flag:
  - violations on added or modified lines, and
  - violations the change *causes* elsewhere, even if no line shows it — a missing test, a missing
    doc update, a new file in the wrong layer, a new endpoint with no authorization check.

  Don't flag problems on lines the change set didn't touch. If you notice a serious pre-existing
  problem, mention it in the final report under "Pre-existing (not posted)", never as a PR comment.
- **Area change sets**: every file in the area is in scope, as it is today.
- Skip files that no governance doc covers (e.g. `.mcp.json`, `.claude/settings*.json`, editor
  config). Say so in the summary rather than inventing rules for them.
- Skip generated files: tool-generated migration snapshots and designer files, generated clients and
  schemas, lock files, build output. Review hand-written migration code only for rules that actually
  apply.

## 3. Load the governance docs

- Read each governance doc named by the dimension skill **in full** — not just headings. Use the
  version at the change set's head (`git show <head>:<doc>`), so a change set that updates a
  convention is reviewed against the updated convention.
- Each doc says which code it applies to (its intro, or an "Applies on top of …" line). Only apply a
  doc to code inside that scope.
- Turn the docs into a checklist: one item per rule, with the doc path, section heading, and line
  numbers where it's written. You'll cite these in every finding.

### Who owns which rule

Some rules sit in one dimension's docs but are about another dimension's topic. To keep two skills
from posting the same comment, each rule has one owner, decided by its topic rather than by the doc
it's written in:

| Rule topic | Owned by |
|---|---|
| Testing rules in any non-testing doc — e.g. a "Testing" section in a style doc, or "write tests for new functionality" | `mich-review-test-coverage` |
| Authorization tests that are *missing* — e.g. an endpoint suite with no unauthenticated or forbidden case, wherever that rule is written | `mich-review-authorization` |
| How authorization tests are written | `mich-review-test-coverage` |
| Where authorization logic lives — e.g. an architecture doc's rule that authorization belongs in a particular layer | `mich-review-authorization` |
| Every rule in a component's `docs/architecture/components/*/authorization.md`, except how authorization tests are written | `mich-review-authorization` |

Every other rule, including any whose topic is unclear, is owned by the dimension whose docs it's
written in.

`mich-review-change-set` still merges any leftover duplicates.

## 4. Review

Walk every in-scope file against every applicable checklist item. Grep can find candidates quickly,
but most rules need you to read the code in context.

**A finding must be backed by a written rule.** If you can't point at the doc, section, and lines
that the code breaks, it is not a finding — personal taste, general best practice, and "I'd have done
it differently" don't get posted. (The `code-review` skill covers general correctness bugs; this
procedure is only about written project rules.)

## 5. Verify each finding before keeping it

For every candidate finding:

1. Re-read the code around it, including callers and related files, and confirm the rule really
   applies. Check the doc for stated exceptions or limitations (e.g. "unless …" clauses, a "Limitations"
   section, "only reach for those if …").
2. If the finding claims duplication (DRY) or a missing reuse, name the existing code it should reuse,
   with its path.
3. If the finding claims something is missing (a test, a doc update, a check), search for it first —
   it may live in a different file or folder than you expected.
4. Drop it if it's unclear. A short list of solid findings beats a long list of shaky ones.

**When the codebase ignores a rule everywhere.** Sometimes new code breaks a written rule the same
way most of the existing code does (the doc may be out of date). Still raise it, because the rule is
written — but raise it **once** per review, not on every line. Anchor it on the first occurrence,
list the other locations in the violation text, include the "update the doc" option, and say how
widespread the existing pattern is so the author can judge which option fits.

**One violation on lines that aren't next to each other.** Anchor the finding on the first block of
lines and list the other line numbers in the violation text, rather than stretching
`line`/`end_line` across unrelated code. Separate problems still get separate findings.

## 6. Write the suggestion

- Give a concrete fix: what to change, where, and ideally a short code sketch.
- If there are **several equally valid** ways to fix it, list **all** of them as numbered options
  and say briefly when each fits best. Don't pad the list with weaker options — if one fix is
  clearly better, give just that one.
- Common two-option case: code disagrees with a doc → (1) change the code to match the doc, or
  (2) if the new shape is intended, update the doc in the same change.

## Findings format

Keep findings as a JSON array. This is what `--no-post` returns, and what posting is built from.

```json
[
  {
    "dimension": "mich-review-code-style",
    "title": "Command returns a result",
    "file": "src/orders/checkout/create-order-command.ts",
    "line": 42,
    "end_line": 44,
    "violation": "CreateOrderCommand.execute returns Promise<OrderResult>, handing the new order back to the caller.",
    "rule": {
      "path": "docs/conventions/code-style.md",
      "section": "Code Conventions",
      "start_line": 11,
      "end_line": 11,
      "quote": "Commands and other write operations don't return results."
    },
    "options": [
      "Return `Promise<void>` and have the endpoint return 204; the client re-fetches the order list after the POST."
    ]
  }
]
```

- `file`/`line` are repo-relative and refer to the change set's head. Use `"file": null` for a
  finding about the change set as a whole (e.g. "architecture docs not updated").
- `options` has one entry for a single suggestion, or several for equally valid alternatives.

Alongside the JSON, return a short summary: which governance docs you applied, what parts of the
change set were in scope for this dimension, anything skipped as out of scope, and anything you
couldn't check.

**With `--no-post`, the run ends here**: return the findings JSON and the short summary, and skip
step 7 and the final report — the caller (usually `mich-review-change-set`) does those. With `--out`,
write the array to that path with the Write tool (valid JSON, `[]` when there are no findings), then
check it parses (`python3 -m json.tool <path> > /dev/null`). Your reply is then just the path, the
finding count, and the short summary.

## 7. Post to the pull request

Only when the change set has a PR (step 1) and `--no-post` wasn't passed. Invoking the skill on a PR
is the request to comment on it, so post without asking again. Otherwise, print the findings to the
user using the same comment layout.

1. **Get the repo and head**: `gh repo view --json nameWithOwner -q .nameWithOwner`, and the PR's
   `headRefOid`.
2. **Skip findings already raised.** Fetch existing comments
   (`gh api repos/<owner>/<repo>/pulls/<n>/comments --paginate` and
   `gh api repos/<owner>/<repo>/pulls/<n>/reviews --paginate`). Drop a finding if a comment — from
   an earlier review run (look for the `mich-review-*` tag) or from a person — already raises the same
   rule on the same code.
3. **Split inline vs. general.** GitHub only accepts inline comments on lines that appear in the
   PR diff. Find those with the helper:

   ```bash
   gh pr diff <n> | python3 .claude/skills/mich-review-change-set/commentable_lines.py
   ```

   For a PR over 300 files, pipe the local diff from step 1 into the helper instead. It prints each
   file's commentable line ranges (new-file side). A finding whose `line` (and
   `end_line`) fall inside a range becomes an inline comment. Everything else — including
   `"file": null` findings — goes in the review body. One bad line makes GitHub reject the whole
   review, so check every inline comment against the helper's output.
4. **Write each comment** in this layout:

   ```markdown
   **<title>** · `<dimension>`

   **What's wrong:** <the violation, concrete, 1–3 sentences>

   **Rule:** [`<rule.path>` § <rule.section> (L<start>–L<end>)](https://github.com/<owner>/<repo>/blob/<headRefOid>/<rule.path>#L<start>-L<end>)
   > <rule.quote>

   **Suggested fix:** <the single option>
   ```

   With several options, replace the last line with:

   ```markdown
   **Ways to fix it** (equally valid — pick one):
   1. <option> — <when this fits best>
   2. <option> — <when this fits best>
   ```

   In the review body, prefix each general finding with its location (`path:line`, or "Change set")
   and use the same layout under a `###` heading.
5. **Post one review** (not one API call per comment) with event `COMMENT` — never `APPROVE` or
   `REQUEST_CHANGES`; a person decides that. Write the payload to a temp file and post it:

   ```json
   {
     "commit_id": "<headRefOid>",
     "event": "COMMENT",
     "body": "<one-line summary per dimension, then the general findings>",
     "comments": [
       { "path": "<file>", "line": 44, "start_line": 42, "side": "RIGHT", "start_side": "RIGHT", "body": "<comment>" }
     ]
   }
   ```

   ```bash
   gh api repos/<owner>/<repo>/pulls/<n>/reviews --method POST --input <payload.json>
   ```

   Drop `start_line`/`start_side` for single-line comments. If there are no findings, don't post
   anything.

   **If the post fails with a server error (5xx) or times out, check before retrying.** A large
   review can be created even when GitHub's response fails. List the PR's reviews
   (`gh api repos/<owner>/<repo>/pulls/<n>/reviews --paginate`) and look for one from your account
   on `<headRefOid>` whose body starts with this review's first line. If it's there, the post
   worked: use that review's `html_url` and don't post again. Retry only if it isn't there. A
   `422` is different: GitHub rejected the payload (usually an inline comment on a line outside the
   diff), so fix the payload rather than retrying it unchanged.
6. **Report** the review URL (from the response's `html_url`) and the number of inline and general
   comments posted.

## Final report

End with, for each dimension reviewed:

- the governance docs applied,
- the findings (posted, or listed if not posted),
- anything skipped as already raised, and anything pre-existing that you noticed but didn't post,
- anything you couldn't verify.
