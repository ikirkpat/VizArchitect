# Flow: add, remove or edit under a plan (breakdown 2)

```mermaid
flowchart TB
  P([Planner adds, removes or edits])
  subgraph ViewModels
    Cmd["Level command (UI thread)"]
    Ch["MapLevelViewModel.OnOpenSystemChanged (each open level)"]
    End["CancelLinking"]
    Q{IsShown?}
    Mark["isOutOfDate = true; keep IdChange"]
    R["MapActivity.Run(ReloadAsync)"]
    Req["Build CodeMapRequest (UI thread)"]
    Apply["Replace boxes and lines, if reloadNumber is still current"]
  end
  subgraph CoreApi["Core.Api"]
    W["IOpenSystem write (sync)"]
    CM["Task.Run: CodeMapFor"]
  end
  subgraph Core
    Ap["OpenSystem.Apply, rebuild PlannedView"]
    Snap["OpenSystemApi: new ReadSnapshot"]
    B["CodeMapBuilder.Build: links by owner, remembered ancestors, shown boxes, statuses"]
  end
  P --> Cmd --> W --> Ap --> Snap --> Ch
  Ch --> End --> Q
  Q -- no --> Mark
  Q -- yes --> R --> Req --> CM --> B
  B -- CodeMapDto --> Apply
```

World and system levels have no code map: their `ReloadAsync` reads `Current` on the UI thread, as
today.
