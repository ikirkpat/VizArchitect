# Flow: close, open or start another system (actions 18, 20)

```mermaid
flowchart TB
  subgraph Views
    M["primary's File → New / Open / a handed-over plan file"]
  end
  subgraph VM["View models"]
    G["Session: UnsavedWorkGuard.ConfirmLeave"]
    CLOSE["close every secondary window (Session.CloseWindow)"]
    RESET["primary: new SystemMapViewModel;\nTabs = one World tab;\nGrouping = new system's StartingGrouping"]
  end
  subgraph Api["Core.Api"]
    O["ISystemSessions.Open / Create; old IOpenSystem.Close"]
  end
  M --> G
  G -- cancel --> STOP["nothing changes"]
  G -- ok --> CLOSE --> O --> RESET
```

Tabs and windows are never saved: a system always opens with one window and one World tab.
