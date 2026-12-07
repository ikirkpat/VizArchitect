# Flow: `plan copy` (request 1.4, 5.6)

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["plan copy PLAN TARGET [--overwrite]"]
  subgraph Commands
    Cmd --> Args[PlanCommands.BuildCopy: PlanArgument PLAN, TARGET, overwrite]
  end
  subgraph Running
    Args --> Kind{PLAN is a .vap?}
    Kind -->|yes| RunPath[runner.Run: source = full path]
    Kind -->|no, an ID| ReadSys[runner.Read: Plans → plans-folder plan with ID → FilePath]
    ReadSys -->|none| Rule1[rule failure]
    RunPath --> Copy["ISystemSessions.CopyPlan(source, full TARGET, overwrite)"]
    ReadSys --> Copy
    Copy -->|DomainRuleException| Rule2[rule failure]
    Copy -->|SystemFolderException / IOException| Fail[folder / disk failure]
    Copy --> Of["ISystemSessions.PlanFileOf(PlanFileFormat.FileFor(TARGET, id))"]
  end
  subgraph Output
    Of --> Answer["CopiedPlanOutput: id, title, file, systemFile"]
  end
  Answer --> Agent
```

No edit lock and no `--session` (request OQ8).
