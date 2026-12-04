# Flow: edit a method flow in a plan (request 7.1–7.5)

```mermaid
flowchart TB
  subgraph Api[Core.Api]
    W[AddFlowStep / EditFlowStep / MoveFlowStep / RemoveFlowStep]
  end
  subgraph Adapters[Core ApiAdapters]
    OSA[OpenSystemApi] --> NoPlan{plan open?}
    NoPlan -->|no| Refuse[DomainRuleException]
    NoPlan -->|yes| Edit[ApplyEdit: PlanItemRef.ForFlowStep, fields]
  end
  subgraph Editing
    Apply[OpenSystem.Apply: edit lock] --> SPE[SetPlanEntryChange.ApplyTo]
  end
  subgraph Planning
    SPE --> Fold[PlanEditor.Fold: FlowStepEntry]
    Fold --> Uses[FlowUses.Count before and after]
    Uses -->|0 to 1| AddLink[LinkEntry: calls Added]
    Uses -->|1 to 0| RemLink[LinkEntry: calls Removed]
    Fold --> Merge[OverlayMerge.Build]
    Merge -->|would flag| Undo[refused with flag reason]
  end
  Edit --> Apply
  W --> OSA
  Merge --> Changed[OpenSystem.Changed: screens re-read]
```
