# Flow: show a planned flow, flag drift (request 1.6, 7.4, 7.6)

```mermaid
flowchart TB
  subgraph Planning
    Build[OverlayMerge.Build] --> Rank[entries by rank: code nodes, then flow steps, then links]
    Rank --> Step[FlowStepEntry.Apply: SoftwareSystem.Add/Edit/Move/RemovePlannedFlowStep]
    Step -->|member, parent or after step gone| Flag[PlanFlag with reason]
    Rank --> Link[LinkEntry: planned calls link added or marked removed]
    Build --> Status[PlannedSystem.StatusOf: step, method modified, type modified]
    Build --> Tree[PlanChangeTree: type › method › steps and calls links]
  end
  subgraph Systems
    Step --> SS[SoftwareSystem.Flows: rules for places and kinds]
  end
  Refresh[GenerateCodeChange: new flows from code] --> Build
  Status --> Read[MethodFlowFor and CodeMapFor fill PlanStatus]
```
