# Flow: turn Show Only Diffs on or off (request 2, 2.1, 2.2)

Today's Diffs Only flow, with the new menu and the mark picked by Primarily Nodes.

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
    Pick{IsPrimarilyNodes?}
    P[hide IsOutsidePrimaryDiffs − shownByHand NEW]
    O[hide IsOutsideDiffs − shownByHand]
    RL[ReplaceLines: draw lines with both ends on screen]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor / MethodFlowFor / Current, both marks set]
  end
  Menu --> MW --> SM --> LV --> Read --> Pick
  Pick -- yes --> P --> RL
  Pick -- no --> O --> RL
  RL --> Canvas
```

- Plan edits, Hide, `shownByHand`, the empty-level hint and turning off on plan close all work as
  they do today.
