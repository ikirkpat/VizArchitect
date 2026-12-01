# CLI contract

The command line is the CLI's API. Failure kinds are today's (`usage`, `folder`, `disk`, `rule`,
`locked`).

## Every command [CHANGED]

| Change | Shape |
|---|---|
| `+ --plan <planId>` | run under that plan; falls back to `VIZARCHITECT_PLAN` |
| `+ --no-plan` | ignore `VIZARCHITECT_PLAN`; run on the actual state |
| answer root | `{ ok, planId?, result }` / `{ ok, planId?, error }`; `planId` whenever a plan is in use, success or failure |
| every item in a result, under a plan | `+ planStatus: string[]` (`new`, `removed`, `modified`, `renamed`, `moved`, `unchanged`), `+ planProblem?: string` |
| no such plan | `rule` failure, with `planId` |

## `system show` [CHANGED]

- **Prints:** today's `{ system }`, `+ plans: [{ id, title }]`; under a plan `+ plan: PlanOutput`,
  `+ changes: [PlanChange]`.
- `PlanOutput`: `{ id, title, description?, links: string[], createdAt, updatedAt }`
- `PlanChange`: `{ item, kind, name, planStatus: string[], what?, planProblem?, level?, children: [PlanChange] }`
  where `item` is the item's form for its group (`component:orders`, `build-unit:orders/api`,
  `node:…`, `package:…`, `external-system:…`, or `link:<source>-><target>` for a line).

## `system edit` [CHANGED]

- **Takes:** today's options, `+ --start-plan <planId>`, `+ --plan-new-id <planId>`,
  `+ --plan-title <title>`, `+ --plan-description <text>`, `+ --plan-link <link>` (repeatable;
  replaces the links), `+ --delete-plan`.
- **Prints:** `{ system }`; `+ plan: PlanOutput` when a plan was started or edited.
- **Fails with:** `usage` (`--start-plan` with `--plan`; `--delete-plan` with other plan options;
  plan options with no plan), `rule`, `locked`.

## New verbs

| Command | Takes | Prints | Fails with |
|---|---|---|---|
| `system revert` [NEW] | `--session` | `{}` | `usage`, `rule` (no plan open, nothing to revert), `locked` |
| `component revert <id>` [NEW] | `--session` | `{}` | same |
| `build-unit revert <component> <id>` [NEW] | `--session` | `{}` | same |
| `build-unit move <component> <id>` [NEW] | `--to <component>` **required**, `--session` | `{ buildUnit }` | same, plan only |
| `external-system revert <id>` [NEW] | `--session` | `{}` | same |
| `link revert <source> <target>` [NEW] | `--pattern`, `--session` | `{}` | same |
| `code kinds <owner>` [NEW] | | `{ kinds: [{ kind, labels: string[], details: [{ name, label, isList }] }] }` | `usage`, `folder`, `rule` |
| `code add <owner> <name>` [NEW] | `--kind <label>` **required**, `--parent <node>`, `--description`, `--detail <name=value>` (repeatable), `--session` | `{ box }` | `usage`, `rule`, `locked`; plan only |
| `code edit <node>` [NEW] | `--name`, `--kind`, `--description`, `--detail <name=value>`, `--session` | `{ box }` | same |
| `code move <node>` [NEW] | `--parent <node>` (none: top of its owner), `--session` | `{ box }` | same |
| `code remove <node>` [NEW] | `--session` | `{}` | same |
| `code revert <node>` [NEW] | `--session` | `{}` | `usage`, `rule`, `locked` |
| `package add <name>` [NEW] | `--version` **required**, `--session` | `{ package: { key, name, version } }` | same; plan only |
| `package edit <key>` [NEW] | `--name`, `--version`, `--session` | `{ package }` | same |
| `package remove <key>` [NEW] | `--session` | `{}` | same |
| `package revert <key>` [NEW] | `--session` | `{}` | `usage`, `rule`, `locked` |

`<owner>` is `build-unit:<component>/<id>` or `package:<key>`; `<node>` is today's `node:` form.

## Changed commands

| Command | Change |
|---|---|
| `link add <source> <target>`, `link remove <source> <target>`, `link targets <source>` | under a plan, ends may be `node:` forms ("calls", "inherits", "implements") |
| `component list`, `build-unit list`, `external-system list`, `link list`, `map show`, `find`, `system show` | under a plan: the shown system, only what that read shows, `planStatus` on each item (map boxes, lines, found items included) |
| `describe`, `man` | cover `--plan`, `--no-plan`, `VIZARCHITECT_PLAN`, `planId`, `planStatus`, `planProblem` and the new verbs |
