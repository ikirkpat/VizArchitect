# Flow: Show Hidden… and Show All Hidden while Diffs Only is on (request 5.2)

```mermaid
flowchart TB
  User([Architect]) --> Pick{View menu}
  subgraph VM[View models]
    SH[ShowHidden: ShowHiddenDialogViewModel over HiddenBoxes = Hide's list ∪ hidden by Diffs Only]
    Show[Show picked: remove from Hide's list; add to shownByHand when IsOutsideDiffs]
    SA[ShowAllHidden: clear Hide's list and shownByHand]
    Off[turnOffDiffsOnly → SystemMapViewModel.TurnOffDiffsOnly]
    LV[reload level(s)]
  end
  subgraph Views
    Dlg[ShowHiddenDialog]
  end
  Pick -- Show Hidden… --> SH --> Dlg --> Show --> LV
  Pick -- Show All Hidden --> SA --> Off --> LV
```

Show Hidden… and Show All Hidden are enabled whenever `HiddenBoxes` isn't empty, so they also turn
on when only Diffs Only has hidden something.
