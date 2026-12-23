# Flow: region changes in the change list (breakdown 3.3, 13.1, 13.4)

```mermaid
flowchart LR
  U1([Pick a region change]) --> J
  U2([Revert Change]) --> R
  subgraph ViewModels
    L[PlanChangesViewModel: regions, with placements under them] --> J[SystemMapViewModel.JumpTo]
    J --> V{view off?}
    V -- yes --> On[IsShowingRegions = true]
    V -- no --> G
    On --> G[Go to its level and center it]
    R[PlanReverter]
  end
  subgraph Api[Core.Api]
    P[PlanChanges] --> L
    R --> W[RevertPlanItem]
  end
```

- Reordering sub-regions isn't in the list and colors nothing: Core leaves it out.
- The list shows region changes even while the view is off.
- Picking a placement goes to its region. Picking a region connection goes to its first region.
- Picking a comment on a region in the comments list turns the view on the same way.
