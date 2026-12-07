# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MapLevelViewModel {
    <<abstract>>
    +Boxes
    +Lines
    +Selection
    +FoldsBoxes NEW  virtual, false
  }
  class CodeLevelViewModel { +FoldsBoxes = true NEW }
  class MapBoxViewModel {
    +Key
    +IsExpanded
    +Children  shown only
    +IsPackageGroup
    +PlanLook
  }
  class MapLineViewModel { +SourceKey; +TargetKey }
  class MapCanvas {
    -SyncPlacements() CHANGED  folds when Level.FoldsBoxes
    -OnLinesChanged() CHANGED  lays out again
    -DrawBox() CHANGED  skips label lines
    -DrawLabelLines() NEW
    -ToggleSpotOf() CHANGED  on a label line
    -StartDrag() CHANGED  chain top
    -OnDragOver() CHANGED  highlights drop level
    -OnDragLeave() NEW
    -DrawHoverIcons() CHANGED  not on label lines
  }
  class BoxFolding {
    <<static>>
    +FoldedKeys(boxes, lineEndKeys) NEW
  }
  class BoxPlacements {
    +Sync(boxes, foldedKeys) CHANGED
    +BoxAt() unchanged
    +BoxesInside() unchanged
    +Move() CHANGED  chain top
    +MoveAll() CHANGED  chain top
    +IsLabelLine(key) NEW
    +FoldedChainOf(key) NEW
  }
  class NestedBoxLayout {
    +Padding  now also under the header CHANGED
    +LabelLineHeight NEW
    +LabelIndent NEW
    +UseFolds(foldedKeys) NEW
    +HeaderHeightOf(box) CHANGED  one line per folded level
    +AddSpots() CHANGED  label line spots; gap under header
    -Measure() CHANGED  a chain is one box; gap under header
    +FoldedChainOf(key) NEW
  }
  class FoldedChain {
    <<record>>
    +Keys  top to last NEW
    +Last NEW
  }

  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapLineViewModel
  MapCanvas --> MapLevelViewModel
  MapCanvas --> BoxFolding
  MapCanvas --> BoxPlacements
  BoxFolding --> MapBoxViewModel
  BoxPlacements --> NestedBoxLayout
  NestedBoxLayout --> FoldedChain
```

- **Domain concepts.** Folded Box is a `FoldedChain` laid out by `NestedBoxLayout` and drawn by
  `MapCanvas`. Namespace, Code Folder, Code File, Type, Build Unit and External Package are the
  `MapBoxViewModel`s a chain holds; Package Group is the one kind `BoxFolding` skips; Member is a
  closed or empty child, so it never folds. Integration is `MapLineViewModel`, whose ends keep a
  box out of a chain. Plan and Plan Change come in through `PlanLook` (each label line's look) and
  the palette drop, unchanged.
- **`FoldedChain`** is a small record in `Map/`: the chain's keys, top to last. `NestedBoxLayout`
  builds them from the folded keys and keeps them for `FoldedChainOf`.
- **Sizes.** `LabelLineHeight` fits one line of a box's kind label and name. The folded header is
  `LabelLineHeight` per level (plus `BaseTypesLineHeight` when the last level shows base types).
  `LabelIndent` is the indent per level.
- **Text.** No new user-facing text.
- **Fakes.** None needed: nothing new crosses Core.Api.
