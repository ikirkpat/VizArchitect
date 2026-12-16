# Option: Node helper process

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (.NET) | `TypeScriptCodeAdapter` | [NEW] checks the path, starts the reader, returns its result |
| Adapter (.NET) | `NodeReader` | [NEW] finds `node` on `PATH`, starts `node <reader> <path>`, reads progress lines and the JSON result, turns a missing `node` or a crash into a problem |
| Adapter (Node) | `reader/` | [NEW] the reader script: loads the project with the TypeScript compiler, reads it, writes progress and the result |
| Apps | `src/Apps/Directory.Build.targets` | [CHANGED] keeps the reader folder as real files beside a single-file app, like `BuildHost-*` |

## Trade-offs

- ✅ The real compiler and type checker, at Node's speed.
- ✅ The same pattern as Roslyn's build host: a helper process started from files beside the app.
- ✅ A crash in the reader can't take the app down.
- ⚠️ Two languages in one adapter (.NET and JavaScript or TypeScript).
- ⚠️ A small protocol between them (progress lines, then a JSON result) to keep in step.

## Read flow

```mermaid
flowchart LR
  subgraph Core
    Run[GenerationRun]
  end
  subgraph Adapter[CodePort.TypeScript .NET]
    A[TypeScriptCodeAdapter] --> N[NodeReader]
  end
  subgraph Node[node process]
    R[reader] --> TSC[TypeScript compiler]
  end
  Run -->|Read path, progress| A
  N -->|start node| R
  R -->|progress lines, JSON result| N
  TSC -->|reads| Disk[(project files, node_modules)]
  A -->|CodeReadResult| Run
```

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter { <<interface>> }
  class TypeScriptCodeAdapter { Read() }
  class NodeReader { Run() }
  ICodeAdapter <|.. TypeScriptCodeAdapter
  TypeScriptCodeAdapter --> NodeReader
```
