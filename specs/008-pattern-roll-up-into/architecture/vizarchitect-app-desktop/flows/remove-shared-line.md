# Flow: Act on a line holding a saved link and rolled-up links (request 7, 7.1–7.2)

```mermaid
flowchart TB
  U((Architect)) -->|right-click a line| MN

  subgraph VM["ComponentLevelViewModel / MapLevelViewModel"]
    MN[LineMenuItems:<br/>Link → Remove Integration<br/>IsRollUp → Show Breakdown<br/>Mismatch → Refresh]
    RI[RemoveIntegration → Link]
    RL[Reload → CodeMapFor]
  end

  subgraph Api["Core.Api"]
    RM[IOpenSystem.RemoveIntegration link]
    CM[IOpenSystem.CodeMapFor]
  end

  subgraph Core["Core"]
    SR[SoftwareSystem.RemoveIntegration]
    TL[CodeMapBuilder + LineTally:<br/>roll-ups remain, no saved line →<br/>IsMissingReference]
  end

  MN -->|Remove Integration| RI --> RM --> SR
  SR -->|Changed| RL --> CM --> TL
```

A line made only of rolled-up links has no `Link`, so its menu has no Remove Integration (7.2).
Removing a saved link found in code still fails with `FoundInCodeReason`, as today.
