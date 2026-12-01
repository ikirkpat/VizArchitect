# Option B: `revert` per group

Start, edit and delete a plan are options on `system edit`, as in option A. Reverting is a new
`revert` verb in each group that holds changeable items.

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `SystemCommands.cs` | as option A, without `--revert` |
| Commands | `ComponentCommands.cs`, `BuildUnitCommands.cs`, `ExternalSystemCommands.cs`, `LinkCommands.cs`, `CodeCommands.cs`, `PackageCommands.cs` | `revert` verb each, taking the item's usual positional identity |
| Output | `PlanOutput.cs`, `PlanChangeOutput.cs` [NEW] | `plan` and the change tree |
| Text | `CliText.cs` | six verb descriptions |

## API contract change

| Command | Takes | Prints |
|---|---|---|
| `system show` [CHANGED] | (no change) | as option A |
| `system edit` [CHANGED] | `+ --start-plan`, `+ --plan-title`, `+ --plan-description`, `+ --plan-link`, `+ --delete-plan` | as option A |
| `component revert <id>` [NEW] | `--session` | `{}` |
| `build-unit revert <component> <id>` [NEW] | `--session` | `{}` |
| `external-system revert <id>` [NEW] | `--session` | `{}` |
| `link revert <source> <target>` [NEW] | `--pattern`, `--session` | `{}` |
| `code revert <node>` [NEW] | `--session` | `{}` |
| `package revert <key>` [NEW] | `--session` | `{}` |

## Trade-offs

- ✅ Each item's identity stays positional in its own group, as the conventions describe.
- ✅ No new item form for links.
- ⚠️ Six new verbs, against the user's goal of a small surface.
- ⚠️ Reverting from the change tree means turning a change back into the right group and arguments.

## Shape

```console
$ vizarchitect component revert billing --plan payments
{ "ok": true, "planId": "payments", "result": {} }
```

## Flow: revert a change

```mermaid
flowchart LR
  A[component revert id] --> B[SystemFolderRunner.Change] --> C[IOpenSystem.RevertPlanItem] --> D[Core: RevertPlanItemChange]
```
