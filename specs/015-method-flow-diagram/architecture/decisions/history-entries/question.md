# D6: What does one place in the Back/Forward history hold?

## Decision (2026-12-04)

Decided: B. Its own copy. Each place keeps the selection, zoom and scroll from the visit it stands for. The map control writes a level's zoom and pan onto the level as they change, and a new `MapViewRequest.RestoreView` puts a saved one back.

## What this decision is solving

Back and Forward (request 9) need a list of places. Going back must bring back the level, what
was selected, and the zoom and scroll (OQ34). Each open system has its own history (OQ35).

| Today | Where |
|---|---|
| The map keeps one level object per place it has shown (world, system, per component, per code scope, per flow member) and shows it again when you return | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:138`, `:154`, `:176` |
| Each level object keeps its own selection | `MapLevelViewModel.SelectedBox` |
| The map control keeps zoom, scroll and box spots per level object, while the system is open | `src/Apps/VizArchitect.App.Desktop/Map/LevelScreenState.cs:10`, `Map/MapCanvas.cs:101` |
| One `SystemMapViewModel` per open system, closed with it | `SystemMapViewModel.cs:192` |

## Fixed whatever is picked

- The history lives in a new `NavigationHistory` class in the desktop app's `ViewModels/`, one per
  `SystemMapViewModel`. It goes away when the system closes.
- Every change of `SystemMapViewModel.Level` adds a place, except a change made by Back, Forward
  or the list. Showing the level that's already shown adds nothing. Opening or closing a plan
  doesn't change the level, so it adds nothing.
- A place's name in the list is the last breadcrumb, kept up to date while it's the place shown.

## The question

> "Does a place in the history point at the level the map already keeps, or hold its own copy of
> the selection, zoom and scroll from when the architect left it?"

## Why it matters

The [desktop conventions](../../../../../docs/architecture/components/vizarchitect-app-desktop/conventions.md)
keep screen state like zoom and box spots in the map control, not in view models. Code Style asks
to reuse what's there (DRY). The two options differ only when the same level appears more than
once in the history.

## Options

| Option | File | Summary |
|---|---|---|
| A. Points at the kept level | [kept-level.md](kept-level.md) | A place is the level object. Going back shows it with the selection and zoom it has now, which is how the architect last left it. |
| B. Its own copy | [own-copy.md](own-copy.md) | A place also stores the selected box and the zoom and scroll from when the architect left it. Going back restores those. |

## Recommendation

**A.** The map already keeps each level's selection, zoom and scroll for as long as the system is
open, so pointing at the level brings them all back with no new state. B only differs when the
same level is in the history twice: B gives each visit its own zoom, and A gives both the latest.
B is better if that per-visit memory matters. It costs moving zoom state out of the map control
into the history.
