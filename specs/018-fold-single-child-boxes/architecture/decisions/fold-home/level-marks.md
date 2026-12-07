# D1 option A: The level marks its boxes

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `ViewModels/BoxFolding.cs` NEW | Pure rule: given shown boxes and drawn lines, the keys of boxes that fold into their only child. |
| View models | `ViewModels/MapLevelViewModel.cs` CHANGED | `FoldsBoxes` (virtual, false); after `ReplaceBoxes` and after any change to the shown lines, runs `BoxFolding` and, when the folded keys changed, rebuilds `Boxes` with the marks. |
| View models | `ViewModels/CodeLevelViewModel.cs` CHANGED | `FoldsBoxes => true`. |
| View models | `ViewModels/MapBoxViewModel.cs` CHANGED | `FoldsIntoChild` (bool), and `WithFolds(keys)` returning a marked copy of the tree. |
| Map | `Map/NestedBoxLayout.cs`, `Map/BoxPlacements.cs`, `MapCanvas*.cs` CHANGED | Read `FoldsIntoChild` (layout, drawing, hit-testing per D2). |

No API change.

## Trade-offs

- ✅ All "what's shown" state stays in the level, like Hide and Diffs Only.
- ✅ View model tests can check folds without a map control.
- ⚠️ Hiding or showing a line rebuilds the level's boxes, so the map lays out again through the
  boxes collection, a roundabout way to say "the lines changed".
- ⚠️ `MapBoxViewModel` gains a mark that only the map reads.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    +FoldsBoxes NEW
    #ReplaceBoxes() CHANGED
    #ReplaceLines() CHANGED
    -RefreshFolds() NEW
  }
  class CodeLevelViewModel { +FoldsBoxes = true NEW }
  class BoxFolding { +FoldedKeys(boxes, lines) NEW }
  class MapBoxViewModel { +FoldsIntoChild NEW; +WithFolds(keys) NEW }
  class NestedBoxLayout { CHANGED reads FoldsIntoChild }
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel --> BoxFolding
  MapLevelViewModel --> MapBoxViewModel
  NestedBoxLayout --> MapBoxViewModel
```

## Flow: a line is hidden (request 5)

```mermaid
flowchart TB
  User([Architect]) --> Hide[View → Hide All Connections]
  subgraph VM[View models]
    HC[HideAllConnections → OnConnectionsChanged]
    RF[RefreshFolds: BoxFolding.FoldedKeys]
    RB[Boxes rebuilt with FoldsIntoChild, if changed]
  end
  subgraph Map[Map control]
    Stale[OnBoxesChanged → lay out again]
    Draw[NestedBoxLayout folds marked boxes; draw]
  end
  Hide --> HC --> RF --> RB --> Stale --> Draw
```
