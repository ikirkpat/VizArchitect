# D8 option A: Options on add and edit

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `RegionCommands.cs` [NEW] | `--sub-region` and `--middle-of` on `add` and `edit` |
| Commands | `OptionNames.cs` [CHANGED] | the new options |
| Text, Docs | `CliText.cs`, `docs/cli/` [CHANGED] | their help |

## API contract change

| Command | Takes |
|---|---|
| `region add <id>` | `+ --sub-region` (needs `--parent`, and no `--shape` or `--hollow`), `--middle-of <id>` |
| `region edit <id>` | `+ --sub-region`, `--middle-of <id>` (empty takes it out) |

## Trade-offs

- ✅ Same style as `--parent`; no new verbs.
- ✅ `region edit` can change several things in one run, saved together or not at all.
- ⚠️ Some options can't be used together, so the app needs clear usage errors.

## Class diagram

```mermaid
classDiagram
  class RegionCommands {
    [NEW]
    add, edit: --sub-region, --middle-of
    share-equally
  }
```

## Flow: divide or surround

```mermaid
flowchart LR
  A([Agent]) --> C[region add or edit] --> R[SystemFolderRunner.Change]
  R --> W["AddSubRegion, MakeSubRegion or SurroundRegion"] --> S[Save] --> P[Print the region]
```
