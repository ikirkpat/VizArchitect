# D4 option B: Stay on `system`

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `Commands/SystemCommands.cs` [CHANGED] | `system edit` + `--plan-path`; new `system copy-plan` |
| Output | `OutputMapper.cs` [CHANGED] | `system show` plans gain `file` and `recent` |

## Trade-offs

- ✅ Follows the current convention, and changes the fewest commands.
- ⚠️ `system edit` keeps mixing system and plan options, with usage checks for which can go together.
- ⚠️ Listing, showing and copying plans hang off a command about something else.

## Shape

```text
system edit --start-plan ID --plan-title T [--plan-path P] | --plan-new-id | --delete-plan …
system copy-plan <plan> <target> [--overwrite]
system show   (plans: id, title, file, recent; plan; changes)
system revert
```
