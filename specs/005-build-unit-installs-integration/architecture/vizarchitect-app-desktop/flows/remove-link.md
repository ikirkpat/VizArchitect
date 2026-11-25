# Flow: Select and remove a link (request breakdown 9)

```mermaid
flowchart TB
  U((Architect)) -->|click near line| CV
  U -->|right-click line| CV
  U -->|Delete / Backspace| KB

  subgraph View["Map / SystemMapView"]
    CV[MapCanvas: LinkGeometry.IsNearLine<br/>→ Level.SelectedLine; draw selection look]
    LM[LineMenu: Remove]
    KB[KeyBinding → Level.RemoveSelectedCommand]
  end

  subgraph VM["App view models"]
    SEL[SelectedLine set → SelectedBox = null]
    RM[RemoveIntegrationCommand: no question]
  end

  subgraph Api["Core.Api"]
    RI[IOpenSystem.RemoveIntegration IntegrationRef]
  end

  subgraph Core
    O[RemoveIntegrationChange → Apply<br/>pending: write source build unit file]
  end

  CV --> SEL
  CV -->|right-click| LM --> RM
  KB --> RM
  RM --> RI --> O
  O -->|Changed| RL[Reload]
```
