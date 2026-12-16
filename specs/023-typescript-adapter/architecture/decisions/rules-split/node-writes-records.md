# Option: Node writes the port's records

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/src/` | [NEW] `projectLoader`, `symbolReader`, `callFinder`, `inheritanceFinder`, `flowReader` (+ `jsxSteps`, `helperInliner`, `innerFunctions`), `targetResolver`, `codeKeys`, `kindLabels`, `visibility`, `progress` |
| Adapter (.NET) | `ReadResultJson` | [NEW] JSON shapes mirroring the port's records, mapped to them |
| Adapter (.NET) | `NodeReader` | [NEW] passes each progress line to `IProgress`, then deserializes the result |

## Trade-offs

- ✅ Each rule sits next to the type checker it needs, like the C# adapter.
- ✅ The JSON is small: only what Core needs.
- ✅ .NET side is a thin, generic bridge.
- ⚠️ The rules are tested through the .NET integration tests (sample project in, records out), not
  by separate unit tests.
- ⚠️ The JSON shape must follow the port's records when they change.

## Class diagram

```mermaid
classDiagram
  class TypeScriptCodeAdapter { Read() }
  class NodeReader { Run() }
  class ReadResultJson { ToResult() }
  TypeScriptCodeAdapter --> NodeReader
  NodeReader --> ReadResultJson
  ReadResultJson ..> CodeReadResult
```

## Read flow

```mermaid
flowchart LR
  subgraph Node
    L[projectLoader] --> S[symbolReader] --> C[callFinder] --> I[inheritanceFinder] --> F[flowReader]
  end
  F -->|records JSON| N[NodeReader] --> J[ReadResultJson] -->|CodeReadResult| Core
```
