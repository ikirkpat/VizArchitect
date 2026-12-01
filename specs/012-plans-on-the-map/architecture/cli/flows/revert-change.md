# CLI flow: revert a change (request 3.5)

```mermaid
flowchart LR
  Agent([Agent]) --> A
  subgraph Commands
    A[system / component / build-unit / external-system / link / code / package revert]
  end
  subgraph Running
    B[item's usual positional identity → PlanItemRef]
    C[SystemFolderRunner.Change under the plan]
  end
  subgraph Api
    D[IOpenSystem.RevertPlanItem]
  end
  A --> B --> C --> D
  D -- no plan / nothing to revert --> X[rule failure, with planId]
  D --> E["Save → empty answer, planId"]
  E --> Agent
```

The command line doesn't ask before reverting a box with changes inside it; reverting is what the
agent asked for, and `system show` lists what's inside first.
