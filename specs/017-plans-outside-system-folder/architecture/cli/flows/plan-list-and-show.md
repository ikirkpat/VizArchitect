# Flow: `plan list` and `plan show` (request 3.3, 5.1, 5.2)

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["plan list · plan show PLAN"]
  subgraph Commands
    Cmd --> Build[PlanCommands.BuildList / BuildShow]
  end
  subgraph Running
    Build --> Read["SystemFolderRunner.Read (show: Plan = PLAN, opened by OpenPlanFile / OpenPlan)"]
    Read --> Plans["IOpenSystem.Plans: plans folder, then recent (Core, D2)"]
    Read --> Changes["IOpenSystem.PlanChanges (show)"]
    Read -->|no such plan| Rule[rule failure]
  end
  subgraph Output
    Plans --> List["PlanListOutput[]: id, title, file, recent"]
    Changes --> Show["PlanShowOutput: details, file, recent, changes"]
  end
  List --> Agent
  Show --> Agent
```

No edit lock. `system show` no longer prints `plans`, `plan` or `changes`.
