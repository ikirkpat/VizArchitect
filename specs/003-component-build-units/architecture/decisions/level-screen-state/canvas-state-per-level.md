# Option: One canvas, state per level

## Changes

| Layer | Files | Change |
|---|---|---|
| Views | `Map/MapCanvas.cs` | [CHANGED] new `Level` property (`MapLevelViewModel`); `Boxes` and `SelectedBox` read from it; keeps a `LevelScreenState` per level in a `ConditionalWeakTable`; on a level switch, swaps to that level's state and resets its view if the new level is deeper (`Depth`); no longer resets on a new `Boxes` collection |
| Views | `Map/LevelScreenState.cs` | [NEW] one level's `BoxPlacements` and `MapViewport` |
| Views | `Views/SystemMapView.axaml` | [CHANGED] `Level="{Binding Level}"` instead of `Boxes` / `SelectedBox` |
| View models | `ViewModels/MapLevelViewModel.cs` | `Depth` (System 0, Component 1) |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ One canvas, one pair of menus, one set of key bindings, whatever the level.
- ✅ A closed system's levels are garbage collected with their state; nothing to clear by hand.
- ✅ "Fresh going down, restore going up" is one rule on `Depth`, ready for later levels.
- ⚠️ The canvas now knows the level view model type, not only boxes.
- ⚠️ A component whose ID changes keeps its level object (D1 re-keys the cache), so its
  positions survive; this depends on `SystemMapViewModel` doing that re-key.

## Class diagram

```mermaid
classDiagram
  class MapCanvas {
    Level: MapLevelViewModel [NEW]
    BoxOpenCommand [NEW]
    states: weak table level → LevelScreenState [NEW]
    current: LevelScreenState [NEW]
    OnLevelChanged() [NEW]
  }
  class LevelScreenState {
    [NEW]
    Placements: BoxPlacements
    Viewport: MapViewport
  }
  class MapLevelViewModel {
    Boxes
    SelectedBox
    Depth
  }
  class BoxPlacements
  class MapViewport
  MapCanvas --> MapLevelViewModel
  MapCanvas --> LevelScreenState
  LevelScreenState --> BoxPlacements
  LevelScreenState --> MapViewport
```

## Flow: drill in, then back up

```mermaid
flowchart TB
  U((Architect)) -->|open a component| L1
  subgraph View
    L1[MapCanvas.Level = component level]
    S1{seen before?}
    N[new LevelScreenState<br/>auto layout]
    K[reuse its positions]
    R1[deeper: Viewport.Reset]
    L2[MapCanvas.Level = system level]
    R2[shallower: keep its saved view]
  end
  L1 --> S1
  S1 -->|no| N --> R1
  S1 -->|yes| K --> R1
  U -->|click system breadcrumb| L2 --> R2
```
