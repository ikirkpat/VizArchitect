# Flow: Act on a line (actions 3.3, 4.3)

```mermaid
flowchart LR
  subgraph Views
    P[Line click / right-click Revert Change]
  end
  subgraph ViewModels
    I[PlanChangeItemViewModel: Change = last entry of run]
    J[SystemMapViewModel.JumpTo]
    R[PlanReverter.Revert]
  end
  subgraph CoreApi[Core.Api]
    RV[IOpenSystem.RevertPlanItem]
  end
  P --> I
  I -->|Jump / JumpIn| J
  I -->|Revert| R --> RV
```

Unchanged commands; a folded or Minimal line just carries the entry it stands for.
