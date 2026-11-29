# Flow: See and fix a link that doesn't match the other build unit's code (request 5.2, 5.2.1, 5.3.2)

```mermaid
flowchart TB
  U((Architect)) -->|select a line with a warning marker| SEL
  U -->|Refresh in the warning bar or line menu| RF

  subgraph View["Map + SystemMapView"]
    MK[MapCanvas: warning marker on the line;<br/>far end drawn as a stand-in box named from the code]
    BAR[warning bar: MapText.MismatchFormat<br/>build unit name + last generated or Never generated + Refresh]
  end

  subgraph VM["App view models"]
    SEL[Level.SelectedLine.Mismatch → bar shown]
    RF[RefreshMismatchedCommand → SystemMapViewModel.GenerateCode<br/>Mismatch.BuildUnit]
    RL[levels reload on Changed]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor → CodeLineDto.Mismatch]
    GC[IOpenSystem.GenerateCode]
  end

  subgraph Core
    MM[CodeMapBuilder: target key not in that build unit's<br/>current nodes → MismatchDto; stand-in box from the key]
    GEN[CodeGeneration.Run: see generate-code.md]
  end

  CM --> MM --> MK
  SEL --> BAR
  RF --> GC --> GEN
  GEN -->|Changed| RL --> CM
```

Mismatch isn't saved, so after the refresh a link whose node now exists simply comes back without
`Mismatch`. When the other build unit is gone, `CanRefresh` is false and the bar shows no button.
