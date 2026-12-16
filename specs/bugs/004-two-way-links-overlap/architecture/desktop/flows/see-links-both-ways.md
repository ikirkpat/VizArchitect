# Flow: see links both ways (request action 1)

```mermaid
flowchart TD
  subgraph View[Desktop map]
    U([User opens a level]) --> DL[MapCanvas.DrawnLines]
    DL --> G[group lines by PairKeyOf: both directions together]
    G --> AS[AddSideBySide: each line, index of count]
    AS --> SL{same box?}
    SL -- yes --> Loop[LinkGeometry.SelfLoop unchanged]
    SL -- no --> RB[RunsBack: source is the pair's second box NEW]
    RB --> SBS[LinkGeometry.SideBySide NEW]
    SBS --> Off[offset = SideOffset, flipped if runsBack]
    Off --> LE[LineEnds from, to, offset]
    SBS --> Lab[LabelSpot with index, or count-1-index if runsBack]
    LE --> DLn[DrawnLine: ends, label spot]
    Lab --> DLn
    DLn --> Draw[DrawLines: line, own arrowhead, own label]
  end
  subgraph Api[Core.Api]
    Lines[level's lines: source, target, label]
  end
  Lines --> DL
```
