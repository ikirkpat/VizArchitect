# D2 option A: Every member detail counts

## Changes

| Layer | File | Change |
|---|---|---|
| Core, Planning | `Planning/PlanFields.cs` CHANGED | `IsSignatureField(name)`: true for `id`, `name`, `kindLabel`, or a name starting with `detail.`. |
| Core, Planning | `Planning/ChangeFollowers.cs` (D1) | A member's `Changed` entry with any signature field marks its followers. |
| CodePort, adapters | — | Unchanged. |

## API contract change

None.

## Trade-offs

- ✅ One rule in one place, no port change, no adapter lookup while reading statuses.
- ✅ Right for C#, the only adapter.
- ⚠️ A future adapter's non-signature member detail would mark callers too, until moved to B.

## Shape

```mermaid
classDiagram
  class PlanFields {
    +Id
    +Name
    +KindLabel
    +DetailPrefix
    +IsSignatureField(name) bool NEW
  }
  class ChangeFollowers {
    <<NEW>>
  }
  ChangeFollowers --> PlanFields
```

```mermaid
flowchart LR
  subgraph Planning
    F[ChangeFollowers: member entry Changed?] --> G{any IsSignatureField?}
    G -- yes --> M[mark links, callers, steps]
    G -- no --> N[mark nothing]
  end
```
