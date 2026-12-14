# Flow: a user moves a code item to another parent (action 4)

```mermaid
flowchart TB
  subgraph App
    U[Drag a code box onto a new parent]
  end
  subgraph ApiAdapters
    A[OpenSystemApi.CodeMoveCheckFor / MoveCodeNode: PrepareMove]
  end
  subgraph Editing
    E[OpenSystem.Apply: code move change]
  end
  subgraph Systems
    N["CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf [NEW]"]
    W["list write through helper [NEW] → drops owner lookup"]
  end
  U --> A --> N
  K -->|null → 'There's no code item with the key …'| A
  A --> E --> W
  E -->|Changed| U
```
