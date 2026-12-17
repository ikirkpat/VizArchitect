# Flow: Keep the list up to date (action 5)

```mermaid
flowchart LR
  subgraph Core
    C[OpenSystem raises Changed / plan opens]
  end
  subgraph ViewModels
    SM[SystemMapViewModel] --> VM[PlanChangesViewModel.Reload]
    VM --> L[PlanChangeLayout.Lay window's ViewMode]
  end
  subgraph Views
    P[PlanChangesPanel]
  end
  C --> SM
  L --> P
```

Opening another plan keeps `ViewMode`; only expansion is forgotten, as today.
