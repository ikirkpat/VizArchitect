# Flow: Hide Everything Else, and bringing boxes back (request 7, 8, 9)

```mermaid
flowchart TB
  User([Architect]) --> Right[right-click a build unit or code box, one or several selected]
  subgraph Views
    Right
    Menu[box menu: Hide Everything Else NEW, with or without a plan]
    View[View → Show Hidden… / Show All Hidden, box menu Show Connected Nodes]
    Canvas[MapCanvas]
  end
  subgraph VM[View models]
    Cmd[HideEverythingElseCommand NEW]
    Kept[kept = qualifying shown selected boxes + their holders + their contents]
    Which[EverythingElse.BoxesToHide NEW]
    Hide[hidden += each; drop from shownByHand, shownRemovedByHand]
    Reload[OnHiddenChanged → RequestReload]
    Show[Show / ShowAllHidden / ShowConnectedNodes unchanged]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor unchanged]
  end
  Right --> Menu --> Cmd --> Kept --> Which --> Hide --> Reload --> Read --> Canvas
  User --> View --> Show --> Reload
```

- Lines to hidden boxes go, as with Hide. The zoom and pan don't change.
- It works on the current level of this window only, and is never saved.
