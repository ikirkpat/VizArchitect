# D6 option A: Points at the kept level

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop ViewModels | `NavigationHistory.cs` [NEW] | a list of `HistoryPlace` (the level, its name) and a current index. `Visit(level)`, `Back()`, `Forward()`, `JumpBack(place)`, `Drop(place)`, `CanGoBack`, `CanGoForward`, `BackPlaces` |
| Desktop ViewModels | `SystemMapViewModel.cs` | `OnLevelChanged` calls `history.Visit` unless the change came from history. + `GoBack`, `GoForward`, `GoBackTo(place)` commands |
| Desktop Map | `MapCanvas.cs` | no change: it already brings back each level's zoom, scroll and spots |

## Trade-offs

- ✅ No new screen state; the selection, zoom and scroll come back because they never went away.
- ✅ The history is a small list of references.
- ⚠️ The same level visited twice comes back as it was last left, for both entries.

## Class diagram

```mermaid
classDiagram
  class NavigationHistory { +Visit(level) +Back() +Forward() +JumpBack(place) +Drop(place) +BackPlaces NEW }
  class HistoryPlace { +Level MapLevelViewModel +Name NEW }
  class SystemMapViewModel { +GoBack +GoForward +GoBackTo CHANGED }
  SystemMapViewModel --> NavigationHistory
  NavigationHistory --> HistoryPlace
  HistoryPlace --> MapLevelViewModel
```

## Flow

```mermaid
flowchart LR
  Back[Back] --> H[NavigationHistory.Back: previous place] --> L[Level = place.Level]
  L --> C[MapCanvas shows the level's kept zoom, scroll, selection]
```
