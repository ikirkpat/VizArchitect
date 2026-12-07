# Flow: Paste a cut item (request 2, 3, 5)

```mermaid
flowchart LR
  subgraph BG[background: MapActivity.RunInBackground]
    Check[IOpenSystem.CodeMoveCheckFor cut, target]
  end
  Planner([Planner]) -->|right-click → Paste, or Ctrl+V| View[SystemMapView / box menu]
  subgraph ViewModels
    View --> Cmd[CodeLevelViewModel.PasteCommand]
    Cmd --> Target[CodeMoveMenu.TargetOf: selected box, else the level's scope]
    Target --> Known{Targets says refused?}
    Known -- yes --> Error[IDialogService.ShowError reason]
    Known -- no, or still checking --> Check
    Check --> Refused{RefusedReason?}
    Refused -- yes --> Error
    Refused -- no --> Unused{LinksLeftUnused?}
    Unused -- yes --> Ask[IDialogService.Confirm per link: remove the package reference?]
    Unused -- no --> Move
    Ask --> Move[IOpenSystem.MoveCodeNode cut, target, removesUnusedLinks]
    Move --> Clear[SystemMapViewModel.Cut = null]
    Move -- DomainRuleException --> Error
  end
  subgraph Core[VizArchitect.Core]
    Check --> CoreCheck[move on a copy of the snapshot; keeps lastMove]
    Move --> CoreMove[reuses lastMove, SetPlanEntryChange: move + tagged link entries]
  end
  CoreMove --> Changed[Changed → levels reload, toast]
```

The box menu reads the cut's `Targets`, worked out in the background on Cut (D3), so Paste is
grayed out where it's refused without waiting. The links are checked in the background on Paste;
the UI thread only asks the question and applies the move, reusing that check's work (D4).
