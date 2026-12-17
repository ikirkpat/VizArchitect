# Flow: Find components only (request 7, 7.1, 7.2)

```mermaid
flowchart LR
  Desktop([Move to Component dialog]) --> API[IOpenSystem.Find FindRequest text, null, true, Kinds=Component]
  subgraph Adapter[ApiAdapters: OpenSystemApi]
    API --> Finder[ItemFinder.Find ..., kinds]
  end
  subgraph Finding[Finding: ItemFinder]
    Finder --> Filter[skip items whose kind isn't in kinds]
    Filter --> Rank[best match first, as today]
  end
  Rank --> Dto[FoundItemDto per component: Name, KindLabel, Context, ItemId, PlanStatus]
  Dto --> Desktop
```

With `Kinds` null, Find works exactly as today for View → Find, the flow uses picker and the
command-line `find`.
