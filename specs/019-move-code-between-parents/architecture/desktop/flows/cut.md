# Flow: Cut a code item (request 1)

```mermaid
flowchart LR
  Planner([Planner]) -->|right-click → Cut, or Ctrl+X| View[SystemMapView / box menu]
  subgraph ViewModels
    View --> Cmd[CodeLevelViewModel.CutCommand]
    Cmd --> Can{plan open, code box selected?}
    Can -- no --> Nothing[grayed out / does nothing]
    Can -- yes --> Menu[CodeMoveMenu.Cut]
    Menu --> State[SystemMapViewModel.Cut = CodeCut]
    State --> Mark[every level marks that box IsCut]
    State --> Fill[SystemMapViewModel.FillCutTargets]
    Fill --> Still{still the cut item?}
    Still -- yes --> Store[CodeCut.Targets = verdicts]
    Still -- no --> Drop[drop them]
  end
  subgraph BG[background: MapActivity.RunInBackground]
    Fill --> Targets[IOpenSystem.CodeMoveTargetsFor cut]
  end
  Targets --> Still
  Changed([Changed]) --> Stale[Targets = null] --> Fill
  subgraph Map
    Mark --> Draw[MapCanvas: faded, dashed outline]
  end
  Esc([Esc, another Cut, Paste, plan closed]) --> Clear[SystemMapViewModel.Cut = null]
```

A cut changes nothing in Core. It only asks, in the background, where the item may go (D3), so
the box menus and Ctrl+V can answer at once.
