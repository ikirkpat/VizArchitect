# Flow: connect regions (breakdown 16)

```mermaid
flowchart LR
  A([Agent]) --> L[link targets, add, remove, revert]
  subgraph Running
    L --> T[ScopeText: region ends] --> R[SystemFolderRunner]
  end
  subgraph Api[Core.Api]
    R --> G[LinkTargetsFor]
    R --> W[AddIntegration, RemoveIntegration, RevertPlanItem]
    W --> S[Save]
  end
  G --> P[Print targets with reasons]
  S --> P2[Print the link]
```
