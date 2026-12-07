# D1 option B: The map works it out

## Changes

| Layer | File | Change |
|---|---|---|
| Map | `Map/BoxFolding.cs` NEW | Pure rule, unit tested: given the shown top boxes and the drawn lines' end keys, the keys of boxes that fold into their only child. |
| Map | `Map/MapCanvas.cs` CHANGED | `SyncPlacements` runs `BoxFolding` when `Level.FoldsBoxes` and hands the folded keys to `BoxPlacements.Sync`; `OnLinesChanged` marks placements stale (it only redraws today). |
| Map | `Map/BoxPlacements.cs`, `Map/NestedBoxLayout.cs` CHANGED | Take the folded keys with the boxes; lay out a chain as one folded box (D2). |
| View models | `ViewModels/MapLevelViewModel.cs` CHANGED | `FoldsBoxes` (virtual, false). |
| View models | `ViewModels/CodeLevelViewModel.cs` CHANGED | `FoldsBoxes => true`. |

No API change.

## Trade-offs

- ✅ Folding stays where it's used: the map's layout, drawing and hit-testing.
- ✅ The level's boxes aren't rebuilt when a line is hidden; the map just lays out again.
- ✅ The rule is a plain `Map/` class, tested like `NestedBoxLayout` and `PackageDrop`.
- ⚠️ View model tests can't see folds; they're covered by `Map/` unit tests and the headless UI
  tests.
- ⚠️ A lines change now lays the level out again, not only redraws (cheap: spots are kept).

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel { +FoldsBoxes NEW }
  class CodeLevelViewModel { +FoldsBoxes = true NEW }
  class MapCanvas {
    -SyncPlacements() CHANGED
    -OnLinesChanged() CHANGED
  }
  class BoxFolding { +FoldedKeys(boxes, lineEndKeys) NEW }
  class BoxPlacements { +Sync(boxes, foldedKeys) CHANGED }
  class NestedBoxLayout { CHANGED lays out a chain as one box }
  MapLevelViewModel <|-- CodeLevelViewModel
  MapCanvas --> MapLevelViewModel
  MapCanvas --> BoxFolding
  MapCanvas --> BoxPlacements
  BoxPlacements --> NestedBoxLayout
```

## Flow: a line is hidden (request 5)

```mermaid
flowchart TB
  User([Architect]) --> Hide[View → Hide All Connections]
  subgraph VM[View models]
    HC[HideAllConnections → Lines refilled]
  end
  subgraph Map[Map control]
    Stale[OnLinesChanged → placements stale]
    Fold[SyncPlacements: BoxFolding.FoldedKeys over Boxes, Lines]
    Lay[BoxPlacements.Sync with folded keys]
    Draw[draw folded boxes]
  end
  Hide --> HC --> Stale --> Fold --> Lay --> Draw
```
