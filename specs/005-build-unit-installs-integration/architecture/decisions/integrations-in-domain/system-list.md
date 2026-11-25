# Option: A list on the system

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/Integration.cs` | [NEW] `Source`, `SourcePointId`, `Target`, `TargetPointId`, `PatternId` |
| Domain | `Systems/BuildUnitRef.cs` | [NEW] `ComponentId`, `BuildUnitId` |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `Integrations`; `AddIntegration`, `RemoveIntegration`, `LinkTargetsFor`; `RemoveBuildUnit` / `RemoveComponent` drop links touching them; `EditBuildUnit` re-points links on an ID change; `EditComponent` re-points links on an ID change; `Restore` takes links |
| Editing | `Changes/AddIntegrationChange.cs`, `RemoveIntegrationChange.cs` | [NEW] |
| Api | `IntegrationDto`, `SystemDto.Integrations` | [NEW] / [CHANGED] |

## API contract change

`SystemDto` gains `Integrations: IReadOnlyList<IntegrationDto>`.

## Trade-offs

- ✅ One list for every rule: loop walk, duplicates, clean-up on remove and ID change.
- ✅ Links across components (OQ10) need no move later.
- ✅ Build units and components stay as they are; no list to carry over when they're rebuilt.
- ⚠️ Removing a component must remove its links by hand (one filter).
- ⚠️ Each end names its component, though today both ends are always in the same one.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    Components
    Integrations [NEW]
    AddIntegration(Integration) [NEW]
    RemoveIntegration(Integration) [NEW]
    LinkTargetsFor(source, sourcePointId) [NEW]
    RemoveBuildUnit() [CHANGED] drops its links
    RemoveComponent() [CHANGED] drops its links
    EditBuildUnit() / EditComponent() [CHANGED] re-point links
  }
  class Integration {
    [NEW]
    Source: BuildUnitRef
    SourcePointId
    Target: BuildUnitRef
    TargetPointId
    PatternId
  }
  class BuildUnitRef {
    [NEW]
    ComponentId
    BuildUnitId
  }
  SoftwareSystem "1" *-- "*" Integration
  Integration --> BuildUnitRef
```

## Flow: make a link

```mermaid
flowchart LR
  A[AddIntegrationChange.ApplyTo] --> S[SoftwareSystem.AddIntegration]
  S --> R{both build units exist?<br/>points on build units, pair in pattern?<br/>not linked already? no loop?}
  R -->|no| E[DomainRuleException]
  R -->|yes| L[Integrations.Add]
```
