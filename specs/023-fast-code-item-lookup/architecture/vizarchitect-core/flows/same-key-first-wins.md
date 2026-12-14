# Flow: code items with the same key, first one wins (action 7)

```mermaid
flowchart TB
  subgraph Systems
    N["CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]: built from lists in order, first add wins"]
    O --> K["NodeOf [NEW]"] --> L["CodeNodeLookup.FirstByKey [NEW]: Nodes in order, first add wins"]
  end
  C[any caller] --> N
  L -->|first node with that key| C
```
