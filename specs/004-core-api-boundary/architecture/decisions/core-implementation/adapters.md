# Option: Adapters in Core

## Changes

| Layer | Files | Change |
|---|---|---|
| Core | `Api/SystemSessionsApi.cs` | [NEW] `ISystemSessions`; wraps `SystemSessions`; `CreateNew`/`Open` wrap the result in `OpenSystemApi`; `CheckFolder` maps `FolderCheck` → `FolderCheckDto` |
| Core | `Api/OpenSystemApi.cs` | [NEW] `IOpenSystem`; wraps one `OpenSystem`; each write method builds its change class and calls `Apply`; code location and `Save` pass through; `Current` maps via `SystemMapper`; subscribes to `OpenSystem.Changed` and raises its own with an `ItemIdChange` worked out from the change |
| Core | `Api/SystemMapper.cs` | [NEW] `SoftwareSystem` → `SystemDto` (and component, build unit) |
| Core | `Api/ServiceCollectionExtensions.cs`, `VizArchitectCoreOptions.cs` | [NEW] `AddVizArchitectCore(Action<VizArchitectCoreOptions>)` |
| Core | `Editing/`, `Systems/`, `Storage/`, `Settings/` | unchanged, except usings for types moved to Domain.Common |

## API contract change

None (the app has no HTTP API).

## Trade-offs

- ✅ `SystemSessions`, `OpenSystem` and their tests don't change.
- ✅ All mapping and change-building for the boundary is in one folder.
- ⚠️ Two classes per concept (`OpenSystem` and `OpenSystemApi`).
- ⚠️ `Current` builds a new snapshot each time it's read; cheap for the system sizes the map shows,
  and the app reads it once per change.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
  }
  class ISystemSessions {
    <<interface>>
  }
  class OpenSystemApi {
    -openSystem: OpenSystem
    Current → SystemMapper
    write methods → Apply(change)
    Changed → ItemIdChange
  }
  class SystemSessionsApi {
    -sessions: SystemSessions
  }
  class SystemMapper {
    ToDto(SoftwareSystem) SystemDto
  }
  class OpenSystem
  class SystemSessions
  ISystemSessions <|.. SystemSessionsApi
  IOpenSystem <|.. OpenSystemApi
  SystemSessionsApi --> SystemSessions
  SystemSessionsApi --> OpenSystemApi : creates
  OpenSystemApi --> OpenSystem
  OpenSystemApi --> SystemMapper
```

## Flow: add a component

```mermaid
flowchart TB
  A[App: IOpenSystem.AddComponent id, name, description] --> W
  subgraph Core
    W[OpenSystemApi.AddComponent] --> C[new AddComponentChange]
    C --> O[OpenSystem.Apply → SoftwareSystem.AddComponent]
    O -->|Core Changed| M[OpenSystemApi: IdChange = null,<br/>raise Api Changed]
  end
  M --> R[App levels reload from Current]
```
