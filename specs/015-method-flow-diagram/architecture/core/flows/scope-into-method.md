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
    Walk -->|member use, owned member with flow| Open{own flow open? CHANGED}
    Open -->|top, OpensUsedMembers, or path in Opened| Expand[expand its flow, path + member]
    Open -->|otherwise| Shut[IsCollapsed: own flow not built; passed inner functions kept]
    Walk -->|member use, external or no flow| Leaf[leaf]
    Walk -->|interface or overridable use| Impl[ImplementationFinder: Decision, a branch per implementation]
    Walk -->|platform library and setting off| Skip[left out]
    Walk -->|path in Collapsed| Closed[IsCollapsed, nothing built under it CHANGED]
    Walk --> Runs[ClassBoxRuns: one box per run of one type; none for root's type]
  end
  Read --> OSA --> Builder
  Builder --> Mapper --> Read
```

**Starting collapsed (request 3.9, D5).** A used member below the top starts with its own flow
closed: the builder doesn't build it, and marks the node `IsCollapsed` with `CanCollapse` set when
the flow has steps. Inner functions passed to that member are written in the scoped method, so
their branches still show. The member's flow opens when its path is in `Opened`, or for every
member when `OpensUsedMembers` is true (the command-line app's `flow show`). A path in `Collapsed`
closes the node entirely. Nothing is built under any closed node, so a first read covers only the
scoped method's own steps.
