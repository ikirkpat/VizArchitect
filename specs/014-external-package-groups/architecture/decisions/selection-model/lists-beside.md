# Option B: Lists beside the single fields

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop / ViewModels | `MapLevelViewModel.cs` [CHANGED] | keeps `SelectedBox`/`SelectedLine` as the primary item; adds `ExtraSelectedBoxes`, `ExtraSelectedLines`; every change keeps the four in step |
| Desktop / Map | `BoxPlacements.cs` [CHANGED] | `BoxesInside(Rect)` |
| Desktop / Map | `MapCanvas.cs`, `MapCanvas.Links.cs` [CHANGED] | modifiers add to the extra lists; `LookOf` checks the primary and the lists |
| Desktop / levels | four level view models [CHANGED] | multi actions read primary + extras |

## Trade-offs

- ✅ Existing writes of `SelectedBox` stay as they are.
- ⚠️ "Primary" has no meaning for the user (toggle off the primary: which item becomes primary?).
- ⚠️ Four fields to keep in step; every new action must remember to read both.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    SelectedBox
    SelectedLine
    ExtraSelectedBoxes
    ExtraSelectedLines
    AllSelectedBoxes()
  }
  class BoxPlacements {
    BoxesInside(rect)
  }
  class MapCanvas
  MapCanvas ..> MapLevelViewModel
  MapCanvas ..> BoxPlacements
```

## Flow: CTRL+drag selection box

```mermaid
flowchart LR
  subgraph Canvas[Map]
    P[Press CTRL on empty space] --> U[Release] --> B[BoxPlacements.BoxesInside]
  end
  subgraph VM[ViewModels]
    S[Set SelectedBox to first, Extra to rest] --> N[NotifySelectionChanged]
  end
  B --> S
```
