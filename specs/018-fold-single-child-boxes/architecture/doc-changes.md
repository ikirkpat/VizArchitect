# Architecture doc changes

No new service, shared module or test suite. No change to `service-level-diagram.md` or
`external-dependencies.md`: no new data store or outside system, and nothing new is saved. No
change to the Core or Core.Api module docs, or the command-line app's docs.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after "hides a right-click menu that would be empty;",
  add "folds a chain of open boxes on a code level that each show only the next into one box
  listing each level on its own indented line, each still clicked, opened and dropped onto as its
  own box;".

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen**, "The map has levels", after "A box with contents can also be expanded in place
  (Expand in its menu, its +/− toggle, or Ctrl+E), showing its contents inside it; several can be,
  and inside each other. Expanded boxes are screen state.": add "On a code level, an expanded box
  whose only shown box is itself expanded, with something shown inside, folds into it: the two
  (and any more down the run) are drawn as one box whose header lists each level on its own line,
  indented one step per level, with the last level's contents inside. Hidden boxes don't count. A
  box a drawn line starts or ends at never folds, and package groups don't. Each label line takes
  clicks, right-clicks, double-clicks, toggles, palette drops, Find and the selection box as its
  level's own box; dragging one moves the whole box. Folds are worked out again whenever the shown
  boxes or lines change, and never saved."
- **The screen**, "Boxes show who owns them", after "An expanded box keeps its color in its header
  (kind label, name, base types), with a thin line under it, and has no fill below it": add ", and
  leaves the same gap under its header as at its sides and bottom. In a folded box, each label line
  keeps its own level's color, plan look and marks; the outline takes the last level's."
- **Design Patterns**, Views, "Custom-drawn controls for the map", after "`NestedBoxLayout` places
  an expanded box's children inside it, keeping each child's spot inside its box and laying out
  new children with `GroupLayout`.": add "`BoxFolding` works out which expanded boxes fold into
  their only child, from the level's shown boxes and lines, each time the canvas lays out a level
  whose `MapLevelViewModel.FoldsBoxes` is true (code levels); `NestedBoxLayout` lays out each run
  (`FoldedChain`) as one box, giving the last level the whole box and each level above it its
  label line as its spot, so hit-testing finds a level by its line. View models don't know about
  folds."

## `components/vizarchitect-app-desktop/components.md`

- **Map drawing (`Map/`)**, `MapCanvas.cs`: after "a build unit's status line and its "code not
  found" and "new" badges.", add "On a code level it lays out again when the lines change, not only
  the boxes, since lines decide folds. It draws a folded box's label lines after every box
  (`DrawLabelLines`): each level's plan fill, kind label and name, status marks, +/− toggle and
  look, indented one step per level; it shows no hover icons on them. Dragging a label line drags
  the whole folded box. While a palette entry is dragged over a folded box, it highlights the label
  line of the level the drop would land in (`OnDragOver`, cleared by `OnDragLeave`)."
- **Map drawing (`Map/`)**: add an entry after `PackageDrop.cs`: "`BoxFolding.cs` works out which
  expanded boxes fold into their only shown child: `FoldedKeys(boxes, lineEndKeys)` gives the keys
  of every box that's expanded with exactly one shown child, where that child is expanded with
  something shown inside, neither is a package group, and neither is a drawn line's end. Unit
  tested."
- **Map drawing (`Map/`)**, `BoxPlacements.cs`: change "On a box list change it keeps known keys'
  spots" to "On a box list change (with the folded keys, `Sync(boxes, foldedKeys)`) it keeps known
  keys' spots"; after "`MoveAll(keys, delta)` moves several boxes at once;" add "`Move` and
  `MoveAll` move a folded level's whole box (its chain's top); `IsLabelLine(key)` and
  `FoldedChainOf(key)` tell a label line spot from a box spot;".
- **Map drawing (`Map/`)**, the `NestedBoxLayout.cs` part of the `BoxPlacements.cs` entry: after
  "and sizes the box around them", add ", with `Padding` between the box's header and its
  contents as at its sides and bottom. With `UseFolds(foldedKeys)`, it lays out each run of folded
  boxes (`FoldedChain`, top to last) as one box: the last level's spot is the whole box and holds
  its children; each level above it gets its label line (`LabelLineHeight` high, indented
  `LabelIndent` per level) as its spot; `HeaderHeightOf` gives the folded header, one label line
  per level".
- **View Models (`ViewModels/`)**, `MapLevelViewModel`: add "`FoldsBoxes` (false; true on
  `CodeLevelViewModel`) tells the map to fold boxes on this level."
