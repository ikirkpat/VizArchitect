# D8: How does the command-line app divide and surround regions?

## Decision (2026-12-23)

Decided: A. Options on add and edit.

## What this decision is solving

An agent can add a sub-region, turn a nested region into one, set its place and share, share a region
equally, and put a region in another's middle or take it out (request 16).

| Today | Where |
|---|---|
| Verbs are `list`, `show`, `add`, `edit`, `remove` and a few of a group's own | [CLI conventions](../../../../../docs/architecture/components/vizarchitect-app-cli/conventions.md) |
| Membership verbs are named for their group (`package-group join`, `leave`) | `src/Apps/VizArchitect.App.Cli/Commands/CommandNames.cs:30` |
| The planned `region` group nests with `--parent` on `add` and `edit`, and has `arrange` | [api-contract.md](../../vizarchitect-app-cli/api-contract.md) |

## What's fixed no matter which option

- `region share-equally <id> --level <scope>` is a verb: it changes several regions and isn't a field.
- `region arrange` also takes `--middle-width`, `--middle-height`, `--share` and `--after <id>`.
- `--hollow` is a field on `add` and `edit`.
- Nothing asks first. What was dropped is reported.

## The question

> "Should dividing and surrounding be options on `region add` and `region edit`, or verbs of their own?"

## Why it matters

The conventions say an item's identity is positional and everything else is an option, and they also
allow a few verbs of a group's own. `--parent` already works as an option.

## Options

| Option | File | Summary |
|---|---|---|
| A. Options on add and edit | [options.md](options.md) | `region add … --parent app --sub-region`, `region edit domain --middle-of app` |
| B. Verbs of their own | [verbs.md](verbs.md) | `region divide app orders …`, `region surround app domain` |

## Recommendation

**A. Options on add and edit.** They sit beside `--parent`, so all three ways a region can be in or
around another are set in one place, with no new verbs to learn. **B** would be better if agents often
mix the options up, since each verb takes only what it needs.
