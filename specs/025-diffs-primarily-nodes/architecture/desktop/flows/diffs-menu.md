# Flow: the Diffs submenu comes and goes with the plan (request 1, 1.1)

```mermaid
flowchart TB
  User([Architect]) --> Plan[File → Plan → Open / Close Plan]
  subgraph CoreApi[Core.Api]
    Open[OpenPlan / ClosePlan → Changed, OpenPlanId]
  end
  subgraph VM[View models]
    Session[AppSessionViewModel.IsPlanOpen]
    SM[SystemMapViewModel.OnOpenSystemChanged: plan closed → TurnOffDiffsOnly]
  end
  subgraph Views
    Diffs[View → Diffs submenu, IsVisible = IsPlanOpen CHANGED]
  end
  Plan --> Open --> Session --> Diffs
  Open --> SM
```

- The submenu holds Show Only Diffs, Primarily Nodes and Show Removed.
- Closing the plan hides the whole submenu and turns Show Only Diffs off. Primarily Nodes and Show
  Removed keep their values for the next plan (request Q6, Q12).
