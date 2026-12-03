# CLI command contract: `package-group` [NEW]

Every command takes the root options (`--system`, `--plan`, `--no-plan`, `--text`); change commands
take `--session`. Answers are `{ ok, planId?, result }` or `{ ok, planId?, error }`. Failures:
reads `usage`, `folder`, `disk`, `rule`; changes add `locked`. Exit codes 0, 1, 2 as today.

| Command | Takes | Prints (success) | Fails with |
|---|---|---|---|
| `package-group list` | — | `{ packageGroups: [ packageGroup ] }` | read failures |
| `package-group show <id>` | `<id>` | `{ packageGroup }` | read failures; `rule` (no such group) |
| `package-group add <id>` | `--name <text>` (required), `--description <text>`, `--package <name>` (one or more, required) | `{ packageGroup }` | change failures |
| `package-group edit <id>` | `--new-id <id>`, `--name <text>`, `--description <text>` (empty clears); omitted fields kept | `{ packageGroup }` | change failures |
| `package-group remove <id>` | `<id>`; ungroups, packages stay | `{}` | change failures |
| `package-group revert <id>` | `<id>`; `--package <name>` reverts only that package's membership | `{}` | change failures |
| `package-group join <id> <name>…` | group ID, package names; moves them out of other groups | `{ packageGroup }` | change failures |
| `package-group leave <name>…` | package names | `{}` | change failures |

**`packageGroup` shape:** `{ id: string, name: string, description?: string, packages: string[], planStatus?: string[], planProblem?: string }`

**Changed shapes**

| Shape | Change |
|---|---|
| `package` (in `package add/edit`) | `+ group?: string` |
| `system show` `changes` tree | items `package-group:<id>` and `package-in-group:<name>` |
| `map show` boxes | a group box has `ref` `package-group:<id>`, `ownership: external` |
