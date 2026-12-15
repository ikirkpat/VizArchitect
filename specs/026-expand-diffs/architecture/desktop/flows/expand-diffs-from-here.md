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
    Back[background: HiddenCallStack.BroughtBack over HidingNow copy NEW]
    Keep[background: BoxesOf + DiffOpenings.KeptOf over hiding.With broughtBack CHANGED]
    Apply[ApplyBroughtBack NEW: out of Hide's list, into shownByHand / shownRemovedByHand, siblings into Hide's list]
    Add[expanded += kept; collapsed -= kept]
    Done[ApplyMap, or ReloadAsync if any dropped]
    Fit[FitToView]
  end
  subgraph CoreApi[Core.Api]
    Read[CodeMapFor: trace branches from starting boxes, cut after the last diff; open diff boxes holding reached items; CallStack NEW]
  end
  Right --> Items --> Menu --> Cmd --> Start --> Req --> Read --> Back --> Keep --> Apply --> Add --> Done --> Fit --> Canvas
```

- Several starting boxes open the union of what each would open alone (one trace from all of them).
- External packages, their contents, package groups, component context boxes and lines in the
  selection are ignored (Q13, Q15).
- Hidden boxes on the call stack come back (5.1.5, Q21–Q23): out of Hide's list with their
  off-stack children hidden in their place, or brought back from Show Only Diffs (not where only
  Primarily Nodes hides them) and Show Removed. Boxes the View toggles leave off stay off.
- With nothing on the call stack hidden, the flow is the same as before.
