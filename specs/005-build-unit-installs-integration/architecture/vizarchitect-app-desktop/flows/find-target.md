# Flow: Find a target while linking (request breakdown 4)

```mermaid
flowchart TB
  U((Architect)) -->|pointer over box| CV

  subgraph View["Map"]
    CV[MapCanvas]
    TL[target look: border color ≠ selection<br/>+ paired target point icon where arrow lands]
    NA[not-allowed look + reason text]
    NOP[source box: no look]
  end

  subgraph VM["App view models"]
    V[LinkingViewModel.VerdictFor box<br/>dictionary lookup in LinkTargetsDto]
  end

  subgraph Core["Core, at StartLinking"]
    R[SoftwareSystem.LinkTargetsFor:<br/>per build unit in the component:<br/>pair from catalog, already linked by pair?,<br/>loop? follow same pattern's links from target,<br/>if source point or pattern blocks loops]
  end

  R -.->|LinkTargetsDto, once| V
  CV --> V
  V -->|Pair| TL
  V -->|RefusedReason| NA
  V -->|source itself| NOP
```
