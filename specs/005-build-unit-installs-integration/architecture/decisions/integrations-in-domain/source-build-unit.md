# Option: On the source build unit

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/Integration.cs` | [NEW] `SourcePointId`, `TargetBuildUnitId`, `TargetPointId`, `PatternId` (the source is the build unit that holds it) |
| Domain | `Systems/BuildUnit.cs` | [CHANGED] `Integrations` (outgoing); a copy method to change them |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `AddIntegration`, `RemoveIntegration`, `LinkTargetsFor`; `EditBuildUnit` keeps its own links and re-points other build units' links on an ID change; `RemoveBuildUnit` drops links pointing at it from other build units |
| Editing | `Changes/AddIntegrationChange.cs`, `RemoveIntegrationChange.cs` | [NEW] |
| Api | `IntegrationDto`, `BuildUnitDto.Integrations` | [NEW] / [CHANGED] |

## API contract change

`BuildUnitDto` gains `Integrations: IReadOnlyList<IntegrationDto>` (outgoing).

## Trade-offs

- ✅ Reads like a project file's references: a build unit lists what it uses.
- ✅ Removing the source removes its outgoing links for free.
- ⚠️ The loop check and "re-point on ID change" still walk every build unit's list.
- ⚠️ `EditBuildUnit` rebuilds the build unit, so it must carry its links over.
- ⚠️ Links across components (OQ10) need the target's component too.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    AddIntegration(componentId, sourceId, Integration) [NEW]
    RemoveIntegration(...) [NEW]
    LinkTargetsFor(...) [NEW]
  }
  class BuildUnit {
    Integrations [NEW] outgoing
    WithIntegrations() [NEW]
  }
  class Integration {
    [NEW]
    SourcePointId
    TargetBuildUnitId
    TargetPointId
    PatternId
  }
  SoftwareSystem *-- BuildUnit
  BuildUnit "1" *-- "*" Integration
```

## Flow: make a link

```mermaid
flowchart LR
  A[AddIntegrationChange.ApplyTo] --> S[SoftwareSystem.AddIntegration]
  S --> R{rules, walking every build unit's links}
  R -->|no| E[DomainRuleException]
  R -->|yes| B[source build unit = WithIntegrations]
```
