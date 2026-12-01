# CLI flow: run any command under a plan, with `planId` on the answer (request 2.3, OQ22, OQ23)

```mermaid
flowchart LR
  Agent([Agent]) --> A
  subgraph Commands
    A[any command] --> B[CliOptions.CallFrom]
  end
  subgraph Running
    C["PlanChoice.From: plan option, no-plan option, VIZARCHITECT_PLAN"]
    D[SystemFolderRunner.Answer: planId known]
    E[Open: ISystemSessions.Open]
  end
  subgraph Api
    F[IOpenSystem.OpenPlan planId]
    G[the command's reads or writes]
  end
  subgraph Output
    H[AnswerWriter.Ok / Fail with planId]
  end
  B --> C --> D --> E
  C -->|both plan options| U[usage failure]
  E -- plan named --> F --> G
  E -- no plan --> G
  F -- no such plan --> R[rule failure]
  G --> H
  U & R --> H
  E -- folder / locked / disk --> H
  H --> Agent
```
