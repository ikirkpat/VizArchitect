# Flow: Find with several tabs and windows (action 17)

```mermaid
flowchart TB
  subgraph Views
    F["Ctrl+F in a window → FindDialog owned by that window"]
    PICK["double-click (in place) / middle-click / Ctrl+double-click /\nCtrl+Shift+double-click / row menu"]
  end
  subgraph VM["View models"]
    FD["FindDialogViewModel(openSystem, active level's FindScope, window Grouping)"]
    MW["MainWindowViewModel.Find → Map.JumpTo(item, way)"]
    NAV["MapNavigator.Open(place, way, select + center)"]
  end
  subgraph Api["Core.Api"]
    FIND["Find(FindRequest + Grouping)"]
  end
  F --> FD --> FIND
  PICK --> FD --> MW --> NAV
```
