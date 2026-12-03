# Option B: One batch change

## Changes

| Layer | File | Change |
|---|---|---|
| Api | `IOpenSystem.cs` [CHANGED] | `RemoveItems(IReadOnlyList<PlanItemRef> items)` |
| Core / ApiAdapters | `OpenSystemApi` [CHANGED] | builds one `RemoveItemsChange`; under a plan, one `SetPlanEntryChange` folding every edit |
| Core / Changes | `RemoveItemsChange.cs` [NEW] | wraps the per-kind remove changes; merges their files |
| Desktop | levels [CHANGED] | `RemoveSelected` sends the shown selection as `PlanItemRef`s |

## API contract change

| Member | Kind | Shape |
|---|---|---|
| `RemoveItems(IReadOnlyList<PlanItemRef> items)` | write | `void`; `DomainRuleException` lists refused items, the rest are removed |

## Trade-offs

- ✅ One `Changed` and one map re-read.
- ⚠️ A change that wraps others breaks "each change class calls one `SoftwareSystem` method".
- ⚠️ Partial success inside one change needs new rules for which items went.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    RemoveItems(items)
  }
  class RemoveItemsChange {
    ApplyTo(system)
    FilesToWrite
    FilesToDelete
  }
  class ISystemChange {
    <<interface>>
  }
  ISystemChange <|.. RemoveItemsChange
  RemoveItemsChange o-- ISystemChange : wraps
```

## Flow: Delete with several selected

```mermaid
flowchart LR
  subgraph Desktop
    K[Delete key] --> R[Level.RemoveSelected] --> C[IOpenSystem.RemoveItems]
  end
  subgraph Core
    A[OpenSystemApi builds RemoveItemsChange] --> O[OpenSystem.Apply once] --> G[Changed once]
  end
  C --> A
```
