# Desktop flow: revert a change (request 3.5)

```mermaid
flowchart LR
  Architect([Architect]) --> A
  subgraph Views
    A[Revert Change: change-list entry or box / line menu]
    C[ConfirmDialog: drops N changes]
  end
  subgraph ViewModels
    V[PlanChangeItemViewModel / MapLevelViewModel]
    N[count of changes at and inside the item, from PlanChanges]
  end
  subgraph Api
    R[IOpenSystem.RevertPlanItem]
  end
  A --> V --> N
  N -- more than one --> C -- confirmed --> R
  N -- one --> R
  R -- Changed --> U[map, change list re-read]
```

Revert Change shows only on boxes and lines whose status isn't unchanged, and only while a plan is
open.
