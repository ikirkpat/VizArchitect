# D2: How does the map find, select and drop onto one level of a folded box?

## Decision (2026-12-07)

A. Label lines are spots.

## What this decision is solving

Each level of a folded box must act like its own box: a click selects it, a right-click opens its
menu, a double-click opens it, a palette drop lands in it, Find highlights it, and a selection box
picks it (request 3, 4, 6). The map finds "the box under the pointer" and "the boxes inside an
area" from one table of spots, one rectangle per box key.

| Today | Where |
|---|---|
| The box under a point is the innermost (smallest) spot holding it | `BoxPlacements.BoxAt`, `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs:251` |
| A selection box picks every spot wholly inside it | `BoxPlacements.BoxesInside`, `BoxPlacements.cs:273`; used by `MapCanvas.Selection.cs:115` |
| Press, right-click, double-click and palette drops all start from `BoxAt` | `MapCanvas.cs:338`, `MapCanvas.cs:523` |
| Each box is drawn from its spot | `MapCanvas.Render` / `DrawBox`, `MapCanvas.cs:255-270`, `866` |

## Fixed whatever is picked

- The chain's **last** level owns the whole folded box: its spot is the full rectangle, its
  children sit inside it, and the box's outline takes its look. A palette drop on the inside lands
  in it (request 3.2).
- Each level above it is drawn as one label line in the header, in its own plan look, with its
  own status marks and +/− toggle.
- Dragging any level of a folded box moves the whole folded box (the chain's top level's spot).
- Menus, selection and Find keep working by box key; the view models don't change for this.

## The question

> "Should each folded level's label line be its spot in the placements table, so the existing
> hit-testing finds it, or should the map keep label lines in a separate table it checks first?"

## Why it matters

The desktop conventions keep the map's math in plain, unit-tested `Map/` classes, and say
`BoxPlacements` "keeps each box's position" (`conventions.md`, Views). Putting label lines in that
table reuses every existing lookup. Keeping them apart keeps "a spot is a drawn box" true, at the
cost of a second lookup path. Both follow the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. Label lines are spots | [as-spots.md](as-spots.md) | Each folded level's spot is its label line's rectangle. `BoxAt` (innermost wins) and `BoxesInside` find it with no change. |
| B. A separate label table | [separate-table.md](separate-table.md) | Folded levels have no spot; `BoxPlacements` keeps `LabelLines` beside the spots, and every lookup checks it first. |

## Recommendation

**A. Label lines are spots.** The "innermost spot wins" rule already picks a label line over the
folded box it's drawn in, so clicks, menus, double-clicks, palette drops, Find and the selection
box work with no new lookup. The only places that need to know a spot is a label line are drawing,
dragging (move the chain's top) and line ends, and no line ever ends at a folded level. B is the
better choice if label lines later need behavior a box spot can't have, such as being reordered.
