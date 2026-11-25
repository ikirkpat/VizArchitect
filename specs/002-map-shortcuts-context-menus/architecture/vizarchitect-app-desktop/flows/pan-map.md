# Flow: Pan the map (request breakdown 1)

```mermaid
flowchart TB
  U((Architect)) -->|press on empty space| P

  subgraph View["MapCanvas"]
    P[OnPointerPressed: no box under pointer<br/>→ SelectedBox = null, start pan]
    M[OnPointerMoved: MapViewport.PanBy delta]
    R[Render with one transform]
    UP[OnPointerReleased: stop]
  end

  subgraph VM["View models"]
    SEL[SystemMapViewModel.SelectedBox = null<br/>Edit/Rename/Remove disabled]
  end

  P -->|two-way binding| SEL
  P --> M --> R
  M --> UP
```

A press that doesn't move only clears the selection. Nothing reaches Core.
