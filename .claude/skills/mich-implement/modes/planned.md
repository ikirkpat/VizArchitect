# Planned mode

Works through an existing `mich-tasks` task list.

## 1. Start tracking

Write the task list to the task list file unchanged, if it isn't there already, then run:

```bash
"${CLAUDE_SKILL_DIR}/scripts/track.sh" start "${CLAUDE_SESSION_ID}" "<task list file>"
```

## 2. Complete the tasks

If every task is already checked off (a re-run, e.g. after review feedback or a change to the
design), compare the code with the design first. Add a task, at the right place, for each part of
the design that isn't built or no longer matches it, then work through those.

Work through the task list in order: phase by phase, and within a phase by task ID. A task marked
`[P]` may run alongside other `[P]` tasks in its phase. For each task:

1. Read it and the parts of the design it points to.
2. Do it exactly as written, with the file paths it names.
3. Check it works: build, run the tests it names or touches, and confirm a test task fails before
   its implementation task and passes after.
4. **Check it off right away**: change its `- [ ]` to `- [x]` in the task list file. Never
   check off a task that isn't done and working.

At each phase's checkpoint, run what it says to run and fix failures before the next phase.

If a task turns out to be wrong or incomplete (a missing step, a path that moved), fix the work so
the task's goal is met, note the change under the task in the task list, and check it off. If new
work is needed that no task covers, add it as a new task at the right place and complete it too.

## 3. Finish

Only when no task is open:

1. Run the full build and test suite once more, and fix anything that fails.
2. Update the docs (`SKILL.md` step 4).
3. Record the completion checks (`SKILL.md` step 5).
4. Run `track.sh finish "${CLAUDE_SESSION_ID}"`. It refuses while any task is open.
5. Report: tasks completed per phase, any task changed or added and why, test results, the docs
   files changed, the completion checks, and any test suite whose When to use is missing or `TBD`.
