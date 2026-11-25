# Option: On the box view models

## Changes

| Layer | Files | Change |
|---|---|---|
| View models | `ViewModels/BoxPosition.cs` | [NEW] record `(X, Y)` in map units |
| View models | `ViewModels/ComponentBoxViewModel.cs` | [CHANGED] becomes observable; adds `Position: BoxPosition?` |
| View models | `ViewModels/SystemMapViewModel.cs` | [CHANGED] `ReloadBoxes` carries each box's `Position` to its new box by key; a new box gets the spot noted by `AddComponent(at)` |
| Views | `Map/MapCanvas.cs` | [CHANGED] draws each box at its `Position`; lays out only boxes with none and writes back where it put them; a drag sets the dragged box's `Position` |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ "Placed boxes stay put" and "new box at the right-click spot" are unit tested on the view
  model.
- ✅ The canvas stays a drawing and input control, as the conventions describe.
- ⚠️ A new view-model type, `BoxPosition`, because view models can't use Avalonia's `Point`.
- ⚠️ The canvas writes positions back to the view models (after layout and drags), a second
  direction of data flow, like the two-way `SelectedBox`.

## Class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    Boxes
    SelectedBox
    AddComponent(at: BoxPosition) [CHANGED]
    ReloadBoxes() [CHANGED] keeps positions
  }
  class ComponentBoxViewModel {
    ComponentId
    Name
    Position: BoxPosition? [NEW]
  }
  class BoxPosition {
    <<record>> [NEW]
    X
    Y
  }
  class MapCanvas {
    Boxes
    SelectedBox
    draws at Position [CHANGED]
    lays out unplaced boxes [CHANGED]
    drag sets Position [NEW]
  }
  class BoxLayout
  SystemMapViewModel --> ComponentBoxViewModel
  ComponentBoxViewModel --> BoxPosition
  MapCanvas --> ComponentBoxViewModel
  MapCanvas --> BoxLayout
```

## Flow: add a component where the architect right-clicked

```mermaid
flowchart TB
  U((Architect)) -->|right-click empty space,<br/>Add component| C
  subgraph View
    C[MapCanvas<br/>right-click spot in map units]
    D[MapCanvas draws box<br/>at its Position]
  end
  subgraph VM["View models"]
    A[SystemMapViewModel.AddComponent at]
    DLG[ComponentDialogViewModel.ForAdd]
    R[ReloadBoxes:<br/>old boxes keep Position,<br/>new box gets the spot]
  end
  subgraph Core
    OS[OpenSystem.Apply AddComponentChange]
  end
  C --> A --> DLG
  DLG -->|cancel| X[spot forgotten]
  DLG -->|ok| OS -->|Changed| R --> D
```
