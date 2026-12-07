# D2 option B: A separate label table

## Changes

| Layer | File | Change |
|---|---|---|
| Map | `Map/NestedBoxLayout.cs` CHANGED | For a chain, gives the last level the whole box and records each folded level's label line in a separate list. |
| Map | `Map/BoxPlacements.cs` CHANGED | `LabelLines` (key → rectangle) beside `All`; `BoxAt` checks label lines first; `BoxesInside` adds the label lines inside the area. |
| Map | `Map/MapCanvas.cs` CHANGED | Draws label lines from `LabelLines`; Find and selection looks read both tables. |

No API change.

## Trade-offs

- ✅ Every spot stays a drawn box, so drawing, dragging and Fit to View need no special case.
- ⚠️ Every lookup (`BoxAt`, `BoxesInside`, `LaidOutBoxes` users) gets a second table to check, and
  forgetting one breaks a level of a folded box for that action.
- ⚠️ More new code and tests for the same behavior.

## Class diagram

```mermaid
classDiagram
  class BoxPlacements {
    +LabelLines NEW
    +BoxAt() CHANGED checks label lines first
    +BoxesInside() CHANGED adds label lines
  }
  class NestedBoxLayout { +AddSpots() CHANGED records label lines }
  class MapCanvas { -DrawLabelLines() NEW }
  MapCanvas --> BoxPlacements
  BoxPlacements --> NestedBoxLayout
```

## Flow: right-click a label line (request 4.1)

```mermaid
flowchart TB
  User([Architect]) --> RC[right-click on MiRead's label line]
  subgraph Map[Map control]
    Hit[BoxAt: LabelLines first → MiRead]
  end
  subgraph VM[View models]
    Sel[SelectForMenu MiRead]
    Menu[BoxMenuItems for MiRead]
  end
  RC --> Hit --> Sel --> Menu
```
