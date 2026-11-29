# Flow: Tell the viewed build unit, other owned build units and outside code apart (request 8, 4.2)

```mermaid
flowchart TB
  L[CodeLevelViewModel / ComponentLevelViewModel Reload]

  subgraph Core
    MB[CodeMapBuilder: Ownership per box<br/>scope's build unit and its nodes → Viewed<br/>other build units of the system → OtherOwned<br/>external packages → External]
  end

  subgraph VM["App view models"]
    BX[MapBoxViewModel.Ownership:<br/>Viewed → Owned, OtherOwned → OtherOwned, External → External<br/>world level: external systems → External]
  end

  subgraph View["Map"]
    F[MapCanvas fill: OwnedBoxFill E8F0FA,<br/>OtherOwnedBoxFill CFDDF0, ExternalBoxFill E2E2E2<br/>selected, target, not-allowed stay border-only]
  end

  L --> MB --> BX --> F
```

On the component level, the component's own build units are `Viewed`; build units of other
components reached by a line are `OtherOwned` edge boxes. Colors are never saved and can't be set.
