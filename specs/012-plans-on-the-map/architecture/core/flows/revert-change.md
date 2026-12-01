# Core flow: revert a change (request 3.5)

```mermaid
flowchart LR
  subgraph Api
    A[IOpenSystem.RevertPlanItem item]
  end
  subgraph ApiAdapters
    B[OpenSystemApi]
  end
  subgraph Editing
    C[OpenSystem.Apply RevertPlanItemChange: takes edit lock]
  end
  subgraph Planning
    D[PlannedSystem.ItemsInside item: the item + everything inside it]
  end
  subgraph Systems
    E[SoftwareSystem.RemovePlanEntries plan, items]
  end
  A --> B
  B -- no plan open --> X[DomainRuleException]
  B --> C --> D --> E --> P[pending: plans/&lt;id&gt;.json]
  E -- no entry for item or inside it --> Y[DomainRuleException: nothing to revert]
```

- Reverting the open system's box drops every entry, which empties the plan.
- After a revert, `PlannedView` is rebuilt; entries elsewhere that relied on a reverted one (a link
  to a reverted new type) show as flagged.
- The desktop asks first, with the count of changes it'll drop, from `PlanChanges`; Core doesn't ask.
