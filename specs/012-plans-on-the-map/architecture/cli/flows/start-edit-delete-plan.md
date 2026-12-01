# CLI flow: start, edit and delete a plan (request 1.2, 1.4, 8)

```mermaid
flowchart LR
  Agent([Agent]) --> A
  subgraph Commands
    A[system edit] --> B{plan options}
  end
  subgraph Running
    R[SystemFolderRunner.Change: open, change, save]
  end
  subgraph Api
    S[IOpenSystem.StartPlan id, title, description, links]
    E[IOpenSystem.EditPlan current, new id, title, description, links]
    D[IOpenSystem.DeletePlan id]
    Sd[IOpenSystem.EditSystemDetails: under a plan, planned]
  end
  B -->|start-plan| R --> S
  B -->|plan-title, plan-description, plan-link, plan-new-id| R
  R --> E
  B -->|delete-plan| R
  R --> D
  B -->|name, description, new-id| Sd
  S & E & D --> O[Save → answer: system, plan?, planId]
  O --> Agent
```

- With `--start-plan`, the new plan's ID is the answer's `planId`.
- With `--delete-plan`, the answer's `planId` names the deleted plan, so the agent sees which one went.
