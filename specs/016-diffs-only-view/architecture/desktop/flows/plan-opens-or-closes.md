# Flow: the plan closes, or another opens, while Diffs Only is on (request 1.2, 1.2.1)

```mermaid
flowchart TB
  User([Architect]) --> Plan[Edit → Plan → Close Plan / Open Plan…]
  subgraph VM[View models]
    MW[MainWindowViewModel: ClosePlan / OpenPlan]
    SM[SystemMapViewModel.OnOpenSystemChanged]
    Q{OpenPlanId null?}
    Off[TurnOffDiffsOnly: IsDiffsOnly = false, levels clear shownByHand]
    Keep[keep IsDiffsOnly]
    LV[levels reload]
    Vis[IsPlanOpen false → menu item hidden]
  end
  subgraph CoreApi[Core.Api]
    W[ClosePlan / OpenPlan → Changed]
    Read[reads with marks for the open plan]
  end
  Plan --> MW --> W --> SM --> Q
  Q -- yes --> Off --> Vis --> LV
  Q -- no --> Keep --> LV
  LV --> Read --> LV
```
