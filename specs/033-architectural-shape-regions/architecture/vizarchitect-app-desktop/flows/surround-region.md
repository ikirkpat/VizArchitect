# Flow: put a region in a hollow one's middle, or take it out (breakdown 1.2.2, 8)

```mermaid
flowchart TB
  U([Drag a region]) --> Dg
  subgraph Map
    Dg[RegionDrop.TargetOf] --> K{over what?}
    K -- "an empty middle" --> Md[Middle highlighted]
    K -- "a taken or refused middle" --> No[Shown as not allowed]
    K -- "anywhere else, dragged from a middle" --> Out[Take out]
  end
  subgraph ViewModels
    Md -->|release| DM[Level.DropInMiddle]
    Out -->|release| DM
    DM --> Sr[RegionMoves.Surround] --> Q{connections dropped?}
    Q -- yes --> Cf[Confirm with the list]
  end
  subgraph Api[Core.Api]
    T[RegionTargetsFor: a reason or none, per middle] --> K
    Sr --> Ck[SurroundCheckFor] --> Q
    Q -- no --> W[SurroundRegion: one write]
    Cf -- continue --> W
  end
  No -->|release| Bk[Goes back, nothing changes]
  Cf -- cancel --> Bk
  W --> Ch[Changed: the edges meet]
```

- Dropped on a region's band, or on another region, it's nested there instead, with `MoveToRegion`.
- Taken out, it keeps the size it was drawn at and stays where it's dropped.
- When an outer region is made solid, what it surrounded has no saved center, so the layout puts it beside.
