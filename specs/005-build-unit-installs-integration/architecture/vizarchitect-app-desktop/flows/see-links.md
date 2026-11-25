# Flow: See links (request breakdown 8)

```mermaid
flowchart TB
  subgraph Api["Core.Api"]
    CUR[IOpenSystem.Current.Integrations]
  end
  subgraph VM["App view models"]
    RL[ComponentLevelViewModel.Reload:<br/>MapLineViewModel per link whose source<br/>is in ComponentId]
  end
  subgraph View["Map"]
    DR[MapCanvas.Render: lines under boxes<br/>LinkGeometry.LineEnds, ArrowHead, LabelSpot<br/>label = pattern name]
    MV[box dragged → line ends follow<br/>positions from BoxPlacements]
  end
  CUR --> RL --> DR
  MV --> DR
```

Two links between the same boxes (one per pair) are two lines. `LinkGeometry` offsets them
sideways so both show.
