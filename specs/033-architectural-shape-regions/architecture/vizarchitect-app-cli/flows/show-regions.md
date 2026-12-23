# Flow: list and show regions, and see them on a level (breakdown 15, 15.1)

```mermaid
flowchart LR
  A([Agent]) --> L[region list, region show]
  A --> M[map show]
  subgraph Commands
    L
    M
  end
  subgraph Running
    L --> R[SystemFolderRunner.Read]
    M --> S[ScopeText: world, region] --> R
  end
  subgraph Api[Core.Api]
    R --> C[Current: Regions, Integrations]
    R --> F[CodeMapFor: ShowsRegions true]
  end
  subgraph Output
    C --> O[OutputMapper.RegionOf]
    F --> O2[OutputMapper.CodeMapOf]
    O --> W[AnswerWriter]
    O2 --> W
  end
```

## Regions in the other commands (breakdown 12, 13.1)

```mermaid
flowchart LR
  A([Agent]) --> F[find]
  A --> Y[system show, with a plan]
  A --> C[comment list, show, add]
  subgraph Running
    F --> R[SystemFolderRunner.Read]
    Y --> R
    C --> T[ScopeText: region target] --> N[SystemFolderRunner.Read or ChangeNotes]
  end
  subgraph Api[Core.Api]
    R --> Fi[Find: ShowsRegions true]
    R --> P[PlanChanges: regions and their placements]
    N --> Th[Threads, StartThread]
  end
  Fi --> W[AnswerWriter]
  P --> W
  Th --> W
```
