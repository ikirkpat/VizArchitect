# Flow: remove several items at once (request 1.8.2, D3)

```mermaid
flowchart LR
  Caller([Desktop Delete with several selected]) --> A
  subgraph Api[ApiAdapters]
    A[OpenSystemApi.RemoveItems refs] --> B[build one per-kind remove change per ref: component, build unit, external system, link, code node, package, group]
    B --> P{plan open?}
    P -- no --> R[RemoveItemsChange wrapping them]
    P -- yes --> E[one SetPlanEntryChange folding every remove edit]
  end
  subgraph Editing
    R --> Apply[OpenSystem.Apply once]
    E --> Apply
  end
  subgraph Systems
    Apply --> S[each removal through its SoftwareSystem method; items already gone are skipped; refused ones collected]
  end
  S --> Ch[Changed once] --> Caller
  S -. any refused .-> X[DomainRuleException naming them, after the rest are removed]
```

`RemoveItemsChange.FilesToWrite` and `FilesToDelete` merge the wrapped changes' lists.
