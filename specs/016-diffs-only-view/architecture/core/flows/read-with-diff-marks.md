# Flow: a map read marks and leaves out (request 2, 3, 4.2, 4.3, 8, 8.3)

Covers `CodeMapFor` and `MethodFlowFor`. The world's marks follow the same rule, computed when
`Current` is mapped.

```mermaid
flowchart TB
  subgraph Callers
    D[Desktop level reload]
    C[CLI map show / flow show]
  end
  subgraph Api[Core.Api]
    R[CodeMapFor / MethodFlowFor + DiffsOnly]
  end
  subgraph Core[Core: ApiAdapters + Planning]
    S[ReadSnapshot: Shown, Index, Planned]
    G{DiffsOnly and no plan open?}
    E[throw DomainRuleException]
    B[CodeMapBuilder / MethodFlowBuilder]
    P{plan open?}
    F[DiffFocus: diff nodes, ⊕ line neighbours, ⊕ holders]
    L{DiffsOnly?}
    X[drop outside boxes + their lines; mark HasLeftOutNeighbors]
    M[Mapper → DTO with IsOutsideDiffs]
  end
  D --> R
  C --> R
  R --> S --> G
  G -- yes --> E --> C
  G -- no --> B --> P
  P -- no --> M
  P -- yes --> F --> L
  L -- no --> M
  L -- yes --> X --> M
  M --> D
  M --> C
```
