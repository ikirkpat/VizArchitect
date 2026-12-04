# Flow: `flow add / edit / move / remove / revert` (request 8.2)

```mermaid
flowchart LR
  subgraph Commands
    Cmd[FlowCommands: read args, build FlowStepDraft / FlowPlace / FlowStepRef]
  end
  subgraph Running
    Run[SystemFolderRunner: open with plan, apply, save, close]
  end
  subgraph Api[Core.Api]
    W[AddFlowStep / EditFlowStep / MoveFlowStep / RemoveFlowStep]
    R[RevertPlanItem ForFlowStep]
    Save[Save]
  end
  Cmd --> Run
  Run --> W --> Save
  Run --> R --> Save
  W -.->|DomainRuleException| Err[error kind rule]
```
