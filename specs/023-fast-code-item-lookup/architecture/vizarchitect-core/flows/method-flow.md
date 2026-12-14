# Flow: a user sees a member's method flow (action 5)

```mermaid
flowchart TB
  subgraph App
    U[Select a member]
  end
  subgraph ApiAdapters
    A[OpenSystemApi.MethodFlowFor on ReadSnapshot]
  end
  subgraph Systems
    F[SoftwareSystem.FlowOf] --> N["CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf [NEW]"]
  end
  U --> A --> F
  K -->|node.Flow or null| F --> A --> U
```
