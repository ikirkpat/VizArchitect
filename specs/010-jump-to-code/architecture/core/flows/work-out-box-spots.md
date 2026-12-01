# Flow: work out each box's place (every level work-out)

Breakdown 2.1, 2.2, 2.5.1, 3, 4.4. Runs inside `CodeMapFor`, for both apps.

```mermaid
flowchart LR
  subgraph App["Desktop level reload / CLI map show"]
    A[CodeMapFor request]
  end
  subgraph Api["Core.Api"]
    B[IOpenSystem.CodeMapFor]
  end
  subgraph Core["Core"]
    C[OpenSystemApi.CodeMapFor]
    D[CodeMapBuilder: boxes + lines, disk-free]
    E["CodeSpotFinder.WithSpots [NEW]\nper box: nothing to open? noted place?\ncode location? full path"]
    F["IDiskProbe [NEW]\nIsFile / IsFolder"]
  end
  A --> B --> C --> D --> C
  C --> E --> F --> G[("The user's code on disk")]
  E -->|CodeMapDto with Spot on every box| C --> B --> A
```
