# Option: A list on each component

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/Integration.cs` | [NEW] `SourceBuildUnitId`, `SourcePointId`, `TargetBuildUnitId`, `TargetPointId`, `PatternId` |
| Domain | `Systems/Component.cs` | [CHANGED] `Integrations`; `WithBuildUnits` keeps them; `WithIntegrations` |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `AddIntegration(componentId, …)`, `RemoveIntegration`, `LinkTargetsFor`; `RemoveBuildUnit` drops links touching it; `EditBuildUnit` re-points links on an ID change; `Restore` takes links per component |
| Editing | `Changes/AddIntegrationChange.cs`, `RemoveIntegrationChange.cs` | [NEW] |
| Api | `IntegrationDto`, `ComponentDto.Integrations` | [NEW] / [CHANGED] |

## API contract change

`ComponentDto` gains `Integrations: IReadOnlyList<IntegrationDto>`.

## Trade-offs

- ✅ "Both ends in the same component" holds by construction.
- ✅ Removing a component removes its links for free.
- ✅ Matches how request 003 placed build units.
- ⚠️ Links across components (OQ10) mean moving them to the system later.
- ⚠️ Every place that rebuilds a component (`WithBuildUnits`, `EditComponent`, `MoveComponentsTo`)
  must carry the links over.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    AddIntegration(componentId, Integration) [NEW]
    RemoveIntegration(componentId, Integration) [NEW]
    LinkTargetsFor(componentId, buildUnitId, sourcePointId) [NEW]
  }
  class Component {
    BuildUnits
    Integrations [NEW]
    WithIntegrations() [NEW]
  }
  class Integration {
    [NEW]
    SourceBuildUnitId
    SourcePointId
    TargetBuildUnitId
    TargetPointId
    PatternId
  }
  SoftwareSystem *-- Component
  Component "1" *-- "*" Integration
```

## Flow: make a link

```mermaid
flowchart LR
  A[AddIntegrationChange.ApplyTo] --> S[SoftwareSystem.AddIntegration]
  S --> R{rules within the component}
  R -->|no| E[DomainRuleException]
  R -->|yes| C[components i = component.WithIntegrations]
```
