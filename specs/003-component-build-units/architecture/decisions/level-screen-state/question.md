# D2: Where are each level's box positions and view kept while the system is open?

## Decision (2026-11-25)

**One canvas, state per level.** `MapCanvas` gets a `Level` property and keeps a `LevelScreenState` (positions and view) per level object, held weakly. Going deeper resets the view; going up restores it.

## What this decision is solving

Box positions on every level stay put while the system is open (request 2.1). Drilling into a
component starts at the starting view; coming back to the System level puts the view back where
it was (OQ8). Opening another system starts fresh (1.7). Today the canvas keeps one set of
positions and one view, and throws both away whenever its box list is replaced.

| Current state | Where |
|---|---|
| A new `Boxes` collection resets zoom, pan and every position | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:142` |
| The canvas holds one `BoxPlacements` and one `MapViewport` | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:48`, `:121` |
| Positions are kept in the canvas, not view models (request 002, D1) | `specs/002-map-shortcuts-context-menus/architecture/decisions/box-positions/question.md` |
| View models can't use Avalonia types | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` "Thematic Rules" |

## What's fixed

- Positions and views are never saved and never reach Core or the view models (request 002 D1).
- `BoxPlacements` and `MapViewport` stay as they are; they work for any one level.
- A level's identity is its level view model (D1): `SystemMapViewModel` keeps one
  `SystemLevelViewModel` and one `ComponentLevelViewModel` per component visited, so the same level
  is the same object until the system is closed. A new system means new level objects.
- A box key only has to be unique within its level (build unit IDs are unique only within their
  component, OQ2).

## The question

> "Does one canvas keep a position set and a view for each level, or does each level get its own
> canvas that stays alive?"

## Why it matters

Request 002 kept positions in the canvas, and the conventions keep view models free of Avalonia
types, so the per-level memory belongs in the view layer either way. The choice decides how much
memory and how many live controls the map uses as people drill around, and how the "fresh going
down, restore going up" rule is written once for every later level.

## Options

| Option | File | Summary |
|---|---|---|
| One canvas, state per level | [canvas-state-per-level.md](canvas-state-per-level.md) | `MapCanvas` gets a `Level` property and keeps a `BoxPlacements` + `MapViewport` pair per level object (weakly, so a closed system's levels are dropped). Switching to a deeper level resets that level's view; switching to a shallower one restores it. |
| A canvas per level | [canvas-per-level.md](canvas-per-level.md) | `SystemMapView` keeps one `MapCanvas` per level visited, shows only the current one, and each canvas keeps its own state as today. Going down resets the new canvas's view. |

## Recommendation

**One canvas, state per level.** It keeps one control and one set of menus and key bindings, and
the per-level memory is two small objects per level. A canvas per level would be the better choice
only if switching levels had to keep things a canvas holds besides positions and view (such as
running animations).
