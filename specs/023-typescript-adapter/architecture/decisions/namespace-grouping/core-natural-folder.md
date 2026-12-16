# Option: Core, natural grouping by folder means always by folder

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `CodeMaps/CodeIndex.cs` | [CHANGED] `GroupingFor`: a package by namespace (as today); a build unit whose language's natural grouping is by folder, by folder; anything else as asked |
| Core | where `CodeIndex` is built | [CHANGED] hands it each owner's natural grouping (from `NaturalGroupings`) |
| Core | `Systems/NaturalGroupings.cs` | [CHANGED] doc comment: a language grouped by folder is always shown by folder |

## Trade-offs

- ✅ No port change; C# untouched (natural grouping by namespace).
- ✅ Reuses the hook packages already use.
- ⚠️ "Natural grouping by folder" now also means "has no namespaces". True for TypeScript; a future
  language might need the two told apart.

## Class diagram

```mermaid
classDiagram
  class CodeIndex { ChildrenOf(); AncestorsOf(); -GroupingFor() [CHANGED] }
  class NaturalGroupings { For() }
  CodeIndex ..> NaturalGroupings : owner groupings
```

## Flow: show a level grouped by namespace

```mermaid
flowchart LR
  subgraph App
    V[map view] -->|grouping=namespace| API[IOpenSystem.CodeMap]
  end
  subgraph Core
    API --> IDX[CodeIndex.ChildrenOf]
    IDX --> G{owner?}
    G -->|package| NS[namespace]
    G -->|natural=folder| F[folder]
    G -->|else| Asked[as asked]
  end
```
