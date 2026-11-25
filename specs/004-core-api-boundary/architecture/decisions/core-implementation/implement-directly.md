# Option: Implement directly

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Editing/SystemSessions.cs` | [CHANGED] implements `ISystemSessions`; `CreateNew`/`Open` return `IOpenSystem` (Core's tests cast back to `OpenSystem` or use a Core-only overload); `CheckFolder` returns `FolderCheckDto` |
| Core | `Editing/OpenSystem.cs` | [CHANGED] implements `IOpenSystem`: adds the per-action methods (building change classes), `Current` (mapping), and the Api's `Changed`; Core's own event is renamed (e.g. `ChangeApplied`) so both exist |
| Core | `Editing/SystemMapper.cs` | [NEW] `SoftwareSystem` → `SystemDto` |
| Core | `ServiceCollectionExtensions.cs`, `VizArchitectCoreOptions.cs` | [NEW] `AddVizArchitectCore` |
| Core tests | `Editing/*Tests.cs` | [CHANGED] follow the renamed event and changed return types |

## API contract change

None (the app has no HTTP API).

## Trade-offs

- ✅ One class per concept; no wrapper objects.
- ⚠️ `OpenSystem` grows by a dozen methods and two events, and its public surface mixes Core's
  `Apply`/`System` with the Api's DTO view.
- ⚠️ Core's existing tests change with it.
- ⚠️ `CheckFolder` would return a DTO inside Core too, or need two versions.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
  }
  class ISystemSessions {
    <<interface>>
  }
  class OpenSystem {
    System: SoftwareSystem
    Apply(change)
    ChangeApplied [RENAMED]
    Current: SystemDto [NEW]
    AddComponent ... [NEW]
    Changed: Api args [NEW]
  }
  class SystemSessions {
    CreateNew() IOpenSystem [CHANGED]
  }
  ISystemSessions <|.. SystemSessions
  IOpenSystem <|.. OpenSystem
```

## Flow: add a component

```mermaid
flowchart TB
  A[App: IOpenSystem.AddComponent] --> O
  subgraph Core
    O[OpenSystem.AddComponent → Apply AddComponentChange]
    O --> S[SoftwareSystem.AddComponent]
    S --> E[raise ChangeApplied and Api Changed]
  end
  E --> R[App levels reload from Current]
```
