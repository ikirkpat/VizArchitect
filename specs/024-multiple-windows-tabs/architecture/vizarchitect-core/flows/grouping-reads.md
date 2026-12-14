# Flow: reads that show code use the caller's grouping (actions 11.1, 17)

```mermaid
flowchart TB
  subgraph Callers
    D["desktop window: its Grouping"]
    C["CLI: --grouping, or StartingGrouping"]
  end
  subgraph Api["Core.Api"]
    R["CodeMapFor / MethodFlowFor / Find / ThreadsOn / ThreadList\n(request.Grouping)"]
  end
  subgraph Core["Core"]
    A["OpenSystemApi: read the shown system (actual or planned)"]
    Q["CodeMapMapper.ToQuery(request, request.Grouping)"]
    B["CodeMapBuilder / CodePaths / ItemFinder / ThreadResolver"]
    I["CodeIndex.ChildrenOf / AncestorsOf(owner, key, grouping)\n(packages: always namespace)"]
  end
  D --> R
  C --> R
  R --> A --> Q --> B --> I
  I --> B --> DTO["CodeMapDto / MethodFlowDto / FoundItemDto / ThreadDto"]
```
