# D7 option A: The level's own read

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop ViewModels | `MapLevelViewModel.cs` | + `virtual Task<bool> IsStillThere()`: true by default, and false once the level is closed |
| Desktop ViewModels | `ComponentLevelViewModel.cs` | override: the component is in `OpenSystem.Current.Components` |
| Desktop ViewModels | `CodeLevelViewModel.cs` | override: runs `CodeMapFor` for its scope through `MapActivity`; gone when the read says the scope is gone (as `IsScopeGone` does) |
| Desktop ViewModels | `MethodFlowLevelViewModel.cs` | override: runs `MethodFlowFor` with nothing opened through `MapActivity`; gone on `DomainRuleException` |
| Desktop ViewModels | `SystemMapViewModel.cs` | Back, Forward and picking from the list await `place.Level.IsStillThere()` before setting `Level`; when gone, show `MapText.PlaceGone` and `history.Drop(place)` |
| Desktop Text | `MapText.cs` | + `PlaceGone` |

## Trade-offs

- ✅ No new Core API. "Gone" is the same rule the level already uses.
- ✅ The architect never sees the gone place.
- ⚠️ A code or flow place is read twice: once to check, once to show.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel { +IsStillThere() NEW }
  class ComponentLevelViewModel { +IsStillThere() NEW }
  class CodeLevelViewModel { +IsStillThere() NEW }
  class MethodFlowLevelViewModel { +IsStillThere() NEW }
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- MethodFlowLevelViewModel
  SystemMapViewModel --> NavigationHistory
  SystemMapViewModel --> MapLevelViewModel
  CodeLevelViewModel --> IOpenSystem : CodeMapFor
  MethodFlowLevelViewModel --> IOpenSystem : MethodFlowFor
```

## Flow

```mermaid
flowchart LR
  Back[Back] --> P[history: previous place]
  P --> Chk[place.Level.IsStillThere via MapActivity]
  Chk -- yes --> Show[Level = place.Level; history moves]
  Chk -- no --> Msg[ShowError PlaceGone; history.Drop place; stay]
```
