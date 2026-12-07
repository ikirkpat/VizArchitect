# D1: Where is "which open boxes fold together" worked out?

## Decision (2026-12-07)

B. The map works it out.

## What this decision is solving

A code level has to know, every time what's shown changes, which open boxes fold into their only
shown child (request 1, 5). The answer depends on three things the desktop app already has: which
boxes are shown (after Hide and Diffs Only), which are open, and which lines are drawn (after Hide
All Connections and Show Connections To/From). Something has to turn those into "these boxes fold".

| Today | Where |
|---|---|
| Shown boxes are worked out by the level, leaving out hidden ones | `MapLevelViewModel.ReplaceBoxes`, `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:941` |
| Shown lines are worked out by the level | `MapLevelViewModel.ReplaceLines`, `MapLevelViewModel.cs:967` |
| The map lays boxes out again when the boxes change, but only redraws when the lines change | `MapCanvas.OnBoxesChanged` / `OnLinesChanged`, `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:713-715` |
| An open box's children are placed inside it | `NestedBoxLayout.AddSpots` / `Measure`, `src/Apps/VizArchitect.App.Desktop/Map/NestedBoxLayout.cs:131-167` |

## Fixed whatever is picked

- The rule is one pure function, unit tested: a box folds into its only shown child when both are
  open with something shown inside, neither is a package group, and no drawn line ends at either.
  It runs only on code levels (`MapLevelViewModel.FoldsBoxes`, true on `CodeLevelViewModel`).
- Nothing goes to Core or Core.Api, and nothing is saved. Core doesn't know about Hide or hidden
  lines, so it can't work this out.
- Layout, drawing and hit-testing of a folded box are in the map control and `Map/` either way
  (see D2).

## The question

> "Should the level view model work out which boxes fold and mark them on its boxes, or should
> the map control work it out from the level's boxes and lines when it lays them out?"

## Why it matters

The desktop conventions put "what's shown" state (Hide, Diffs Only) in the level view models, and
say levels hold their boxes, selection and menus. They also say "the math lives in plain classes
in `Map/`" and that the map control "owns the positions and the view"
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, Views and View models).
Folding is in between: it depends on what's shown, but it only changes how boxes are laid out and
drawn. Both homes follow the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. The level marks its boxes | [level-marks.md](level-marks.md) | `MapLevelViewModel` runs `BoxFolding` after each `ReplaceBoxes` / `ReplaceLines` and rebuilds its boxes with `FoldsIntoChild` set. The map reads the mark. |
| B. The map works it out | [map-works-it-out.md](map-works-it-out.md) | The map control runs `Map/BoxFolding` over `Level.Boxes` and `Level.Lines` each time it lays the level out; a lines change also lays out again. |

## Recommendation

**B. The map works it out.** Folding only changes layout, drawing and hit-testing, which are
already the map control's job. The view model needs nothing from it: menus, selection and Find all
work by box key, and those keys don't change. B keeps the rule next to `NestedBoxLayout`, where it
is used, and avoids rebuilding the level's boxes every time a line is hidden. A is the better
choice if folds later need to show up outside the map, such as in the command-line app's reads or
in view-model-driven tests.
