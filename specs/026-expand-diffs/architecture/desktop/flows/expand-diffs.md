# Flow: View → Diffs → Expand Diffs (request 1, 2, 3)

```mermaid
flowchart TB
  User([Architect]) --> Menu[View → Diffs → Expand Diffs NEW]
  subgraph Views
    Menu
    Canvas[MapCanvas: lays out, folds, fits]
  end
  subgraph VM[View models]
    Cmd[Level.ExpandDiffsCommand NEW  greyed unless component or code level]
    Req[MapRequest + OpenDiffs, no starting boxes]
    Keep[background: BoxesOf + DiffOpenings.KeptOf over HidingNow copy NEW]
    Add[expanded += kept; collapsed -= kept]
    Dropped{dropped any?}
    Apply[ApplyMap]
    Reload[ReloadAsync]
    Fit[ViewRequested FitToView]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor → OpenedDiffs CHANGED]
  end
  Menu --> Cmd --> Req --> Read --> Keep --> Add --> Dropped
  Dropped -- no --> Apply --> Fit
  Dropped -- yes --> Reload --> Read2[CodeMapFor] --> Fit
  Fit --> Canvas
```

- Afterwards the boxes are ordinary open boxes (request 3): kept per level in the window, copied by
  `ViewStateCopy`, closed with Collapse, and plan changes open nothing by themselves.
