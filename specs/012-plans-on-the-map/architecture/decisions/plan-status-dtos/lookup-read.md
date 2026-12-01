# Option B: A lookup read

DTOs stay as they are. `IOpenSystem.PlanStatusOf(PlanItemRef item)` answers one item's status (or
null with no plan open). A rolled-up line's status is asked for with its two ends and pattern.
Front ends call it for each item they show.

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `PlanStatus.cs` [NEW] | enum |
| Api | `PlanStatusDto.cs`, `PlanItemRef.cs` [NEW] | the status, and a reference to any item (component, build unit, external system, package, code node, link, rolled-up line) |
| Api | `IOpenSystem.cs` | `PlanStatusOf(PlanItemRef)` |
| Core / ApiAdapters | `OpenSystemApi` | answers from `PlannedSystem`; rolled-up lines recomputed per ask |
| Desktop | `MapBoxViewModel`, `MapLineViewModel`, `FoundItemViewModel` | call `PlanStatusOf` when built |
| CLI | every output mapping | calls `PlanStatusOf` per item |

## API contract change

| Member | Kind | Shape |
|---|---|---|
| `PlanStatusOf(PlanItemRef item)` | read | `PlanStatusDto?` |
| `PlanItemRef` [NEW] | value | `Kind`, `Box: CodeBoxRef?`, `ItemId?`, `ComponentId?`, `Link: IntegrationRef?`, `Line: (From, To, Pattern)?` |

## Trade-offs

- ✅ No DTO changes; front ends that don't show plans never see the field.
- ⚠️ Every front end joins statuses to what it shows, and does it the same way twice (desktop and CLI).
- ⚠️ A rolled-up line's status depends on what's expanded, so the lookup needs the map's context
  again, which `CodeMapFor` already had.
- ⚠️ Many calls per map draw.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    PlanStatusOf(item) PlanStatusDto
  }
  class PlanItemRef
  class PlanStatusDto {
    Statuses
    Problem
  }
  IOpenSystem ..> PlanItemRef
  IOpenSystem ..> PlanStatusDto
```

## Flow: color a box

```mermaid
flowchart LR
  subgraph Desktop
    A[CodeLevelViewModel] --> B[MapBoxViewModel] --> C[IOpenSystem.PlanStatusOf box]
  end
  subgraph Core
    D[OpenSystemApi.PlanStatusOf] --> E[PlannedSystem.StatusOf]
  end
  C --> D
  E --> B
```
