# Flow: run a command under a plan named by ID or file (request 3.4)

The same path opens the plan for `--plan` / `VIZARCHITECT_PLAN` and for the `plan` group's first
argument (D4).

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["vizarchitect … --plan P   ·   plan VERB P"]
  subgraph Commands
    Cmd --> Choice[PlanChoice.From or the plan argument → PlanArgument]
  end
  subgraph Running
    Choice --> Sys{--system given?}
    Sys -->|yes| UseSys[that .vas]
    Sys -->|no, P is a .vap| Pointer[ISystemSessions.PlanFileOf P → SystemFilePath]
    Sys -->|no, P is an ID| Here[the .vas in the working folder]
    Pointer -->|not found| FolderErr[folder failure: system not found, pass --system]
    UseSys --> Open[ISystemSessions.Open]
    Pointer --> Open
    Here --> Open
    Open --> Which{P is a .vap?}
    Which -->|yes| OpenFile["IOpenSystem.OpenPlanFile(full path)"]
    Which -->|no| ById["IOpenSystem.OpenPlan(PlanRef of the plans-folder plan with ID P)"]
    ById -->|none| RuleErr[rule failure]
  end
  subgraph Output
    OpenFile --> Run[the command's read or change]
    ById --> Run
    Run --> Answer["answer + planId, planFile"]
  end
  Answer --> Agent
```

A change command still takes the system's edit lock. Its plan's file is written wherever it is.
