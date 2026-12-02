# CLI contract (VizArchitect.App.Cli)

Every command's arguments, other options, results and failure kinds are unchanged except as below.

## [CHANGED] Global option: `--system <file>` (replaces `--folder <folder>`)

| | |
|---|---|
| Option | `--system <path>`: the system file (`.vas`), relative to the current folder |
| Default | the one `.vas` file in the current folder |
| [REMOVED] | `--folder <path>` (System.CommandLine then reports it as `usage`) |
| Taken by | every command that works on a system: every `list`, `show`, `add`, `edit`, `remove`, `link …`, `code …`, `code-location …`, `map show`, `find`, `lock`, `unlock`, `system show`, `system edit` |
| Not taken | `system create`, `describe`, `man` (as today with `--folder`) |
| Failure `folder` | not a `.vas` file · no such file · folder has no `.vas` file · folder has several · unreadable |

## `system create <folder>`

| | |
|---|---|
| Arguments | `<folder>` unchanged: empty or not there yet |
| Result | `{ system }` unchanged |
| On disk | [CHANGED] `<folder>/<id>.vas` (was `system.json`) |
| Failure `rule` | [CHANGED] folder already holds a `.vas` file, or isn't empty |

## `system edit --id <new-id>`

| | |
|---|---|
| Result | `{ system }` unchanged |
| On disk | [CHANGED] `<old-id>.vas` → `<new-id>.vas` straight away |

## `lock` / `unlock`

| | |
|---|---|
| Options | [CHANGED] `--system` in place of `--folder`; `--session` (unlock) unchanged |
| Result | unchanged |
| Failure `folder` | [CHANGED] as for `--system` above |
