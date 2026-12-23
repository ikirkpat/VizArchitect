# D5 option B: Verbs in the region group

## Changes

| Layer | File | Change |
|---|---|---|
| Commands | `RegionCommands.cs` [NEW] | also `connect`, `disconnect`, `revert-connection` |
| Commands | `CommandNames.cs`, `OptionNames.cs` [CHANGED] | the new verbs |
| Running | `ScopeText.cs` [CHANGED] | writes `region:<id>` ends for `link list` |
| Text, Docs | `CliText.cs`, `docs/cli/` [CHANGED] | the new commands |

## API contract change

| Command | Takes | Prints |
|---|---|---|
| `region connect <from> <to>` | `--kind depends-on\|results-in-calls-to` | `{ link }` |
| `region disconnect <from> <to>` | `--kind` | `{}` |
| `region revert-connection <from> <to>` | `--kind` | `{}` |

## Trade-offs

- ✅ Short, plain commands; the points are worked out from the kind.
- ⚠️ Region connections would be listed by `link list` but changed somewhere else.
- ⚠️ Three verbs no other group has, one of them only to tell it apart from the region's own `revert`.

## Class diagram

```mermaid
classDiagram
  class RegionCommands {
    [NEW]
    connect
    disconnect
    revert-connection
  }
  class RegionConnectionKind {
    [NEW]
    pattern and points
  }
  RegionCommands ..> RegionConnectionKind
```

## Flow: connect two regions

```mermaid
flowchart LR
  Agent([Agent]) --> L[region connect]
  subgraph Cli
    L --> T[Kind to pattern and points] --> R[SystemFolderRunner.Change]
  end
  subgraph Core
    R --> A[AddIntegration] --> S[Save]
  end
```
