# Flow: turn Show Only Diffs on or off (request 2, 2.1, 2.2)

Today's Diffs Only flow, with the new menu and the answer picked by Primarily Nodes and Show Removed.

```mermaid
flowchart TB
  User([Architect]) --> Menu[View → Diffs → Show Only Diffs CHANGED]
  subgraph Views
    Menu
    Canvas[MapCanvas + empty hint]
  end
  subgraph VM[View models]
    MW[MainWindowViewModel.ToggleDiffsOnly]
    SM[SystemMapViewModel: flip IsDiffsOnly, set on every kept level]
    LV[shown level reloads; others marked out of date]
    P[hide DiffMarks.IsOutside IsPrimarilyNodes, IsShowingRemoved − shownByHand CHANGED]
    RL[ReplaceLines: draw lines with both ends on screen]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor / MethodFlowFor / Current, DiffMarks set]
  end
  Menu --> MW --> SM --> LV --> Read --> P --> RL
  RL --> Canvas
```

- Plan edits, Hide, `shownByHand`, the empty-level hint and turning off on plan close all work as
  they do today.
