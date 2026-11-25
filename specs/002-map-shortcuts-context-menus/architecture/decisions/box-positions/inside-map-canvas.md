# Option: Inside the map canvas

## Changes

| Layer | Files | Change |
|---|---|---|
| Views | `Map/MapCanvas.cs` | [CHANGED] keeps `positions` by box key across box list changes; drops positions of boxes that are gone; lays out only boxes it has no position for; places the first new box after a right-click at that spot; a drag moves the box's position |
| View models | `ViewModels/SystemMapViewModel.cs` | [CHANGED] `AddComponent` takes no spot; nothing about positions |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ View models stay as they are; positions never leave the drawing control.
- ✅ No new type.
- ⚠️ The rules "new box goes at the right-click spot" and "placed boxes stay put" live in a view,
  against "views hold no product logic", and can only be tested through a real window.
- ⚠️ The canvas has to guess which box is "new" after a right-click (the first key it hasn't seen),
  which breaks if the dialog is cancelled and a box appears some other way later.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    Boxes
    SelectedBox
    AddComponent()
  }
  class ComponentBoxViewModel {
    ComponentId
    Name
  }
  class MapCanvas {
    Boxes
    SelectedBox
    positions by key [NEW]
    pendingSpot [NEW]
    lays out unplaced boxes [CHANGED]
    drag moves position [NEW]
  }
  class BoxLayout
  SystemMapViewModel --> ComponentBoxViewModel
  MapCanvas --> ComponentBoxViewModel
  MapCanvas --> BoxLayout
```

## Flow: add a component where the architect right-clicked

```mermaid
flowchart TB
  U((Architect)) -->|right-click empty space,<br/>Add component| C
  subgraph View
    C[MapCanvas notes the spot]
    D[MapCanvas: first unseen key<br/>goes at the spot, others keep theirs]
  end
  subgraph VM["View models"]
    A[SystemMapViewModel.AddComponent]
    DLG[ComponentDialogViewModel.ForAdd]
    R[ReloadBoxes]
  end
  subgraph Core
    OS[OpenSystem.Apply AddComponentChange]
  end
  C --> A --> DLG
  DLG -->|ok| OS -->|Changed| R -->|box list changed| D
```
