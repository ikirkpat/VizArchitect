# Flow: the plan changes while Diffs Only is on (request 4.3)

```mermaid
flowchart LR
  User([Planner]) --> Edit[any plan edit: palette, Remove, Revert Change, details panel]
  subgraph VM[View models]
    Edit --> W
    LV[shown level: reload on Changed]
    RB[ReplaceBoxes with fresh marks; shownByHand kept]
  end
  subgraph CoreApi[Core.Api]
    W[write → Changed]
    Read[reads: marks for the plan as it is now]
  end
  W --> LV --> Read --> LV --> RB
```

No new code path: every level already reloads on `Changed`, and the marks come with the reload.
