# D5: Which commands connect regions in the command-line app?

## Decision (2026-12-23)

Decided: A. The link commands.

## What this decision is solving

An agent can add, list, remove and revert the two kinds of region connection (request 16). A region
connection is one of the system's integrations, and the command-line app already has a group for
those.

| Today | Where |
|---|---|
| `link add <source> <target> --source-point --target-point --pattern` adds any saved link; `remove` and `revert` take the same | `src/Apps/VizArchitect.App.Cli/Commands/LinkCommands.cs` |
| Link ends are text, such as `build-unit:<component>/<id>` | `src/Apps/VizArchitect.App.Cli/Running/ScopeText.cs` |
| Membership verbs are named for their group (`package-group join`, `leave`; [014 D4](../../../../014-external-package-groups/architecture/decisions/cli-membership/question.md)) | `Commands/PackageGroupCommands.cs` |

## What's fixed no matter which option

- A new `region` group: `list`, `show`, `add`, `edit` (`--new-id`, `--name`, `--description`,
  `--shape`, `--color`, `--parent`), `remove` and `revert`.
- `region place <id> <box>…` and `region take-out <box>…` for nodes. `join` and `leave` are kept for
  package groups by the conventions.
- `region arrange <id> --level <scope>` with `--x`, `--y`, `--rotation`, `--width`, `--height`, or
  `--reset`.
- `region:<id>` is a new text form for boxes, scopes and link ends, and `world` a new scope.
- `region show` lists a region's connections, and `map show` the ones on its level.

## The question

> "Should region connections be made with the existing `link` commands, or with short verbs of their
> own in the `region` group?"

## Why it matters

The [CLI conventions](../../../../../docs/architecture/components/vizarchitect-app-cli/conventions.md)
give each item group its own command and write link ends as text, so an agent learns one way to make
links. `link add` needs both points and the pattern spelled out, though, and for regions the points
always follow from the kind.

## Options

| Option | File | Summary |
|---|---|---|
| A. The link commands | [link-commands.md](link-commands.md) | `link add region:ui region:domain --source-point … --target-point … --pattern depends-on` |
| B. Verbs in the region group | [region-verbs.md](region-verbs.md) | `region connect ui domain --kind depends-on` and `region disconnect …` |

## Recommendation

**A. The link commands.** Every link is then listed, added, removed and reverted in one place, and
`link targets` already says why a connection would be refused. **B** would be better if typing the
points proves clumsy for agents, since it needs only the two regions and the kind.
