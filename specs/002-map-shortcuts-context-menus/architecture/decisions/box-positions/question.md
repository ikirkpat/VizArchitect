# D1: Where are the boxes' positions kept while the system is open?

## Decision (2026-11-24)

**Inside the map canvas.** `MapCanvas` keeps a position per box key across changes to the box
list, places the first new box after a right-click at that spot, and is the only place that knows
positions. Placement is tested through the headless UI tests.

## What this decision is solving

Boxes can now be dragged, and a new component's box appears where the architect right-clicked
(request breakdown 2 and 7.1.2). Placed boxes stay put through every change to the map until the
system is opened again (OQ13). Today nothing keeps a position: every change throws all positions
away and re-runs the automatic layout.

| Current state | Where |
|---|---|
| Every change rebuilds the box list from the open system | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:173` |
| A box only knows its component's ID and name | `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentBoxViewModel.cs:8` |
| Any change to the box list re-runs the layout for every box | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:150`, `:152` |
| Positions aren't saved | `docs/product/design-notes.md` D5.8 |

## What's fixed

- Positions are never saved and never count as unsaved work. Core doesn't change.
- When a system is opened or started, the automatic layout (`BoxLayout`, MSAGL) places every box.
- The canvas still draws every box itself and hit-tests boxes by where it drew them.
- A position is the box's top-left corner in map units (before zoom and pan).

## The question

> "Which layer keeps each box's position: the map's view models, or the map canvas control?"

## Why it matters

The app's conventions put screen state in view models and keep views free of logic
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "Horizontal layers"),
but they also say layout is worked out by a class in `Map/`, and view models must not use
Avalonia types. Where positions live decides whether "new box goes where I right-clicked" and
"placed boxes stay put" can be unit tested, or only checked through a real window.

## Options

| Option | File | Summary |
|---|---|---|
| On the box view models | [on-box-view-models.md](on-box-view-models.md) | Each `ComponentBoxViewModel` has a `Position`. The map view model carries positions across reloads and places a new box at the right-click spot. The canvas lays out boxes that have no position yet and writes back where it put them. |
| Inside the map canvas | [inside-map-canvas.md](inside-map-canvas.md) | The canvas keeps a position per box key, keeps them when the box list changes, and places the next new box at the spot it was right-clicked. View models don't know about positions. |

## Recommendation

**On the box view models.** Positions are screen state, which is what view models are for, and it
makes the placement rules testable with plain unit tests. It costs a small view-model position
type, since view models can't use Avalonia's `Point`. Keeping them in the canvas would be the
better choice only if positions were purely visual, with no rules about where new boxes go.
