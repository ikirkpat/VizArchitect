# Flow: a map read that opens diffs (request 2.1, 5.1)

```mermaid
flowchart TB
  Caller([Desktop level]) --> Api[CodeMapFor with OpenDiffs CHANGED]
  subgraph ApiAdapters
    Api --> Plan{plan open?}
    Plan -- no --> Refuse[DomainRuleException]
    Map[CodeMapMapper.ToDto + OpenedDiffs, CallStack CHANGED]
    Spots[CodeSpotFinder.WithSpots]
  end
  subgraph Planning
    Open[DiffOpening.Open NEW]
    Round{closed diff boxes with contents that hold something reached?}
    Focus[DiffFocus.ForCodeMap]
    Stack[DiffOpening.CallStackOf NEW: boxes holding a reached item]
  end
  subgraph CodeMaps
    Trace[ConnectionTrace.From CHANGED: starting boxes' items, then branches down and up, each cut after its last diff]
    Index[CodeIndex.LinksAt NEW, AncestorsOf]
    Build[CodeMapBuilder.Build with the query]
  end
  subgraph Snapshot[ReadSnapshot]
    Shown[shown system as planned, AllLinks]
  end
  Plan -- yes --> Open
  Open -- starting boxes --> Trace --> Index
  Trace --> Shown
  Trace -- isDiff --> Status[PlannedSystem.StatusOf + DiffFocus.IsDiff]
  Open --> Build --> Round
  Round -- yes: add to Expanded --> Build
  Round -- no --> Stack --> Focus --> Map --> Spots --> Caller
```

- With no starting boxes (View → Expand Diffs) the trace is skipped, every diff box counts, and
  `CallStack` is empty, so nothing is brought back.
- A read without `OpenDiffs` is today's read.
- A starting box that isn't a diff traces the same way: its branches find the diff items connected
  to it, and go on to the last diff on each (5.1.4).
