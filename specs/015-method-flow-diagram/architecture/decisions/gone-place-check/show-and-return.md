# D7 option C: Show it, then come back

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop ViewModels | `SystemMapViewModel.cs` | Back sets `Level` straight away. When that level reports gone (`IsScopeGone`, or a flow's `DomainRuleException`), the map sets `Level` back to where the architect was, shows `MapText.PlaceGone`, and drops the place, instead of going up to the component |
| Desktop ViewModels | `MethodFlowLevelViewModel.cs` | + `IsMemberGone`, like `IsScopeGone` |

## Trade-offs

- ✅ Least code; nothing is read twice.
- ⚠️ The gone place shows for a moment, then the map jumps back.
- ⚠️ Two paths now react to a gone scope (from history, or not), each in its own way.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel { -ReturnFromGonePlace() NEW }
  class MethodFlowLevelViewModel { +IsMemberGone NEW }
  SystemMapViewModel --> NavigationHistory
  SystemMapViewModel --> MethodFlowLevelViewModel
```

## Flow

```mermaid
flowchart LR
  Back[Back] --> L[Level = place.Level] --> R[level reloads]
  R -- gone --> J[Level = where they were; ShowError; Drop]
  R -- fine --> Done[shown]
```
