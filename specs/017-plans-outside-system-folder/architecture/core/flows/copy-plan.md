# Flow: copy a plan file (request 1.4, 1.5)

```mermaid
flowchart TB
  Cli([CLI]) --> Copy["ISystemSessions.CopyPlan(source, target, overwrite)"]
  subgraph Editing
    Copy --> Target["PlanFileFormat.FileFor(target, plan ID)"]
    Target --> Exists{target file exists and not overwrite?}
    Exists -->|yes| Refuse1[DomainRuleException: a plan file is already there]
    Exists -->|no| InPlans{target is the plan's system's plans folder?}
    InPlans -->|yes| Clash{store.PlanIdsIn plans folder has this ID, in another file?}
    Clash -->|yes| Refuse2[DomainRuleException naming that plan]
    Clash -->|no| Write
    InPlans -->|no| Write[store.CopyPlanFile]
    Write --> Recent{outside a plans folder?}
    Recent -->|yes| Note[IRecentPlans.Note system file, copy]
  end
  subgraph Storage
    Write --> Read[read source .vap; resolve its system file]
    Read --> Pointer[pointer = path from the copy's folder to that system file]
    Pointer --> Safe[SafeFileWriter.Write]
  end
  Safe --> Disk[(copy .vap)]
```

- No edit lock, no open system (request OQ8). The source is never changed.
- Overwriting the same file name is allowed with `overwrite`. That replaces the file, so it
  isn't counted as an ID clash with itself (request OQ7, OQ24).
