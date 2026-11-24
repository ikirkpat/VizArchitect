# Incremental mode

No task list exists yet. Write the tasks as you go, one at a time, so the task list doubles as a
checklist of what is done.

## 1. Start tracking

Create the task list file with a title, the header `mich-tasks` step 3 describes (the test
commands and the RED note), and no tasks, then run:

```bash
"${CLAUDE_SKILL_DIR}/scripts/track.sh" start "${CLAUDE_SESSION_ID}" "<task list file>" --incremental
```

## 2. Complete the tasks

Repeat until every part of the design is built:

1. **Pick the next task** from the design and what is already done, in the dependency order and
   test-first order (`RED:`, then `GREEN:`, then `REFACTOR:`) that `mich-tasks` step 2 describes.
   Before a change's first `RED:` task, check every test suite's When to use (loaded in
   `SKILL.md` step 1) and plan a `RED:` task in each suite that calls for one.
2. **Write it** to the task list in the `mich-tasks` task format and phase layout, adding its
   phase heading when the phase starts. One task at a time, just before doing it.
3. Do it, with the file paths it names.
4. Check it works: build, run the tests it names or touches, and confirm a test task fails before
   its implementation task and passes after.
5. **Check it off right away**: change its `- [ ]` to `- [x]` in the task list file. Never
   check off a task that isn't done and working.

At the end of each phase, run its tests and fix failures before starting the next phase.

## 3. Finish

Only when no task is open and every action, class, table and decision in the design is covered by
a checked-off task:

1. Run the full build and test suite once more, and fix anything that fails.
2. Update the docs (`SKILL.md` step 4).
3. Record the completion checks (`SKILL.md` step 5).
4. Run `track.sh finish "${CLAUDE_SESSION_ID}"`. It refuses while any task is open.
5. Report: tasks completed per phase, test results, the docs files changed, the completion
   checks, and any test suite whose When to use is missing or `TBD`.
