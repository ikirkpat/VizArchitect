# Flow: a plan's changes are kept or flagged against the actual code (action 3)

```mermaid
flowchart TB
  subgraph App
    O1[Open a plan / code changes]
  end
  subgraph Planning
    M[OverlayMerge: is this added item already in the code?]
  end
  subgraph Systems
    N["actual.CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf [NEW]"]
  end
  O1 --> M --> N
  K -->|found → flag 'already exists'; else name check| M --> O1
```
