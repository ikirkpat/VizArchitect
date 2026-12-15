# Flow: Expand Diffs From Here, on one box or several (request 4, 5, 6)

```mermaid
flowchart TB
  User([Architect]) --> Right[right-click a build unit or code box, one or several selected]
  subgraph Views
    Right
    Menu[box menu: Expand Diffs From Here NEW, only with a plan]
    Canvas[MapCanvas]
  end
  subgraph VM[View models]
    Items[LevelBoxMenuItems / SelectionMenuItems CHANGED: shown selected IsSystemCode boxes]
    Cmd[ExpandDiffsFromHereCommand NEW]
    Start[starting = StartingRefOf each qualifying shown selected box]
    Req[MapRequest + OpenDiffs starting]
    Keep[background: BoxesOf + DiffOpenings.KeptOf over HidingNow copy]
    Add[expanded += kept; collapsed -= kept]
    Done[ApplyMap, or ReloadAsync if any dropped]
    Fit[FitToView]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor: trace branches from starting boxes, cut after the last diff; open diff boxes holding reached items]
  end
  Right --> Items --> Menu --> Cmd --> Start --> Req --> Read --> Keep --> Add --> Done --> Fit --> Canvas
```

- Several starting boxes open the union of what each would open alone (one trace from all of them).
- External packages, their contents, package groups, component context boxes and lines in the
  selection are ignored (Q13, Q15).
