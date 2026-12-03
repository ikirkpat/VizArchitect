# Flow: collapse and open a branch (request 3.9)

```mermaid
flowchart LR
  subgraph View[Map]
    T[+/- toggle, Expand / Collapse, Ctrl+E] --> Canvas[MapCanvas]
  end
  subgraph VM[MethodFlowLevelViewModel]
    Toggle[Toggle path in Collapsed] --> Reload[Reload via MapActivity]
  end
  subgraph Api[Core.Api]
    Read[MethodFlowFor with Collapsed]
  end
  Canvas --> Toggle
  Reload --> Read --> Redraw[re-lay and draw]
```

The flow starts with nothing collapsed. Collapsed paths are screen state, kept per level.
