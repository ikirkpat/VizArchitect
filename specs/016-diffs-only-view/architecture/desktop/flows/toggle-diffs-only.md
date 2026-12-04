# Flow: turn Diffs Only on or off (request 1, 1.1, 2–4, 4.1, 4.2, 4.4, 5, 5.1, 5.3)

```mermaid
flowchart TB
  User([Architect]) --> Menu[View → Diffs Only check item, visible while IsPlanOpen]
  subgraph Views
    Menu
    Canvas[MapCanvas + empty hint]
  end
  subgraph VM[View models]
    MW[MainWindowViewModel.ToggleDiffsOnly]
    SM[SystemMapViewModel.ToggleDiffsOnly: flip IsDiffsOnly, set on every kept level]
    Off{turned off?}
    Clear[each level clears shownByHand]
    LV[shown level reloads; others marked out of date]
    RB[ReplaceBoxes: hide Hide's list ∪ IsOutsideDiffs − shownByHand]
    RL[ReplaceLines: keep allLines; draw lines with both ends on screen]
    Hint[ShownEmptyHint: DiffsOnlyEmptyHint when every box is hidden by Diffs Only]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor / MethodFlowFor / Current, marks set]
  end
  Menu --> MW --> SM --> Off
  Off -- yes --> Clear --> LV
  Off -- no --> LV
  LV --> Read --> LV --> RB --> RL --> Hint --> Canvas
```

- Turning Diffs Only off leaves Hide's list alone. Boxes hidden by hand stay hidden, and boxes the
  user brought back stay shown, since they were taken out of Hide's list when shown (request 5.1).
- Hide while Diffs Only is on adds the box to Hide's list and takes it out of `shownByHand`.
- Nothing is saved. Diffs Only lasts while the plan stays open (request 5.3).
