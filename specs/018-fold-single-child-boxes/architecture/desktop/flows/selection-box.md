# Flow: A selection box around a folded box (request 6)

```mermaid
flowchart TB
  User([Architect]) --> Drag[CTRL+drag from empty space around a folded box]
  subgraph Map[Map control]
    Area[FinishSelectionArea]
    Inside[BoxPlacements.BoxesInside: every label line spot, the last level's spot, its children]
  end
  subgraph VM[View models]
    Sel[Selection.Replace / Add those keys]
  end
  Drag --> Area --> Inside --> Sel
```

No code change: every level of the chain is a spot inside the area (D2).
