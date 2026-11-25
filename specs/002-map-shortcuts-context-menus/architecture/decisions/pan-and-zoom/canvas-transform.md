# Option: Canvas transform

## Changes

| Layer | Files | Change |
|---|---|---|
| Views | `Map/MapCanvas.cs` | [CHANGED] `zoom` (0.25–4) and `pan` fields; `Render` pushes one transform; `ToMapPoint` turns a pointer position into map units; wheel zooms around the pointer; drag on empty space pans; a new `Boxes` collection resets zoom and pan |
| Views | `Views/SystemMapView.axaml` | [CHANGED] the `ScrollViewer` goes; the canvas fills the area and clips to it |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ No new package.
- ✅ One transform for the whole drawing, which is what the speed spike measured.
- ✅ Pan, box drag and right-click all decide in one `OnPointerPressed`.
- ⚠️ We write and test the zoom-around-pointer math ourselves.

## Class diagram

```mermaid
classDiagram
  class MapCanvas {
    zoom [NEW]
    pan [NEW]
    ToMapPoint(point) [NEW]
    OnPointerWheelChanged() [NEW]
    OnPointerMoved() [NEW] pan or drag
    Render() [CHANGED] one transform
  }
```

## Flow: pan and zoom

```mermaid
flowchart TB
  U((Architect)) -->|drag empty space| P
  U -->|mouse wheel| Z
  subgraph View["MapCanvas"]
    P[pan += pointer move]
    Z[zoom × step, clamped 0.25–4,<br/>pan moved so the spot under<br/>the pointer stays put]
    R[redraw with one transform]
  end
  P --> R
  Z --> R
```
