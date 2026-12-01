# CLI flow: see the plan in every read, and its change list (request 2.3.1, 4.6, 6)

```mermaid
flowchart LR
  Agent([Agent]) --> A
  subgraph Commands
    A1[system show]
    A2[component / build-unit / external-system / link list, map show, find]
  end
  subgraph Running
    R[SystemFolderRunner.Read under the plan]
  end
  subgraph Api
    C[Current / CodeMapFor / Find: shown system, PlanStatus on each DTO]
    P[Plans, PlanChanges]
  end
  subgraph Output
    M[OutputMapper + PlanStatusText: planStatus, planProblem]
    T[PlanOutput, PlanChangeOutput tree]
    W[AnswerWriter: planId]
  end
  A3[describe / man] --> DOC[CliText + command metadata: plan options, planId, planStatus, planProblem, new verbs] --> W
  A1 --> R
  A2 --> R
  R --> C --> M --> W
  A1 -.-> P --> T --> W
  W --> Agent
```

- A scoped read (`map show --scope …`, `find --scope …`) gets only what that scope's view shows,
  because Core works it out from the shown system the same way it does for the actual state.
- With no plan, `planStatus` is left out and `system show` adds only `plans`.
