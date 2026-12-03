# Flow: build a method flow (request 1, 3, 4)

```mermaid
flowchart TB
  subgraph Api[Core.Api]
    Read[IOpenSystem.MethodFlowFor request]
  end
  subgraph Adapters[Core ApiAdapters]
    OSA[OpenSystemApi.MethodFlowFor] --> Snap[ReadSnapshot: shown or planned system, CodeIndex, CodeSpotFinder]
    Mapper[FlowMapper: tree to DTOs, spots, plan statuses]
  end
  subgraph Flows[Core Flows NEW]
    Builder[MethodFlowBuilder.Build]
    Builder --> Check{member has flow and HasFlows?}
    Check -->|no| Refuse[DomainRuleException]
    Check -->|yes| Walk[walk steps in order]
    Walk -->|member use, member on path| Back[ArrowBack to earlier path]
    Walk -->|member use, owned member with flow| Expand[expand its flow, path + member]
    Walk -->|member use, external or no flow| Leaf[leaf]
    Walk -->|interface or overridable use| Impl[ImplementationFinder: Decision, a branch per implementation]
    Walk -->|platform library and setting off| Skip[left out]
    Walk -->|path in Collapsed| Closed[IsCollapsed, children left out]
    Walk --> Runs[ClassBoxRuns: one box per run of one type; none for root's type]
  end
  Read --> OSA --> Builder
  Builder --> Mapper --> Read
```
