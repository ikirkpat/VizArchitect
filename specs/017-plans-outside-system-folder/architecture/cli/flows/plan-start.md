# Flow: `plan start` in a chosen place (request 1.3, 1.5, 5.3)

```mermaid
flowchart TB
  Agent([Agent]) --> Cmd["plan start ID --title T [--path F]"]
  subgraph Commands
    Cmd --> Read[PlanCommands.BuildStart: PlanOptions.Read → PlanEdit with StartPath]
    Read -->|--plan also given| Usage[usage failure]
  end
  subgraph Running
    Read --> Change[SystemFolderRunner.Change: open, no plan; take edit lock]
    Change --> Path["PlanFileFormat.FileFor(full F, ID)"]
    Path --> Start["IOpenSystem.StartPlan(ID, T, …, path or null)"]
    Start --> Save["IOpenSystem.Save(null): writes the file; joins recent if outside"]
    Start -->|DomainRuleException| Rule[rule failure]
  end
  subgraph Output
    Save --> Answer[PlanShowOutput; planId, planFile]
  end
  Answer --> Agent
```

A file already at the path is refused as `rule`. Starting never overwrites.
