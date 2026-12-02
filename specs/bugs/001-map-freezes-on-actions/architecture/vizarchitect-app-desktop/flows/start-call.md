# Flow: start a call from a method (breakdown 1)

```mermaid
flowchart TB
  P([Planner clicks a method's source point])
  subgraph View
    C["MapCanvas: icon press"]
    Draw["Draws arrow; target looks once Targets arrive"]
  end
  subgraph ViewModels
    S["MapLevelViewModel.StartLinking (UI thread, returns at once)"]
    L["Linking = LinkingViewModel (pending)"]
    A["MapActivity.Run (bar after 250 ms)"]
    F["Fill Targets if Linking unchanged"]
  end
  subgraph CoreApi["Core.Api"]
    T["Task.Run: IOpenSystem.LinkTargetsFor"]
  end
  subgraph Core
    Snap["ReadSnapshot.Planned.Shown"]
    PT["PlannedCodeLinkTargetsFor"]
    H["existing = HashSet of Integration.Identity (once)"]
    V["per target: pattern fits? existing.Contains(link.Identity)?"]
  end
  P --> C --> S --> L
  S --> A --> T --> Snap --> PT --> H --> V
  V -- LinkTargetsDto --> F --> Draw
```

- Picking a target before the verdicts arrive: `FinishLinkingOn` awaits `TargetsReady`, then
  decides as today.
- Any `Changed` while loading ends linking, so a late result finds `Linking` changed and is
  dropped.
