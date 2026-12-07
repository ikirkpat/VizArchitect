# API contract: VizArchitect.App.Cli (commands)

`<plan>` below is a plan ID (among the plans in the plans folder) or a path ending in `.vap`
(relative to the working folder). With a `.vap` plan and no `--system`, the system is the plan
file's pointer. The `plan` commands ignore `VIZARCHITECT_PLAN`; `--plan` given to one is a `usage`
failure (D4).

## Every command: `--plan` / `VIZARCHITECT_PLAN` [CHANGED]

```text
--plan <id | path.vap>     the plan other commands run under
answer                     planId (unchanged) + planFile string [NEW]
fails: folder (plan file unreadable, or its system not found and no --system),
       rule (no plan with that ID in the plans folder)
```

## `plan list` [NEW] (read)

```text
result: [{ id string, title string, file string? (null before the first save), recent bool }]
order: plans folder (by created date), then recent (newest first)
fails: usage, folder, disk
```

## `plan show <plan>` [NEW] (read)

```text
result: { id, title, description?, links[], createdAt, updatedAt, file string?, recent bool,
          changes: [change tree, as system show printed it under a plan] }
answer: planId, planFile
fails: usage, folder, disk, rule (no such plan)
```

## `plan start <id>` [NEW] (change; edit lock; --session)

```text
--title string (required)  --description string  --link string (repeatable)
--path <folder | path.vap>  (PlanFileFormat.FileFor; left out = plans folder, <id>.vap)
result: the plan, as plan show; answer: planId, planFile
fails: usage, folder, disk, locked,
       rule (blank title; same ID in the plans folder; a file already at that path)
```

## `plan edit <plan>` [NEW] (change; edit lock; --session)

```text
--new-id id  --title string  --description string  --link string (repeatable: replaces the links)
usage: none of the options given
result: the plan, as plan show
fails: usage, folder, disk, locked, rule (no such plan; new ID taken in the plans folder)
```

## `plan remove <plan>` [NEW] (change; edit lock; --session)

```text
result: { id string, file string? }  (the plan removed)
fails: usage, folder, disk, locked, rule (no such plan)
```

## `plan copy <plan> <target>` [NEW] (no edit lock)

```text
<target> folder | path.vap    --overwrite bool
result: { id, title, file (the copy's full path), systemFile }
fails: usage, folder, disk,
       rule (no such plan; file exists without --overwrite; same ID in that system's plans folder)
```

## `plan revert <plan>` [NEW] (change; edit lock; --session)

```text
drops every change in the plan
result: the plan, as plan show (changes empty)
fails: usage, folder, disk, locked, rule (no such plan, or nothing to revert)
```

## `system edit` [CHANGED]

```text
- --start-plan, --plan-new-id, --plan-title, --plan-description, --plan-link, --delete-plan  [REMOVED]
takes: --id, --name, --description, --session (rest unchanged)
```

## `system show` [CHANGED]

```text
- plans, plan, changes  [REMOVED]  (now plan list / plan show)
under a plan: the system with planStatus, planProblem (rest unchanged)
```

## `system revert` [REMOVED]

Now `plan revert <plan>`.
