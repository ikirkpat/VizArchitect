# Flow: select a node, highlight its copies (request 5)

```mermaid
flowchart LR
  subgraph View[Map]
    Click[click a node or class frame] --> Canvas[MapCanvas]
    Redraw[draw highlighted boxes with BoxLook.Highlight]
  end
  subgraph VM[MethodFlowLevelViewModel]
    Sel[Select node] --> Key[HighlightedCopyKey = node.CopyKey]
    Key --> Mark[IsHighlighted on drawn boxes with the same key]
  end
  Canvas --> Sel
  Mark --> Redraw
```

Only drawn boxes are marked (collapsed branches have no boxes). A member's key never matches its
class frame's, so selecting a member doesn't highlight class frames. No Core call.
