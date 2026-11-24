# Flow: Add, edit and remove components (request breakdown 3)

```mermaid
flowchart TB
  U((Architect)) -->|add / edit / remove| VM

  subgraph App["App: view models and map"]
    VM[SystemMapViewModel<br/>Add / Edit / RemoveComponent]
    D[ComponentDialogViewModel<br/>ID, name, description]
    R[reload boxes from Changed]
    MC[MapCanvas + BoxLayout<br/>draws the boxes]
  end

  subgraph Core
    OS[OpenSystem.Apply<br/>Add / Edit / RemoveComponentChange]
    SYS[SoftwareSystem<br/>ID and name required,<br/>ID valid and unique,<br/>name unique ignoring case]
  end

  VM -->|add, edit| D
  D -->|cancel| X[no change]
  D -->|ok| OS
  VM -->|remove| OS
  OS --> SYS
  SYS -->|rule broken| ERR[dialog shows the reason]
  SYS -->|ok: change added to pending,<br/>title gets *| R --> MC
```

Each change reaches `components/<component-id>.json` at the next save: written, deleted, or (for an
ID change) the old file deleted and a new one written.
