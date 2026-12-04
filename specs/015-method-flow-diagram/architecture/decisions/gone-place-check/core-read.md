# D7 option B: A new Core read

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | + `bool HasPlace(PlaceRef place)` (read, any thread) |
| Core.Api | `PlaceRef.cs` [NEW] | a component ID, a `CodeScopeRef`, or a flow member `CodeBoxRef` |
| Core | `ApiAdapters/ReadSnapshot.cs` | answers from the system as shown: the item is there, and for a flow member, it still has a flow |
| Desktop ViewModels | `MapLevelViewModel.cs` + subclasses | + `PlaceRef? Place` |
| Desktop ViewModels | `SystemMapViewModel.cs` | Back, Forward and the list call `HasPlace` through `MapActivity` before setting `Level` |

## API contract change

```text
bool HasPlace(PlaceRef place)   [NEW] (read, any thread)
PlaceRef: ComponentId ItemId?, Scope CodeScopeRef?, FlowMember CodeBoxRef?
```

## Trade-offs

- ✅ One cheap read; nothing is read twice.
- ⚠️ A new Core.Api method and DTO, used only by the desktop's history.
- ⚠️ "Has a flow" is checked in a second place, besides `MethodFlowBuilder`.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem { +HasPlace(PlaceRef) NEW }
  class PlaceRef { +ComponentId +Scope +FlowMember NEW }
  class MapLevelViewModel { +Place PlaceRef NEW }
  SystemMapViewModel --> IOpenSystem
  SystemMapViewModel --> NavigationHistory
  IOpenSystem --> PlaceRef
```

## Flow

```mermaid
flowchart LR
  Back[Back] --> P[previous place] --> R[IOpenSystem.HasPlace via MapActivity]
  R -- yes --> Show[Level = place.Level]
  R -- no --> Msg[ShowError PlaceGone; Drop; stay]
```
