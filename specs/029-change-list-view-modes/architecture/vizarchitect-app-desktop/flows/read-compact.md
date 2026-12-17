# Flow: Read the list in Compact mode (action 3)

```mermaid
flowchart LR
  subgraph Views
    P[PlanChangesPanel tree: name, kind, status, path]
  end
  subgraph ViewModels
    VM[PlanChangesViewModel.Reload] --> L[PlanChangeLayout.Lay Compact]
    L --> F{only child, parent not IsOwnChange, both foldable kinds?}
    F -->|yes| J[join run, keep last entry]
    F -->|no| K[own line]
    J --> PP[PlanChangePath.Of run above]
    PP --> I[PlanChangeItemViewModel with Path]
    K --> I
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

Folding reads the tree, not what's open: a folded line's arrow opens or closes its last entry
only (`PlanChangeExpansion`, keyed by that entry's item).
