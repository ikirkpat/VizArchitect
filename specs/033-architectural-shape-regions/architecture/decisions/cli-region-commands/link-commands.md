# D5 option A: The link commands

## Changes

| Layer | File | Change |
|---|---|---|
| Running | `ScopeText.cs`, `LinkText.cs` [CHANGED] | read and write `region:<id>` link ends |
| Text | `CliText.cs` [CHANGED] | the `link` help names region ends |
| Docs | `docs/cli/` [CHANGED] | region examples for `link` |

## API contract change

| Command | Change |
|---|---|
| `link add`, `remove`, `revert`, `targets` | `<source>` and `<target>` also take `region:<id>` |
| `link list` | includes region connections |

## Trade-offs

- ✅ One way to work with every link; almost no new code.
- ✅ `link targets region:<id> --source-point <id>` lists what it can connect to, with reasons.
- ⚠️ Long commands: the points must be given though only one pair fits each kind.

## Class diagram

```mermaid
classDiagram
  class LinkCommands {
    unchanged
  }
  class ScopeText {
    [CHANGED]
    region end
  }
  LinkCommands ..> ScopeText
```

## Flow: connect two regions

```mermaid
flowchart LR
  Agent([Agent]) --> L[link add]
  subgraph Cli
    L --> T[ScopeText: region ends] --> R[SystemFolderRunner.Change]
  end
  subgraph Core
    R --> A[AddIntegration] --> S[Save]
  end
```
