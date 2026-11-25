# Option: Request DTOs and one Apply

## Changes

| Layer | Files | Change |
|---|---|---|
| Core.Api | `ISystemSessions.cs` | [NEW] as in the other option |
| Core.Api | `IOpenSystem.cs` | [NEW] reads as in the other option; writes: `Apply(SystemChangeRequest)`, `Save`, the three code location methods; `Changed` event carrying the applied request |
| Core.Api | `Requests/*.cs` | [NEW] abstract `SystemChangeRequest` and one record per edit: `EditSystemDetailsRequest`, `AddComponentRequest`, `EditComponentRequest`, `RemoveComponentRequest`, `AddBuildUnitRequest`, `EditBuildUnitRequest`, `RemoveBuildUnitRequest` |
| Core.Api | `Dtos/*.cs` | [NEW] `SystemDto`, `ComponentDto`, `BuildUnitDto`, `CodeLocationsDto`, `FolderCheckDto`, `OpenSystemChangedEventArgs` |
| Core | Api implementation | maps each request to its change class (a `switch` on the request type) |
| App | view models | build a request and `Apply` it; read the request from `Changed` for `PreviousKey` |

## API contract change

None (the app has no HTTP API). The C# contract:

```text
IOpenSystem
  (reads as in method-per-action)
  Apply(request: SystemChangeRequest)                                     throws DomainRuleException
  Save(folderPath: string?) -> Task ; SetMachineCodeLocation / SetSharedCodeLocation / PickCodeLocationSource
  event Changed: OpenSystemChangedEventArgs { Request: SystemChangeRequest? }
AddBuildUnitRequest(ComponentId, Id, Name, Description?, CodePath?) ... one record per edit
```

## Trade-offs

- ✅ Closest to today's code: the app's "build a change, apply it" calls change only in type names.
- ✅ Requests are plain data, easy to log, queue or replay later.
- ⚠️ Core's change model is mirrored in the Api: every new kind of edit adds a request type and a
  mapping branch in Core.
- ⚠️ `Apply` takes a base type, so a request Core doesn't know about fails only at run time.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    Current: SystemDto
    Apply(SystemChangeRequest)
    Save / code location methods
    Changed: request applied
  }
  class SystemChangeRequest {
    <<abstract>>
  }
  class AddBuildUnitRequest
  class EditBuildUnitRequest
  class EditComponentRequest
  SystemChangeRequest <|-- AddBuildUnitRequest
  SystemChangeRequest <|-- EditBuildUnitRequest
  SystemChangeRequest <|-- EditComponentRequest
  IOpenSystem --> SystemChangeRequest
```

## Flow: rename a build unit

```mermaid
flowchart TB
  U((Architect)) --> R
  subgraph App
    R[RenameBuildUnitDialogViewModel.Accept:<br/>new EditBuildUnitRequest]
    L[ComponentLevelViewModel.Reload:<br/>request → PreviousKey]
  end
  subgraph Api["Core.Api"]
    I[IOpenSystem.Apply request]
  end
  subgraph Core
    M[switch request → EditBuildUnitChange,<br/>OpenSystem.Apply]
  end
  R --> I --> M -->|Changed with request| L
```
