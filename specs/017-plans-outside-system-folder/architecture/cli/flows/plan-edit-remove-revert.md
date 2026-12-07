# Flow: `plan edit`, `plan remove`, `plan revert` (request 4.2–4.5, 5.4, 5.5, 5.7)

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["plan edit PLAN … · plan remove PLAN · plan revert PLAN"]
  subgraph Commands
    Cmd --> Build[PlanCommands.BuildEdit / BuildRemove / BuildRevert]
    Build -->|edit with no option, or --plan also given| Usage[usage failure]
  end
  subgraph Running
    Build --> Change["SystemFolderRunner.Change: open, open PLAN, take edit lock"]
    Change --> Which{verb}
    Which -->|edit| Edit["IOpenSystem.EditPlan(OpenPlanRef, …): file renamed only if named old-id.vap"]
    Which -->|remove| Del["IOpenSystem.DeletePlan(OpenPlanRef): file deleted wherever it is"]
    Which -->|revert| Rev[IOpenSystem.RevertPlanItem of the system: every change dropped]
    Edit --> Save["IOpenSystem.Save(null)"]
    Del --> Save
    Rev --> Save
    Change -->|EditLockedException| Locked[locked failure]
    Edit -->|DomainRuleException| Rule[rule failure]
  end
  subgraph Output
    Save --> Answer["edit / revert: PlanShowOutput · remove: id, file"]
  end
  Answer --> Agent
```
