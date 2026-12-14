# Flow: a map read sets both marks (request 2, 3.1, 3.1.1, 3.2, 4, 5)

Covers `CodeMapFor`, `MethodFlowFor` and `Current` (the world). The command-line app's diffs-only
read goes through the same path and doesn't use the second mark.

```mermaid
flowchart TB
  subgraph Callers
    D[Desktop level reload]
    C[CLI map show / flow show, unchanged]
  end
  subgraph Api[Core.Api]
    R[CodeMapFor / MethodFlowFor / Current]
  end
  subgraph Core[Core: ApiAdapters + Planning]
    B[CodeMapBuilder / MethodFlowBuilder / world]
    P{plan open?}
    F[DiffFocus.Focus: kept set and primary kept set CHANGED]
    L{DiffsOnly request?}
    X[drop boxes outside the kept set + their lines]
    M[Mapper → DTO: IsOutsideDiffs, IsOutsidePrimaryDiffs NEW]
  end
  D --> R
  C --> R
  R --> B --> P
  P -- no --> M
  P -- yes --> F --> L
  L -- no --> M
  L -- yes --> X --> M
  M --> D
  M --> C
```
