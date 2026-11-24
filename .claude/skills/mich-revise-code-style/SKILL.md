---
name: mich-revise-code-style
description: Reviews a change set (a pull request, a commit range, or an area of the codebase) against the application's code style conventions and fixes what it finds, locally, in three review → resolve rounds using mich-review-code-style and mich-resolve-review. Nothing is posted to GitHub or pushed. Use when asked to revise, clean up, or fix a change set's code style.
---

# Revise: Code Style

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set>`, in the same forms `mich-review-code-style` takes (see
[Arguments](../mich-review-change-set/review-procedure.md#arguments)): a pull request, a commit
range, an area of the codebase, or nothing for the current branch.

## What this does

It runs this loop on your machine:

```text
review → resolve → review → resolve → review → resolve
```

- **review:** the `mich-review-code-style` skill, run with `--no-post --out <file>`.
- **resolve:** the `mich-resolve-review` skill, run with `--findings <that file> --no-prompt`, so it
  fixes **only** the findings from the review just before it.

Each fix becomes its own local commit.

## Hard rules

- **Nothing goes to GitHub.** Never post a review, comment, reply, or review request. Always pass
  `--no-post` to the review and `--findings` to the resolve.
- **Never push.** The commits stay local for the user to look over and push.
- **Never ask for confirmation** during the loop. The user chose to look over the commits at the
  end.

## Step 1: Check the working tree

`git status --short` must be empty. The loop commits fixes, and uncommitted work in the same files
would get mixed into those commits. If the tree isn't clean, stop and tell the user what's
uncommitted.

## Step 2: Turn the change set into a local one

The review has to read your local commits, not GitHub. Otherwise rounds 2 and 3 would review the
PR as pushed and miss the earlier rounds' fixes. Work out a fixed **base** SHA once, now. Every
round then reviews the range `<base>..HEAD`.

| Change set given | What to do |
|---|---|
| A pull request | `gh pr view <n> --json headRefName,headRefOid,baseRefName`. The current branch must be `headRefName`, and `git merge-base --is-ancestor <headRefOid> HEAD` must succeed. If not, stop and ask the user to check out the PR's branch. Then `git fetch origin <baseRefName>`, and base = `git merge-base origin/<baseRefName> HEAD`. |
| Nothing | The current branch. Find the repo's default branch with `gh repo view --json defaultBranchRef -q .defaultBranchRef.name`. If the current branch is the default branch, stop. Look for an open PR from it: `gh pr list --head <branch> --state open --json number,baseRefName`. If there is one, its base branch is the base branch. A PR doesn't always target the default branch; it can target another feature branch. Otherwise the base branch is the default branch. Run `git fetch origin <base branch>`, then base = `git merge-base origin/<base branch> HEAD`. |
| A commit range `A..B` or `A...B` | `B` must resolve to the same SHA as `HEAD`, because fixes are committed on the current branch. If not, stop and ask the user to check out `B`. For `A..B`, base = `git rev-parse A`. For `A...B`, base = `git merge-base A B`. |
| A single commit SHA | It must be `HEAD`, for the same reason. If it is, base = `git rev-parse <sha>^`. If not, stop and ask the user to check out that commit's branch. |
| An area (paths, or plain English) | Resolve plain English to concrete paths, as the review procedure says. Every round reviews those same paths. Area reviews read the working tree, which already has the committed fixes. |

State the resolved change set in one line, e.g. "branch `feature/checkout-totals`, base `a1b2c3d`,
reviewing `a1b2c3d..HEAD` each round".

Make a folder for this run's findings in your scratchpad directory (not the repo), e.g.
`<scratchpad>/revise-code-style/`.

## Step 3: Run the loop, three rounds

For each round `r` = 1, 2, 3:

1. Note the starting commit: `round_start = git rev-parse HEAD`.
2. **Review.** Invoke the `mich-review-code-style` skill with these arguments:

   ```text
   <base>..HEAD --no-post --out <scratchpad>/revise-code-style/round-<r>.json
   ```

   (For an area, pass the paths instead of `<base>..HEAD`.) Follow its steps in full. If the Skill
   tool says the skill is already loaded, follow its loaded steps again with these new arguments.
3. **Check the findings file.** It must exist and parse (`python3 -m json.tool <file> > /dev/null`).
   If it's `[]`, the code has no style findings left. Stop the loop early, since another round
   would review the same code, and say in the report which round ended it.
4. **Resolve.** Invoke the `mich-resolve-review` skill with these arguments:

   ```text
   --findings <scratchpad>/revise-code-style/round-<r>.json --no-prompt
   ```

   Follow its **Local findings mode**. It must only resolve the findings in this round's file. If
   the Skill tool says the skill is already loaded, follow its loaded steps again with these new
   arguments.
5. **Record the round:**
   - the number of findings,
   - which were resolved, with commit SHAs from `git log --oneline <round_start>..HEAD`,
   - which were skipped, and why.
6. Check that `git status --short` is empty again. If the resolve left changes uncommitted, list
   them in the report, then stop the loop rather than reviewing on top of them.

## Step 4: Report

If the project's `CLAUDE.md`/`AGENTS.md` sets a format for updates, follow it. Include:

- the resolved change set and base,
- a small table, one row per round: findings, resolved, skipped,
- every commit made: `git log --oneline <starting HEAD>..HEAD`,
- the skipped findings and why, especially any that only a doc change could fix (left for the user
  to decide),
- a reminder that the commits are **local and not pushed**,
- that round 3's fixes were not reviewed again. If round 3 still had findings, suggest running the
  skill again.
