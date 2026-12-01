# Desktop flow: the change list, and jumping to a change (request 4)

```mermaid
flowchart LR
  Architect([Architect]) --> E
  subgraph Views
    P[PlanChangesPanel: tree, collapsible, plan title on top]
    E[click an entry]
  end
  subgraph ViewModels
    C[PlanChangesViewModel.Reload on Changed]
    I[PlanChangeItemViewModel: label, color, what, problem]
    S[SystemMapViewModel.GoTo level, box: same as a Find result]
  end
  subgraph Api
    A[IOpenSystem.PlanChanges]
  end
  C --> A --> I --> P
  E --> I --> S --> M[level shown, box selected and centered]
```

For a line, the entry's `Level` and `Box` are its source item's, so the jump selects the source
(OQ11).
