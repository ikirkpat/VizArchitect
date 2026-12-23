# D8 option B: Verbs of their own

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `RegionCommands.cs` [NEW] | `divide`, `fit`, `surround`, `release` |
| Commands | `CommandNames.cs` [CHANGED] | the new verbs |
| Text, Docs | `CliText.cs`, `docs/cli/` [CHANGED] | their help |

## API contract change

| Command | Takes |
|---|---|
| `region divide <outer> <id>` | `--name` (required), `--description`, `--color`, `--level` |
| `region fit <id>` | turns a nested region into a sub-region |
| `region surround <outer> <inner>` | — |
| `region release <inner>` | takes it out of the middle |

## Trade-offs

- ✅ Each command takes only what it needs, so there are no bad mixes.
- ⚠️ Four verbs no other group has.
- ⚠️ Nesting stays an option (`--parent`) while surrounding is a verb, which is harder to guess.

## Class diagram

```mermaid
classDiagram
  class RegionCommands {
    [NEW]
    divide, fit
    surround, release
    share-equally
  }
```

## Flow: divide or surround

```mermaid
flowchart LR
  A([Agent]) --> C[region divide, fit, surround or release] --> R[SystemFolderRunner.Change]
  R --> W["AddSubRegion, MakeSubRegion or SurroundRegion"] --> S[Save] --> P[Print the region]
```
