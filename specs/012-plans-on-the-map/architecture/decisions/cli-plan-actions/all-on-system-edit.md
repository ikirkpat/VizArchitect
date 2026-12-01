# Option A: All on `system edit`

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `SystemCommands.cs` | `system show` adds `plans`, and under a plan `plan` and `changes`; `system edit` adds `--start-plan <id>`, `--plan-title`, `--plan-description`, `--plan-link` (repeatable), `--delete-plan`, `--revert <item>` |
| Commands | `OptionNames.cs`, `CliOptions.cs` | the new option names; `--plan`, `--no-plan` (recursive) |
| Running | `ScopeText.cs` | `ParseItem`: the box forms plus `link:<source>-><target>[@<pattern>]` |
| Output | `PlanOutput.cs`, `PlanChangeOutput.cs` [NEW] | `plan` and the change tree; each change carries its `ref` |
| Text | `CliText.cs` | option descriptions, usage errors (`--start-plan` with `--plan`, `--delete-plan` with other plan options) |

## API contract change

| Command | Takes | Prints |
|---|---|---|
| `system show` [CHANGED] | (no change) | `+ plans: [{ id, title }]`; under a plan `+ plan: { id, title, description?, links, createdAt, updatedAt }`, `+ changes: [PlanChange]` |
| `system edit` [CHANGED] | `+ --start-plan <id>`, `+ --plan-title`, `+ --plan-description`, `+ --plan-link` (many), `+ --delete-plan`, `+ --revert <item>` | `{ system }` as today; `+ plan` when one was started or edited |

`PlanChange`: `{ ref, kind, name, planStatus: [..], what?, planProblem?, children: [PlanChange] }`

## Trade-offs

- ✅ No new verbs; plan-level actions sit on the command that already shows and edits the whole system.
- ✅ One item form for every revert, copied from `changes[].ref`.
- ⚠️ `system edit` does a lot: system details, plan details, start, delete, revert. Usage errors must
  stop combinations that make no sense.
- ⚠️ A new `link:` item form to learn.

## Shape

```console
$ vizarchitect system edit --start-plan payments --plan-title "Add payments"
{ "ok": true, "planId": "payments", "result": { "system": { … }, "plan": { "id": "payments", "title": "Add payments", … } } }

$ export VIZARCHITECT_PLAN=payments
$ vizarchitect component add billing --name Billing
{ "ok": true, "planId": "payments", "result": { "component": { "id": "billing", "name": "Billing", "planStatus": ["new"] } } }

$ vizarchitect system edit --revert component:billing
{ "ok": true, "planId": "payments", "result": { "system": { … } } }
```

## Flow: revert a change

```mermaid
flowchart LR
  subgraph CLI
    A[system edit --revert item] --> B[ScopeText.ParseItem] --> C[SystemFolderRunner.Change]
  end
  subgraph Api
    D[IOpenSystem.RevertPlanItem]
  end
  C --> D --> E[Core: RevertPlanItemChange] --> F[Save] --> G[answer with planId]
```
