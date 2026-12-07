# Flow: Work out the folds and lay them out (request 1)

```mermaid
flowchart TB
  Change([Boxes change: expand, collapse, hide, show, Diffs Only, View toggle, reload]) --> Stale
  subgraph VM[View models]
    Boxes[Level.Boxes: shown boxes, shown children]
    Lines[Level.Lines: drawn lines]
    Flag[Level.FoldsBoxes]
  end
  subgraph Map[Map control]
    Stale[OnBoxesChanged → placements stale]
    Sync[SyncPlacements]
    Fold[BoxFolding.FoldedKeys: open, one shown open child with contents, no package group, no line end on either]
    Place[BoxPlacements.Sync boxes, foldedKeys]
    Nested[NestedBoxLayout.UseFolds → chains; Measure chain as one box; AddSpots: last level = whole box, levels above = label line spots]
  end
  Stale --> Sync
  Sync --> Flag
  Sync --> Boxes
  Sync --> Lines
  Flag -- true --> Fold --> Place --> Nested
  Flag -- false --> Place
```

On any level but a code level, `foldedKeys` is empty and layout is as today.
