# Flow: Remove a node under a plan, and revert it (request 1, 2, 4)

The remove itself doesn't change: it adds the node's `Removed` entry as today. What changes is how
the next read works out statuses.

```mermaid
flowchart LR
  subgraph Apps[Desktop / CLI unchanged]
    U[Remove, Delete, Remove Selected, CLI remove]
    RV[Revert in the change list, CLI revert]
  end
  subgraph Api[Core.Api / ApiAdapters unchanged]
    A[OpenSystemApi remove / revert]
  end
  subgraph Editing[Core Editing]
    SE[SetPlanEntryChange: PlanEditor.Fold adds Removed entry unchanged]
    RE[RevertPlanItemChange: drops the entry unchanged]
    OS[OpenSystem: rebuilds PlannedView CHANGED: with SignatureRule]
  end
  subgraph Planning[Core Planning]
    M[OverlayMerge.Build: MarkRemoved on the node unchanged]
    PS[PlannedSystem]
    W[WholeStatusOf CHANGED]
    W1{own entry removed / added?}
    W2{source chain removed?}
    W3{target chain removed? link NEW}
    W4{used member chain removed? step NEW}
    H[FindPlacesHoldingChanges: + parents of removed links and steps CHANGED]
  end
  subgraph Store[(plan file)]
    F[entries: only the node's removal]
  end

  U --> A --> SE --> F
  RV --> A --> RE --> F
  SE --> OS
  RE --> OS
  OS --> M --> PS
  PS --> W --> W1 -- no --> W2 -- no --> W3 -- no --> W4
  W1 -- added --> New[New]
  W1 -- removed --> Rem[Removed]
  W2 -- yes --> Rem
  W3 -- yes --> Rem
  W4 -- yes --> Rem
  PS --> H
```

- After a revert the node's entry is gone, so no chain finds a removed item and every link and
  step comes back with it (request 4).
- A link or step the plan already removes stays removed (its own entry, W1).
