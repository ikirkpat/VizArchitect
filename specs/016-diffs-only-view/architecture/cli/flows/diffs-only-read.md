# Flow: an agent reads a level as diffs only (request 8, 8.1–8.4)

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["vizarchitect map show --scope S --diffs-only --plan P"]
  subgraph Commands
    Cmd --> MC[MapCommands / FlowCommands: read options, CommandCall]
  end
  subgraph Running
    Run[SystemFolderRunner: open system, open plan P]
    Err[DomainRuleException → rule failure]
  end
  subgraph CoreApi[Core.Api]
    Read["CodeMapFor / MethodFlowFor, DiffsOnly = true"]
  end
  subgraph Output
    Map[OutputMapper: boxes + hasLeftOutNeighbors]
    W[AnswerWriter: ok answer with planId]
  end
  MC --> Run --> Read
  Read -- no plan --> Err --> W
  Read -- ok --> Map --> W --> Agent
```

Each run stands on its own. To see the whole level, the agent runs the same read without
`--diffs-only` (request 8.4).
