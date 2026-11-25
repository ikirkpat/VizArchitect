# Flow: Remove an external system (request breakdown 4)

```mermaid
flowchart TB
  U((Architect)) -->|box menu Remove, or Delete / Backspace| R

  subgraph VM["App view models"]
    R[WorldLevelViewModel.RemoveSelected]
    G{selected box is the open system?}
    N[command disabled: nothing]
    Q[ask: remove question + link count per pattern<br/>MapLevelViewModel.LinkCountLines]
    C{confirmed?}
    RL[Reload: box and its lines gone]
  end

  subgraph Api["Core.Api"]
    RE[IOpenSystem.RemoveExternalSystem]
    CH[Changed]
  end

  subgraph Core
    O[OpenSystemApi → RemoveExternalSystemChange → OpenSystem.Apply]
    S[SoftwareSystem.RemoveExternalSystem: drop links touching it, both ways]
    P[(pending: delete its file; write files of sources that linked to it)]
  end

  R --> G
  G -->|yes| N
  G -->|no| Q --> C
  C -->|no| N
  C -->|yes| RE --> O --> S --> P
  O --> CH --> RL
```

A selected line is removed straight away, with no question (moved to `MapLevelViewModel`, see
`see-and-remove-system-links.md`).
