# Flow: Zoom the map (request breakdown 3)

```mermaid
flowchart TB
  U((Architect)) -->|mouse wheel over the map| W

  subgraph View["MapCanvas"]
    W[OnPointerWheelChanged]
    Z[MapViewport.ZoomAt pointer, steps<br/>zoom clamped 0.25–4,<br/>pan moved so the spot under the pointer stays]
    R[Render with one transform]
    NEW[Boxes set to a new collection<br/>→ MapViewport.Reset]
  end

  W --> Z --> R
```

A change to the map (same collection) leaves zoom and pan as they are (OQ12). Nothing reaches the
view models or Core.
