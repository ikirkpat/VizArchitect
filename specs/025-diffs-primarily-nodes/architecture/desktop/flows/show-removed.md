# Flow: turn Show Removed on or off (request 5, 5.1, 5.2, 5.3, 5.4, 5.7, 5.8)

```mermaid
flowchart TB
  User([Architect]) --> Menu[View → Diffs → Show Removed check item NEW]
  subgraph VM[View models]
    MW[MainWindowViewModel.ToggleShowRemoved NEW]
    SM[SystemMapViewModel: flip IsShowingRemoved, set on every kept level NEW]
    On{turned on?}
    Forget[clear shownRemovedByHand]
    LV[shown level reloads; others marked out of date]
    Boxes[hide IsRemoved boxes − shownRemovedByHand, while off NEW]
    Diffs[while IsDiffsOnly: hide DiffMarks.IsOutside primarilyNodes, showRemoved CHANGED]
    Lines[ReplaceLines: drop IsWhollyRemoved lines while off NEW]
    Hint[empty hint: Show Only Diffs's, or the level's own]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor / MethodFlowFor / Current: DiffMarks, PlanStatus, IsWhollyRemoved]
  end
  Menu --> MW --> SM --> On
  On -- yes --> Forget --> LV
  On -- no --> LV
  LV --> Read --> Boxes --> Diffs --> Lines --> Hint
```

- Starts on. Works whenever a plan is open, with or without Show Only Diffs (Q8).
- A rolled-up line goes only when every link is removed (Q9). A line still carrying another link
  stays.
- With Show Only Diffs on too, the "less removed" answer drops an unchanged box kept only by removed
  lines; a box changed only by holding a removed item stays (Q10).
- Copied to a new window through `MapViewState`, kept across plans, never saved (Q12). A level made
  later takes the map's value when it's made.
