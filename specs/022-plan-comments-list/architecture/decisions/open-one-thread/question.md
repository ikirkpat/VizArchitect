# D3: How does "open only the clicked thread" get remembered?

## Decision (2026-12-10)

Decided: Open thread set ([open-thread-set.md](open-thread-set.md)).

## What this decision is solving

Today a marker opens all of its threads. A comments-list click must open its marker with only that
thread showing (request Q5). Which marker a thread sits on is only known after the canvas lays out
the level (top-left drawn item), so the view model can't name the anchor up front.

| What exists | Where |
|---|---|
| Open state is a set of anchor keys; `Toggle(anchor)` | `src/Apps/VizArchitect.App.Desktop/ViewModels/CommentThreadsViewModel.cs:67`, `:81` |
| Anchor picked by position in the view layer | `src/Apps/VizArchitect.App.Desktop/Map/CommentMarkerLayout.cs:79` |
| Open panels built from `OpenAnchors` | `src/Apps/VizArchitect.App.Desktop/Map/CommentLayer.cs` (`Follow`) |
| Marker click | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Comments.cs:113` |

## Fixed no matter which option

- Clicking a marker directly still opens all of its threads.
- Clicking an open marker (fully or partly open) closes it.
- The other drawn items of an open thread are still highlighted.

## The question

> "Should the level's comments view model keep a set of threads opened on their own, or should the
> canvas take a one-time 'open this thread' request and turn it into an anchor?"

## Why it matters

The conventions keep screen state in view models and keep views free of logic beyond drawing and
input (`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, Views and View
models). Open markers are already view-model state, but the anchor is chosen in the view.

## Options

| Option | File | Summary |
|---|---|---|
| Open thread set | [open-thread-set.md](open-thread-set.md) | `CommentThreadsViewModel` gains `OpenThreadIds` and `OpenAlone(id)`; a marker shows its open-alone threads when its anchor isn't open. |
| Canvas request | [canvas-request.md](canvas-request.md) | The level raises a "reveal thread" request; the canvas finds the marker and records an anchor plus a thread filter. |

## Recommendation

**Open thread set.** All open state stays in the view model, where it's testable without a canvas,
and the view only reads it to pick panels, as it already does with `OpenAnchors`. The canvas
request would be better only if open state had to depend on layout, which it doesn't here.
