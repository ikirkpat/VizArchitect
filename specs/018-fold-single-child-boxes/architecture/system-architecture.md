# System architecture: Fold open boxes that show only one box

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    subgraph VM[View models]
      Level[MapLevelViewModel: FoldsBoxes NEW; CodeLevelViewModel and ComponentLevelViewModel: true]
      Boxes[Boxes, Lines, Selection, menus: unchanged, by key]
    end
    subgraph Map[Map control and Map/ math]
      Canvas[MapCanvas: folds on each layout, lines change lays out again, draws label lines, drag-over highlight CHANGED]
      Fold[BoxFolding: which boxes fold NEW]
      Place[BoxPlacements: label lines are spots, drag moves the chain top CHANGED]
      Nested[NestedBoxLayout: lays out a chain as one box; gap under every header CHANGED]
    end
  end
  Desktop -. unchanged .-> Api[VizArchitect.Core.Api]
  Canvas --> Level
  Canvas --> Fold
  Canvas --> Place --> Nested
```

Only the desktop app changes, and only its map. Core, Core.Api and the command-line app don't
change. Nothing is saved.

**Nuances**

- **The rule (D1, in `Map/BoxFolding`).** A box folds into its only shown child when both are
  open with at least one box shown inside, neither is a package group, and no drawn line starts or
  ends at either one. "Shown" is `MapBoxViewModel.Children` as the level gives it, already without
  boxes hidden by Hide or Diffs Only, so the count follows the request (1.1). "Drawn" is
  `Level.Lines`, already without lines taken off by Hide All Connections. A chain is a run of such
  folds: Core → MiRead → Storage. The canvas runs the rule only when `Level.FoldsBoxes` (true on
  code levels and component levels).
- **When it's worked out again.** Every time the canvas lays the level out: when the boxes change
  (expand, collapse, hide, show, Diffs Only, View toggles, grouping, plan and code reloads, as today)
  and, new, when the lines change. A drop that adds a plan item comes back as a reload, so it's
  covered too.
- **Layout (D2, in `NestedBoxLayout`).** A chain is measured and placed as one box. The chain's
  last level owns the whole box: its spot is the full rectangle, its children sit inside it, and
  its look is the outline's. Each level above it gets its label line's rectangle as its spot,
  indented one step per level. The header grows by one label line per level. Since `BoxAt` picks
  the innermost spot, a point on a label line finds that level, and anywhere else in the box finds
  the last level.
- **What reuses today's code with no change.** Click selects, right-click opens that level's menu,
  double-click opens it (all from `BoxAt`); Ctrl+E, Ctrl+H, Ctrl+G and Delete act on the selected
  level; Find and plan change entries select the level and center on its spot, which is its label
  line; the selection box picks every label line and the box (`BoxesInside`); a palette drop on a
  label line lands in that level (`DropPaletteItem` uses `BoxAt`).
- **What's new in the map control.**
  - Label lines are drawn after all boxes, each with its level's plan fill, status marks, +/−
    toggle and look (selected, highlighted). The last level's label line is the bottom one.
  - Dragging a label line drags the whole folded box (`BoxPlacements` moves the chain's top).
  - While a palette entry is dragged over a folded box, the label line of the level it would land
    in is highlighted (`OnDragOver`, plus a new `DragLeave` handler).
  - Hover icons (a type's integration points) aren't shown on label lines. No line ever ends at a
    folded level, and code links can't be drawn by hand.
- **The header gap (request 7).** `NestedBoxLayout` puts `Padding` between every open box's header
  and its contents, on every level, so the top matches the sides and bottom. Method flow frames
  have their own layout (`FlowTreeLayout`) and already have padding.
- **Thread.** The fold rule is one pass over the shown boxes. It runs inside the canvas's
  existing layout pass (`SyncPlacements`), on the UI thread where box layout already runs. Moving
  layout to the background is out of scope.
- **Tests.** Unit tests for `BoxFolding`, and additions to `NestedBoxLayoutTests` and
  `BoxPlacementsTests` (in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/`). Headless UI tests
  for clicks, menus, palette drops, Find, the selection box, line changes and the header gap
  (in `tests/Apps/VizArchitect.App.Desktop.UiTests/`, a new `FoldTests.cs`, plus `ExpandTests`
  for the gap). No new test suite.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where is "which open boxes fold together" worked out? | [fold-home](decisions/fold-home/question.md) | Decided: B. The map works it out |
| D2 | How does the map find, select and drop onto one level of a folded box? | [label-line-spots](decisions/label-line-spots/question.md) | Decided: A. Label lines are spots |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- Added the hover-icon rule for label lines and the `DragLeave` handler, so every map input path
  says what it does with a label line (C5).
- Added the domain concepts to the class diagram's notes: Folded Box is the chain laid out by
  `NestedBoxLayout`; Namespace, Code Folder, Code File, Type, Build Unit, External Package and
  Package Group are the `MapBoxViewModel`s it folds or skips; Integration is `MapLineViewModel`;
  Plan Change is a palette drop's result (C2).
