# Class diagram: VizArchitect.App.Desktop (bug 004)

```mermaid
classDiagram
  class MapCanvas {
    +DrawnLines IReadOnlyList~DrawnLine~
    -PairKeyOf(line) string
    -RunsBack(line) bool [NEW]
    -AddSideBySide(drawn, lines, boxes) [CHANGED]
    -LineAt(mapPoint) MapLineViewModel
  }
  class LinkGeometry {
    <<static>>
    +SideBySide(from, to, index, count, runsBack) SideBySideLine [NEW]
    +SideOffset(index, count) double
    +LineEnds(from, to, sideOffset) LineEnds
    +LabelSpot(line, index, count) Point
    +SelfLoop(box) SelfLoop
  }
  class SideBySideLine {
    <<record struct>> [NEW]
    +Ends LineEnds
    +LabelSpot Point
  }
  class DrawnLine {
    <<record struct>>
    +Line MapLineViewModel
    +Ends LineEnds
    +LabelSpot Point
  }
  class MapLineViewModel {
    +SourceKey string
    +TargetKey string
    +Label string
  }
  MapCanvas ..> LinkGeometry
  LinkGeometry ..> SideBySideLine
  MapCanvas ..> DrawnLine
  DrawnLine --> MapLineViewModel
```

`MapLineViewModel` is the Integration (link) as the map shows it; its source and target boxes are
the System, External System, Build Unit, Type or Member at each end.
