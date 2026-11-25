# D1: How are the map's levels split across view models?

## Decision (2026-11-25)

**A view model per level.** `MapLevelViewModel` base with `SystemLevelViewModel` and `ComponentLevelViewModel`; `SystemMapViewModel` keeps the status bar, system buttons, breadcrumbs and the current level.

## What this decision is solving

The map now has two levels: the System level (component boxes) and a Component level (build unit
boxes), with breadcrumbs to move between them (request breakdown 1, 2, 4). Each level has its own
boxes, right-click menus, Delete key target and empty hint. Today one view model does everything
for the only level there is.

| Current state | Where |
|---|---|
| One map view model holds the boxes, selection, status bar, system buttons and every component command | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:17` |
| The map's two right-click menus are fixed in XAML, for components | `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml:31` |
| Delete and Backspace are bound to `RemoveComponentCommand` | `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml:10` |
| The canvas only knows component boxes | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:20` |

## What's fixed

- One `SystemMapView` and one `MapCanvas` show whichever level is current; the status bar and the
  Edit system / Code location buttons stay on every level.
- A box on any level is the same small view model: an ID (its key), a name and an optional
  previous key. `ComponentBoxViewModel` becomes `MapBoxViewModel`, used by both levels.
- The canvas gets a `BoxOpenCommand` for double-clicks.
- Every change still goes through `OpenSystem.Apply`; screens still reload on `Changed`.

## The question

> "Does each map level get its own view model, or does the one map view model handle every level?"

## Why it matters

The conventions say each later map level follows the same pattern
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "The screen") and that
code follows S.O.L.I.D. (`docs/conventions/code-style.md`). Build unit contents (Folder, Type,
Member) are the next levels down, so the shape picked here is the one every later level copies.

## Options

| Option | File | Summary |
|---|---|---|
| A view model per level | [level-view-models.md](level-view-models.md) | `MapLevelViewModel` base (boxes, selection, menus, empty hint, open, remove). `SystemLevelViewModel` holds the component commands; `ComponentLevelViewModel` the build unit commands. `SystemMapViewModel` keeps the status bar, system buttons, breadcrumbs and the current level. |
| One map view model | [one-map-view-model.md](one-map-view-model.md) | `SystemMapViewModel` gains a `ShownComponentId` and the build unit commands. The view shows the component or build unit menus depending on the level. |

## Recommendation

**A view model per level.** Each level's commands and rules live in one small class, and a new
level is a new class instead of more `if`s in one that keeps growing. It costs a base class and
menus built as data rather than fixed XAML. One map view model would be the better choice only if
no level beyond Component were ever planned.
