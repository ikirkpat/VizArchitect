# D4: How does an agent put packages into, and take them out of, a group in the command-line app?

## Decision (2026-12-03)

**B. New verbs** (`join`, `leave`).

## What this decision is solving

The command-line app gets full support for package groups (request 3.8, 4.5, 5.5, OQ10): make,
edit, rename, remove (ungroup), revert, and add or take out packages by name.

| Today | Where |
|---|---|
| Groups are `<group> <verb>`, verbs from a fixed list: list, show, add, edit, remove, revert | `src/Apps/VizArchitect.App.Cli/Commands/CommandNames.cs` |
| An item's identity is a positional argument, its fields are options; edit keeps omitted fields, rename is `edit --new-id` | `Commands/ComponentCommands.cs:104-148` |
| Every group of changeable items has `revert` | `Commands/RevertVerb.cs:66` |

## What's fixed no matter which option

- A new `package-group` group with `list`, `show`, `add`, `edit` (with `--new-id`), `remove`
  (ungroups; packages stay) and `revert`.
- `package-group add <id> --name … [--description …] --package <name>…` makes a group with packages.
- Results are `{ packageGroup }`, `{ packageGroups }` or `{}`; every item carries `planStatus` under a plan.
- Core does every rule; packages are named by name (any version).

## The question

> "Should packages move in and out of a group through options on `package-group edit`, or through
> new verbs?"

## Why it matters

The [CLI conventions](../../../../../docs/architecture/components/vizarchitect-app-cli/conventions.md)
keep commands as `<group> <verb>` with a shared verb list, and edits as options. Options on `edit`
fit that list; new verbs read more plainly but add verbs no other group has.

## Options

| Option | File | Summary |
|---|---|---|
| A. Options on edit | [edit-options.md](edit-options.md) | `package-group edit <id> --add-package <name>… --remove-package <name>…` |
| B. New verbs | [new-verbs.md](new-verbs.md) | `package-group join <id> <name>…` and `package-group leave <name>…` |

## Recommendation

**A. Options on edit.** It keeps the shared verb list, and an agent can change details and members
in one command. B would be better if many more groups later need "membership" verbs, making it a
pattern worth adding to the verb list.
