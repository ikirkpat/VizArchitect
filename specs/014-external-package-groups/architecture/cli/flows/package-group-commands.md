# Flow: package-group change commands (request 3.8, 4.5, 5.5)

```mermaid
flowchart LR
  Agent([Agent]) --> C
  subgraph Commands
    C[package-group add / edit / remove / join / leave / revert] --> V[read args and options into locals]
    V --> Run[SystemFolderRunner.Change call, change, answer]
  end
  subgraph Running
    Run --> O[open system, open plan if --plan, take lock]
  end
  subgraph Core[Core.Api]
    O --> W{verb}
    W -- add --> A[AddPackageGroup id, name, desc, names, home null]
    W -- edit --> E[EditPackageGroup]
    W -- remove --> R[RemovePackageGroup]
    W -- join --> J[MovePackagesToGroup names, id, null]
    W -- leave --> L[MovePackagesToGroup names, null, null]
    W -- revert --> Rv[RevertPlanItem ForPackageGroup or ForPackageMembership]
    A --> S[Save]
    E --> S
    R --> S
    J --> S
    L --> S
    Rv --> S
  end
  subgraph Output
    S --> M[OutputMapper.PackageGroupOf from Current.PackageGroups] --> Ans[AnswerWriter: ok, planId, result]
  end
  Ans --> Agent
```

A `DomainRuleException` (bad ID, taken name, no such group, no plan for revert) becomes `rule`.
