---
name: "mich-resolve-review"
description: "Resolve the comments on the pull request. With --findings <path>, resolves only the findings in a local mich-review-* findings file instead, without touching GitHub."
---

## User Input

```text
$ARGUMENTS
```

You **MUST** consider the user input before proceeding (if not empty).

If the input has `--findings <path>`, follow [Local findings mode](#local-findings-mode) below. It
changes several steps of the outline.

## Outline

1. Find the spec directory for this work: the one given in the user input, or else the directory
   under `specs/` whose name starts with the Jira key in the current branch name. If there's none,
   carry on without it.

2. Load the implementation context from the spec directory, if found:
   - **IF EXISTS**: `request.md`, for the actions, domain model and non-functional requirements
   - **IF EXISTS**: `architecture/`, for the services, classes, tables, flows and API contracts
   - **IF EXISTS**: `architecture/decisions/`, for the architecture decisions and why each option was picked
   - **IF EXISTS**: `tasks.md`, for the task list that was built

3. Fetch the pull request from GitHub for this work. If the pull request is not specified in the context, then try to resolve which pull request was made for this branch.

4. Collect all the blockers:
  Go through the pull request comments and collect the comments that are not marked explicitly as a non blocker or where the commenter didn't specify as just a suggestion. If it is not explicitly specified in the comment that a comment is a non blocker or a suggestion, assume it is a blocker. Do not try to make this judgement yourself.

5. Collect all the suggestions:
  Go through the pull request comments and collect the comments that are explicitly marked as non blockers or where the commenter specifically said it is just suggestions.

6. Prompt for discussion:
  If there isn't a user involved in this session (it's a headless session), skip this step.
  For each comment (blocker or suggestion):
    1. If the comment is authored by this user, then skip this comment.
    2. Show the user the comment and tell them to add a comment directly in the GitHub PR if they want to add discussion.

7. Address the blockers:
  First, determine if the comment thread ends in an action item to be taken. Some comments don't. It may be that reply's are scattered throughout the PR so look through all the other comments in the PR for discussion on this one.
  If so, then create a plan for how to follow what the comment dictates. You **MUST** Follow the orders of the comment. Don't pass it off as a suggestion.
  Then, resolve the comment using the `## Resolving a comment` section below.

8. Address the non-blockers:
  First, determine if the comment thread ends in an action item to be taken. Some comments don't. It may be that reply's are scattered throughout the PR so look through all the other comments in the PR for discussion on this one.
  If so, prompt the user for whether or not this comment should be addressed. If there is no user and this is running in a headless session, assume that this is a blocker and address it accordingly.
  If the user says they don't want to address it, then ignore this comment.
  If the user says they don't want to address it, but in a different manner in which the comment suggests, then do what the user says.
  If the user says the do want to address it how the comment suggests, then resolve the comment using the `## Resolving a comment` section below.
  Otherwise, skip this comment.

9. If anything is left uncommitted, summarize what's not committed and report it to the user if not running in a headless mode.

10. Re-request review on the PR from the commenter who left the latest comments.

## Local findings mode

Arguments: `--findings <path> [--no-prompt]`.

In this mode the comments come from a findings file written by a `mich-review-*` skill run with
`--no-post --out <path>` (the JSON array described in
[Findings format](../mich-review-change-set/review-procedure.md#findings-format)). Nothing comes
from or goes to GitHub. Use it for a local review → resolve loop: run a `mich-review-*` skill with
`--no-post --out <path>`, then this skill with `--findings <path>`.

- **Only the findings in that file are in scope.** Don't fetch the pull request, and don't act on
  any PR comment, even if the branch has a PR.
- **Never touch GitHub or the remote**: no PR comments, no replies, no review requests, no `git
  push`.
- **Steps 1–2:** as above. If no spec directory is found, carry on without it.
- **Steps 3–6 and 10:** skip them.
- **Steps 7–8:** treat every finding as a blocker, because each one cites a written rule. For each
  finding:
  - Re-read the code at its `file`/`line`. If the code already follows the rule, or the finding is
    wrong, skip it and note why.
  - If it has several `options`, pick the one its note says fits this case best. Prefer an option
    that changes the code. With `--no-prompt`, never pick an option that changes a convention doc
    (`docs/conventions/`, `docs/architecture/`). If that's the only option, skip the finding and
    report it for the user to decide.
  - Before editing, follow the `mich-write-code` skill's rules, and anything the project's
    `CLAUDE.md`/`AGENTS.md` says about writing code.
- **Resolving a comment** (below), changed like this:
  - Step 1: with `--no-prompt`, don't ask for confirmation. Go straight to the change. Without it,
    confirm as usual.
  - Step 4: before committing, run the quickest check that covers the change, such as building
    the changed project or running the linter and type checker for the changed code. Find the
    project's commands in its `CLAUDE.md`/`AGENTS.md`, README, or build files. If the check fails
    and you can't fix it within the finding's scope, revert that finding's edits and report it as
    not resolved. Commit each finding on its own, staging only the files you changed for it. Name
    the finding's `title` and rule doc in the commit message.
  - Steps 5–6: skip them. Don't push or reply.
- **Step 9:** finish with a list of every finding in the file, each marked resolved (with its
  commit SHA) or skipped (with the reason).

## Resolving a comment

These steps are only to be followed when resolving a comment that has an action item. See steps 6 and 7. Don't do these steps outside parts of this context that specifically redirect to it.

1. Unless this session is running in a headless mode, summarize the plan and report it to the user and prompt for confirmation.
  - Give them the option to modify the plan or reject the plan outright.
2. If the user rejected the plan outright, skip resolving this comment.
3. Otherwise, make the changes according to the plan and the adjustments specified by the user if there were any.
4. Make a commit for these changes. You **MUST** isolate the changes for each comment in their own commit. If multiple comments are talking about the same thing, then you can consider the change to for those comments. But do not group multiple topics of changes under 1 commit.
5. Push the commit.
6. Respond to the comment with a brief summary of how you addressed it and a link to the commit.