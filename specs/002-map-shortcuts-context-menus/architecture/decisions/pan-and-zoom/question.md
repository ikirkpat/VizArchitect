# D3: How are panning and zooming built?

## Decision (2026-11-24)

**Canvas transform.** `MapCanvas` keeps a zoom (0.25 to 4) and a pan offset, draws through one
transform, and turns pointer positions into map positions itself. The `ScrollViewer` goes away.

## What this decision is solving

Dragging empty space pans, the mouse wheel zooms around the pointer with a closest and farthest
limit, and the scroll bars go away (request breakdown 1 and 3, OQ2). The view stays put when the
map changes and goes back to the start when another system opens (OQ12). It must stay smooth on
large maps (non-functional requirements).

| Current state | Where |
|---|---|
| The canvas sits in a `ScrollViewer` with scroll bars | `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml:33` |
| The canvas sizes itself to the boxes and hit-tests in its own coordinates | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:70`, `:114` |
| One control draws every box, to keep large maps fast | `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "Custom-drawn controls for the map" |

## What's fixed

- The `ScrollViewer` goes away; the canvas fills the map area.
- A drag that starts on a box moves the box (D1); only a drag on empty space pans.
- Zoom and pan are never saved and never reach the view models' product state.
- A new system (a new box list) resets the view.

## The question

> "Does our map canvas pan and zoom itself, or do we wrap it in a pan-and-zoom control from a
> package?"

## Why it matters

The canvas's hit-testing, dragging and right-click spots all need to turn a pointer position into
a map position, so whatever does the zoom has to agree with the canvas about it. Adding a package
is a new outside dependency (`docs/architecture/external-dependencies.md`). Drawing speed was the
reason the canvas is one custom control (design notes D5.4).

## Options

| Option | File | Summary |
|---|---|---|
| Canvas transform | [canvas-transform.md](canvas-transform.md) | `MapCanvas` keeps a zoom and a pan offset, draws through one transform, and turns pointer positions into map positions itself. |
| ZoomBorder package | [zoom-border-package.md](zoom-border-package.md) | Wrap the canvas in `ZoomBorder` from the `Avalonia.Controls.PanAndZoom` package, and stop it panning when a drag starts on a box. |

## Recommendation

**Canvas transform.** It's a few dozen lines in the control that already owns hit-testing and
drawing, adds no dependency, and keeps every pointer rule (pan, drag a box, right-click) in one
place. The package would be the better choice if we needed its extras (fit-to-view, animated zoom,
touch gestures), which the request rules out for now.
