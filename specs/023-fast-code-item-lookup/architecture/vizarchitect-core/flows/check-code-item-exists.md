# Flow: starting a link, adding a planned link or a comment checks the code item exists (action 6)

```mermaid
flowchart TB
  subgraph App
    U[Start a link / add a planned link / comment on a code box]
  end
  subgraph ApiAdapters
    A[OpenSystemApi: ShownCodeNode]
  end
  subgraph Systems
    R[RequireCodeEndExists / plan item check] --> N["CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf [NEW]"]
  end
  U --> A --> N
  U --> R
  K -->|null → 'There's no code item with the key …'| A & R
  A & R --> U
```
