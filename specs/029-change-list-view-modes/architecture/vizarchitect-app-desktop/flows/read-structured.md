# Flow: Read the list in Structured mode (action 2)

```mermaid
flowchart LR
  subgraph Views
    P[PlanChangesPanel tree]
  end
  subgraph ViewModels
    VM[PlanChangesViewModel.Reload] --> L[PlanChangeLayout.Lay Structured: tree as is]
    L --> I[PlanChangeItemViewModel per entry, no path]
  end
  subgraph CoreApi[Core.Api]
    A[IOpenSystem.PlanChanges]
  end
  subgraph Core
    T[PlanChangeTree.Build]
  end
  VM --> A --> T
  I --> P
```

Unchanged for the user.
