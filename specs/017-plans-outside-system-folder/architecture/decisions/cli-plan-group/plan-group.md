# D4 option A: A `plan` command group

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `Commands/PlanCommands.cs` [NEW] | `list`, `show`, `start`, `edit`, `remove`, `copy`, `revert` |
| Commands | `Commands/CommandTree.cs` [CHANGED] | Adds `new PlanCommands(options, runner, sessions).Build()` |
| Commands | `Commands/SystemCommands.cs` [CHANGED] | `system edit` loses its plan options; `system revert` goes |
| Commands | `Commands/PlanOptions.cs`, `PlanEdit.cs` [CHANGED] | Unprefixed options for `plan start` / `plan edit` |
| Running | `Running/PlanArgument.cs` [NEW], `SystemFolderRunner.cs` [CHANGED] | One plan-argument rule for `--plan` and the group's first argument |
| Output | `OutputMapper.cs`, `PlanListOutput.cs` / `PlanShowOutput.cs` / `CopiedPlanOutput.cs` [NEW] | `system show` loses `plans`, `plan` and `changes` |

## Trade-offs

- ✅ One command per action, as other groups have. `describe` lists each one with its own failures.
- ✅ `system edit` is only about the system again, so the mixed usage checks go away.
- ⚠️ A breaking change for any script using the old forms (none have shipped).
- ⚠️ The convention from request 012 is rewritten, and the docs change with it.

## Shape

```text
plan list
plan show   <plan>
plan start  <id> --title T [--description D] [--link URL]… [--path <folder|.vap>]
plan edit   <plan> [--new-id ID] [--title T] [--description D] [--link URL]…
plan remove <plan>
plan copy   <plan> <target> [--overwrite]
plan revert <plan>
```

See [../../cli/api-contract.md](../../cli/api-contract.md) for the full contract.
