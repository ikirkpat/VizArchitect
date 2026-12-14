# Flow: the plan's change list names and labels code items (action 2)

```mermaid
flowchart TB
  subgraph App
    L[Plan change list]
  end
  subgraph ApiAdapters
    A[OpenSystemApi.PlanChanges / PlanMapper]
  end
  subgraph Planning
    T[PlanChangeTree: kind label] 
    NM[PlanItemNames: name, or key when missing]
  end
  subgraph Systems
    N["CodeNodeOf [CHANGED]"] --> O["owner lookup [NEW]"] --> K["NodeOf [NEW]"]
  end
  L --> A --> T --> N
  A --> NM --> N
  K -->|node or null| T & NM
  T & NM --> A --> L
```
