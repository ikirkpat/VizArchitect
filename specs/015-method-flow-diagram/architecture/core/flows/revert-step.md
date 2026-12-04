# Flow: revert a planned step or calls link (request 7.4, 7.5)

```mermaid
flowchart TB
  subgraph Api[Core.Api]
    R[RevertPlanItem PlanItemRef.ForFlowStep or link ref]
  end
  subgraph Editing
    Apply[OpenSystem.Apply] --> RPC[RevertPlanItemChange.ApplyTo]
  end
  subgraph Planning
    RPC --> Kind{step or link?}
    Kind -->|step| Drop[drop FlowStepEntry and steps placed after or inside it]
    Drop --> Uses[FlowUses.Count: re-check first and last use]
    Uses -->|use gone| DropLink[drop the calls LinkEntry it added]
    Uses -->|use back| DropRem[drop the calls LinkEntry that removed it]
    Kind -->|calls link| DropOne[drop only that LinkEntry]
  end
  R --> Apply
  RPC --> Changed[Changed]
```
