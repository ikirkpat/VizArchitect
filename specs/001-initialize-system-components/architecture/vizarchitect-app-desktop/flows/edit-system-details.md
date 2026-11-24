# Flow: Change the system's ID, name or description (request breakdown 1.3.1, 1.3.2)

```mermaid
flowchart TB
  U((Architect)) -->|edit system| VM

  subgraph App["App: view models"]
    VM[SystemMapViewModel.EditSystemDetails]
    D[SystemDetailsDialogViewModel<br/>ID, name, description]
    R[reload map and title from Changed]
  end

  subgraph Core
    OS[OpenSystem.Apply<br/>EditSystemDetailsChange]
    SYS[SoftwareSystem.EditDetails]
  end

  VM --> D
  D -->|cancel| X[no change]
  D -->|ok| OS --> SYS
  SYS -->|ID or name rule broken| ERR[dialog shows the reason]
  SYS -->|ok: change added to pending| R
```

Reaches `system.json` at the next save. An ID change also rewrites every component file, since
each records its owner's ID.
