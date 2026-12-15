# Flow: a map read that opens diffs (request 2.1, 5.1)

```mermaid
flowchart TB
  Caller([Desktop level]) --> Api[CodeMapFor with OpenDiffs CHANGED]
  subgraph ApiAdapters
    Api --> Plan{plan open?}
    Plan -- no --> Refuse[DomainRuleException]
    Map[CodeMapMapper.ToDto + OpenedDiffs CHANGED]
    Spots[CodeSpotFinder.WithSpots]
  end
  subgraph Planning
    Open[DiffOpening.Open NEW]
    Round{closed diff boxes with contents that hold something reached?}
    Focus[DiffFocus.ForCodeMap]
  end
  subgraph CodeMaps
    Trace[ConnectionTrace.From NEW: starting boxes' items, then links both ways]
    Index[CodeIndex.LinksAt NEW, AncestorsOf]
    Build[CodeMapBuilder.Build with the query]
  end
  subgraph Snapshot[ReadSnapshot]
    Shown[shown system as planned, AllLinks]
  end
  Plan -- yes --> Open
  Open -- starting boxes --> Trace --> Index
  Trace --> Shown
  Open --> Build --> Round
  Round -- yes: add to Expanded --> Build
  Round -- no --> Focus --> Map --> Spots --> Caller
```

- With no starting boxes (View → Expand Diffs) the trace is skipped and every diff box counts.
- A read without `OpenDiffs` is today's read.
