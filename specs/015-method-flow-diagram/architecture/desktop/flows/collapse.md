# Flow: start collapsed, then open and collapse branches (request 3.9)

```mermaid
flowchart LR
  subgraph View[Map]
    T[+/- toggle, Expand / Collapse, Ctrl+E] --> Canvas[MapCanvas]
  end
  subgraph VM[MethodFlowLevelViewModel]
    Toggle{node IsCollapsed?}
    Toggle -- yes --> Open[remove path from collapsed; a used member: add to opened]
    Toggle -- no --> Close[a used member in opened: remove it; else add path to collapsed]
    Reload[Reload via MapActivity]
  end
  subgraph Api[Core.Api]
    Read[MethodFlowFor: Collapsed, Opened, OpensUsedMembers false]
  end
  Canvas --> Toggle
  Open --> Reload
  Close --> Reload
  Reload --> Read --> Redraw[re-lay and draw]
```

The first read has both lists empty, so only the scoped member's own steps are open (D5). Both
lists are screen state, kept on the level while the system is open, so going back to a flow shows
it as it was left (OQ31).
