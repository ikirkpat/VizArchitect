# Flow: after the code changes, lookups see the new contents (action 8)

```mermaid
flowchart TB
  subgraph App
    U[Generate code / edit under a plan / rename a package / move code]
  end
  subgraph Editing
    E[OpenSystem.Apply: change]
  end
  subgraph Systems
    W["write through SetComponent / SetPackage… helpers [NEW]"] --> D[owner lookup dropped]
    NEWC["new BuildUnitCode / ExternalPackage: own key lookup, not built yet"]
    N["next CodeNodeOf"] --> R[owner lookup rebuilt from current lists] --> K[NodeOf on new contents]
  end
  subgraph ApiAdapters
    S[new ReadSnapshot: Copy/Snapshot start with no lookup]
  end
  U --> E --> W
  E --> NEWC
  E -->|Changed| S --> N
```
