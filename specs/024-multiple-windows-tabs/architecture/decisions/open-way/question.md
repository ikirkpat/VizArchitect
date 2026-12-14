# D2: How does a click say where a node should open?

## Decision (2026-12-14)

Decided: A. One open call with a way ([open-with-way.md](open-with-way.md)).

## What this decision is solving

Every place that opens a node (the map, Find, the change list, the comments list, back/forward,
breadcrumbs) must now open it in one of four ways: in place, in a new background tab, in a new
front tab, or in a new window (request 1, 2, 3, 4). The same rule ("switch to the tab if it's
already open in this window") applies to every place except breadcrumbs and back/forward.

| Today | Where |
|---|---|
| A double-click on a box runs `BoxOpenCommand` with the box | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:385`, `:591` |
| Each level's open command calls a delegate it was built with (`OpenCode`, `OpenComponent`, `GoToSystemLevel`, `OpenFlowLevel`) | `ViewModels/MapLevelViewModel.cs:362`, `ViewModels/SystemMapViewModel.cs:180-247` |
| Find, the change list and the comments list call `JumpTo` / `ShowThread` on the map | `ViewModels/SystemMapViewModel.cs:170`, `:562`, `:594` |
| Breadcrumbs and Back/Forward run commands on the map | `ViewModels/SystemMapViewModel.cs:372-404`, `:869` |

## What's fixed whatever is picked

- A **map place** names a level without pointing at a level object: world, system, component,
  code scope or a member's flow (`MapPlace`). History, tabs and the "already open" check use it,
  since each window has its own level objects.
- The tab strip (`MapTabsViewModel`) owns the "switch to the tab" rule, and the session owns
  opening windows.
- The canvas turns gestures into a way: plain double-click = in place, middle-click = background
  tab, Ctrl+double-click = front tab, Ctrl+Shift+double-click = new window.
- Ctrl+T / Ctrl+Shift+N with exactly one selected box open it; otherwise the current place.

## The question

> "Should every open go through one `Open(place, way)` call that carries how to open it, or
> should each destination have its own commands on every level and list?"

## Why it matters

The code style conventions ask for DRY and S.O.L.I.D. (`docs/conventions/code-style.md`). Six
places open nodes, and each gets three new ways. The desktop conventions keep rules in view
models and leave gestures to views (`conventions.md`, "Organization"). Both options follow that.
They differ in how many new commands and menu bindings appear.

## Options

| Option | File | Summary |
|---|---|---|
| A. One open call with a way | [open-with-way.md](open-with-way.md) | `OpenWay` enum + `MapPlace`; levels and lists hand `(place, way)` to the window's navigator |
| B. A command per destination | [command-per-destination.md](command-per-destination.md) | `OpenInNewTabCommand`, `SplitToNewWindowCommand`, … on each level and list |

## Recommendation

**A.** The six places change in the same small way: they work out the place they already know
and pass on the way they were asked for. Then one class decides what each way means. B would be
better if each place needed its own rules per destination. The request gives them all the same
rules.
