# D6 option B: Its own copy

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop ViewModels | `NavigationHistory.cs` [NEW] | as in A, and each `HistoryPlace` also holds `SelectedKey` and a `ViewportSnapshot` (zoom, pan) |
| Desktop ViewModels | `SystemMapViewModel.cs` | before leaving a level, asks the view for the viewport and stores it on the current place; going back restores both |
| Desktop Map | `MapCanvas.cs`, `MapViewport.cs` | + `Snapshot()` and `Restore(snapshot)`, raised to the view model through the view |

## Trade-offs

- ✅ Each visit comes back exactly as it was left, even for the same level twice.
- ⚠️ Zoom state crosses from the map control into a view model, which the conventions keep in the
  view.
- ⚠️ More code: snapshots, plus wiring between view and view model.

## Class diagram

```mermaid
classDiagram
  class NavigationHistory { +Visit(level) +Back() +Forward() +JumpBack(place) NEW }
  class HistoryPlace { +Level +Name +SelectedKey +Viewport NEW }
  class MapCanvas { +Snapshot() +Restore() CHANGED }
  SystemMapViewModel --> NavigationHistory
  NavigationHistory --> HistoryPlace
  SystemMapViewModel ..> MapCanvas : through the view
```

## Flow

```mermaid
flowchart LR
  Leave[leaving a level] --> Snap[MapCanvas.Snapshot onto current place]
  Back[Back] --> H[previous place] --> L[Level = place.Level] --> R[select SelectedKey; MapCanvas.Restore]
```
