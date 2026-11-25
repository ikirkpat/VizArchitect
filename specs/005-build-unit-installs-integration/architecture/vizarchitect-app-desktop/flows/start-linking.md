# Flow: Start a link from a hover icon (request breakdown 3)

```mermaid
flowchart TB
  U((Architect)) -->|hover box| CV

  subgraph View["Map"]
    CV[MapCanvas: hovered box]
    G[LinkGeometry.IconSpots box, n]
    T[ToolTip: point name over an icon]
    GS[LinkGesture.Press onIcon<br/>move past threshold = Drag<br/>release first = Click]
    AR[draw arrow source → pointer]
  end

  subgraph VM["App view models"]
    SP[Level.SourcePointsOf box]
    ST[Level.StartLinking box, pointId:<br/>SelectedBox = box; Linking = new LinkingViewModel]
  end

  subgraph Api["Core.Api"]
    SPO[IOpenSystem.SourcePointsOn BuildUnit]
    LT[IOpenSystem.LinkTargetsFor componentId, buildUnitId, pointId]
  end

  subgraph Core
    SYS[SoftwareSystem.LinkTargetsFor]
  end

  CV --> SP --> SPO
  SP --> G --> CV
  CV --> T
  U -->|press icon| GS --> ST --> LT --> SYS
  SYS -->|LinkTargetsDto| ST
  ST --> AR
  U -->|scroll| Z[MapViewport.ZoomAt]
```
