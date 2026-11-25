# Option: ZoomBorder package

## Changes

| Layer | Files | Change |
|---|---|---|
| Build | `Directory.Packages.props`, `VizArchitect.App.Desktop.csproj` | [NEW] `Avalonia.Controls.PanAndZoom` package |
| Views | `Views/SystemMapView.axaml` | [CHANGED] `ScrollViewer` replaced by `ZoomBorder` (min/max zoom, wheel zoom, no scroll bars) |
| Views | `Map/MapCanvas.cs` | [CHANGED] marks a press on a box as handled so `ZoomBorder` doesn't pan; drag and right-click positions come from the canvas's own coordinates (the transform is on the canvas) |
| Docs | `docs/architecture/external-dependencies.md` | [CHANGED] lists the package |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Pan and zoom-around-pointer come ready made.
- ✅ Extras later (fit to view, animated zoom).
- ⚠️ A new outside dependency, to keep in step with Avalonia 12.
- ⚠️ Pointer rules are split between two controls; "drag a box, don't pan" depends on event
  handling order.
- ⚠️ The package's own pan and wheel defaults must be tuned to match OQ2.

## Class diagram

```mermaid
classDiagram
  class ZoomBorder {
    <<package>> [NEW]
    MinZoom
    MaxZoom
  }
  class MapCanvas {
    handles box press [CHANGED]
    drag sets Position [NEW]
  }
  ZoomBorder --> MapCanvas : wraps
```

## Flow: pan and zoom

```mermaid
flowchart TB
  U((Architect)) -->|drag empty space| ZB
  U -->|mouse wheel| ZB
  U -->|drag a box| MC
  subgraph View
    ZB[ZoomBorder<br/>pans / zooms its child]
    MC[MapCanvas handles the press,<br/>ZoomBorder doesn't pan]
  end
```
