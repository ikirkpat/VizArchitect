# Flow: Recheck a saved move (request 8)

```mermaid
flowchart LR
  subgraph Editing
    Open[plan opened or read again] --> Build[OverlayMerge.Build]
  end
  subgraph Planning
    Build --> Entry[CodeNodeEntry.Edit]
  end
  subgraph Systems
    Entry --> Move[MovePlannedCodeNode]
    Move --> Rules[gone item or parent; CodeMoveVerdictFor: kind, same name, build-unit loop]
  end
  Rules -- broken --> Flag[PlanFlag with the reason; entry left out of the planned view]
  Rules -- ok --> Shown[shown in its new place]
```

No new code path: the loop rule is in `CodeMoveVerdictFor`, which `MovePlannedCodeNode` asks, and
every merge already calls it.
