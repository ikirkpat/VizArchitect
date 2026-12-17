# Flow: Read the list in Minimal mode (action 4)

```mermaid
flowchart LR
  subgraph Views
    P[PlanChangesPanel: flat lines, no arrows]
  end
  subgraph ViewModels
    VM[PlanChangesViewModel.Reload] --> L[PlanChangeLayout.Lay Minimal]
    L --> W[walk tree in order]
    W --> O{IsOwnChange?}
    O -->|yes| PP[PlanChangePath.Of ancestors below system]
    O -->|no| S[skip, keep walking]
    PP --> I[PlanChangeItemViewModel, no children]
  end
  subgraph CoreApi[Core.Api]
    A[IOpenSystem.PlanChanges: tree + IsOwnChange]
  end
  subgraph Core
    T[PlanChangeTree.Build]
  end
  VM --> A --> T
  I --> P
```
