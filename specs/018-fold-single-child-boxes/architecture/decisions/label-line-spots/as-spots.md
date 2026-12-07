# D2 option A: Label lines are spots

## Changes

| Layer | File | Change |
|---|---|---|
| Map | `Map/NestedBoxLayout.cs` CHANGED | For a chain, `AddSpots` gives each folded level its label line's rectangle (one line each, indented one step per level) and the last level the whole box; `FoldedChainOf(key)` says which chain a key is in. |
| Map | `Map/BoxPlacements.cs` CHANGED | `Move` and `MoveAll` of a folded level move the chain's top; `IsLabelLine(key)`. `BoxAt` and `BoxesInside` unchanged. |
| Map | `Map/MapCanvas.cs` CHANGED | Draws a folded level as a label line, not a box; `StartDrag` drags the chain's top. |

No API change.

## Trade-offs

- ✅ Click, right-click, double-click, palette drop, Find and selection box work through today's
  `BoxAt` / `BoxesInside` with no change.
- ✅ A selection box around a folded box picks every level, since every label line is inside it
  (request 6).
- ⚠️ A spot is no longer always a drawn box: drawing, dragging and Fit to View must skip or
  redirect label lines.

## Class diagram

```mermaid
classDiagram
  class BoxPlacements {
    +BoxAt() unchanged
    +BoxesInside() unchanged
    +Move() CHANGED moves chain top
    +IsLabelLine(key) NEW
  }
  class NestedBoxLayout {
    +AddSpots() CHANGED label line spots
    +FoldedChainOf(key) NEW
  }
  class MapCanvas { -DrawBox() CHANGED; -StartDrag() CHANGED }
  MapCanvas --> BoxPlacements
  BoxPlacements --> NestedBoxLayout
```

## Flow: right-click a label line (request 4.1)

```mermaid
flowchart TB
  User([Architect]) --> RC[right-click on MiRead's label line]
  subgraph Map[Map control]
    Hit[BoxAt: innermost spot = MiRead's label line]
  end
  subgraph VM[View models]
    Sel[SelectForMenu MiRead]
    Menu[BoxMenuItems for MiRead]
  end
  RC --> Hit --> Sel --> Menu
```
