# Option A: One selection object

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop / ViewModels | `MapSelection.cs` [NEW] | box keys + lines; `Replace`, `Add`, `Toggle`, `Clear`, `ShownBoxes(level)`, `SingleBox`, `Changed` event |
| Desktop / ViewModels | `MapLevelViewModel.cs` [CHANGED] | owns `Selection`; `SelectedBox`/`SelectedLine` become reads of a single selected item; `NotifySelectionChanged` runs on `Selection.Changed`; `IsConnectedToSelection` |
| Desktop / Map | `BoxPlacements.cs` [CHANGED] | `BoxesInside(Rect)` |
| Desktop / Map | `MapCanvas.cs`, `MapCanvas.Links.cs` [CHANGED] | modifiers → `Replace/Toggle/Add`; draws the selection rectangle; `LookOf` asks `Selection.Contains` |
| Desktop / levels | `World/System/Component/CodeLevelViewModel` [CHANGED] | single-item reads use `SelectedBox` as today; multi actions read `Selection.ShownBoxes` |

## Trade-offs

- ✅ One place answers "what's selected"; the rules (toggle, replace, add, keep hidden) are unit tested once.
- ✅ Existing single-item code keeps reading `SelectedBox`, which is null when several are selected.
- ⚠️ Every place that writes `SelectedBox` today (about eight) moves to `Selection.Replace`.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    Selection
    SelectedBox (single, read)
    SelectedLine (single, read)
    IsConnectedToSelection(line)
  }
  class MapSelection {
    BoxKeys
    Lines
    Replace(boxes, lines)
    Add(boxes, lines)
    Toggle(box or line)
    Clear()
    ShownBoxes(shown)
    Changed
  }
  class BoxPlacements {
    BoxesInside(rect)
  }
  class MapCanvas
  MapLevelViewModel *-- MapSelection
  MapCanvas ..> MapSelection
  MapCanvas ..> BoxPlacements
```

## Flow: CTRL+drag selection box

```mermaid
flowchart LR
  subgraph Canvas[Map]
    P[Press CTRL on empty space] --> R[Draw rectangle] --> U[Release] --> B[BoxPlacements.BoxesInside]
  end
  subgraph VM[ViewModels]
    S[Selection.Replace or Add if SHIFT] --> N[NotifySelectionChanged: menus, commands]
  end
  B --> S --> D[Canvas redraws highlights]
```
