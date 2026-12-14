# Flow: a tab whose node no longer exists (action 19)

```mermaid
flowchart TB
  subgraph Api["Core.Api"]
    CH["Changed (remove, refresh, plan closed or discarded)"]
  end
  subgraph VM["View models"]
    MAP["each window's SystemMapViewModel:\nlevel closed (today: DropLevels…, CloseCodeLevel)"]
    TABS["for each tab of the window whose Place is gone"]
    UP["Place = first of MapPlace.Above() that still exists\n(LevelFor succeeds)"]
    H["History keeps its places; gone ones are skipped as today"]
    NAME["Name = new place's last breadcrumb"]
  end
  CH --> MAP --> TABS --> UP --> H
  UP --> NAME
```

The active tab does this today through `ForgetGonePlace`; inactive tabs do it the same way when
the change arrives.
