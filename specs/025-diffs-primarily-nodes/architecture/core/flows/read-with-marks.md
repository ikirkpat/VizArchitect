# Flow: a map read sets the marks (request 2, 3.1, 3.1.1, 3.2, 4, 5, 5.1, 5.2, 5.3, 6)

Covers `CodeMapFor`, `MethodFlowFor` and `Current` (the world). The command-line app's diffs-only
read goes through the same path and doesn't use the marks.

```mermaid
flowchart TB
  subgraph Callers
    D[Desktop level reload]
    C[CLI map show / flow show, unchanged]
  end
  subgraph Api[Core.Api]
    R[CodeMapFor / MethodFlowFor / Current]
  end
  subgraph Core[Core: CodeMaps + ApiAdapters + Planning]
    B[CodeMapBuilder / MethodFlowBuilder / world]
    T[LineTally: IsWhollyRemoved per line NEW]
    P{plan open?}
    F[DiffFocus.Focus: four kept sets CHANGED]
    L{DiffsOnly request?}
    X[drop boxes outside today's kept set + their lines]
    M[Mapper → DTO: DiffMarks, IsWhollyRemoved CHANGED]
  end
  D --> R
  C --> R
  R --> B --> T --> P
  P -- no --> M
  P -- yes --> F --> L
  L -- no --> M
  L -- yes --> X --> M
  M --> D
  M --> C
```
