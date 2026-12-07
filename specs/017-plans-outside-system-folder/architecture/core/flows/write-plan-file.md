# Flow: start, save, Save As and rename a plan file (request 1.1, 1.2, 1.3, 1.5, 2, 4.1–4.3, 4.5)

```mermaid
flowchart TB
  App([Desktop / CLI]) --> Call["StartPlan(…, filePath) · EditPlan(PlanRef, …) · SavePlanAs(path, folder) · Save(folder)"]
  subgraph Api[Core.Api adapter]
    Call --> Map[OpenSystemApi: PlanRef / path → PlanPlace]
  end
  subgraph Editing
    Map --> Lock[OpenSystem.Apply: take edit lock]
    Lock --> Change{which change}
    Change -->|start| Start[StartPlanChange: place = filePath or plans folder/id.vap]
    Change -->|edit| Edit[EditPlanChange: new ID; file renamed only if named old-id.vap]
    Change -->|Save As| Move[MovePlanChange: open plan → new place; old file not deleted]
    Start --> Rule
    Edit --> Rule
    Move --> Rule
    Rule{SoftwareSystem: place in plans folder and ID taken there?}
    Rule -->|yes| Refuse[DomainRuleException naming the plan with that ID]
    Rule -->|no| Pending[pending FilesToWrite = ItemRef.ForPlan place]
    Pending --> Save[OpenSystem.Save: one write of all unsaved work]
  end
  subgraph Storage
    Save --> Path[FilePathOf: plans folder/name or full path]
    Path --> Pointer["pointer = GetRelativePath(plan file folder, this system's .vas)"]
    Pointer --> Write[SafeFileWriter.Write]
    Write --> Rename{system ID changed?}
    Rename -->|yes| Rewrite[rewrite every loaded plan's pointer]
  end
  subgraph Settings
    Write --> Recent{outside a plans folder?}
    Recent -->|yes| Note[IRecentPlans.Note system file, plan file]
  end
  Write --> Disk[(plan file .vap)]
```

- The desktop app writes at File → Save or Save As. The command-line app writes when each command
  runs (`Save(null)` after the change).
- Save As then reloads the system steady. The old file (in the plans folder, or still on the
  recent list) comes back into the list as last saved, and the new file stays open (request OQ3).
- The pointer always names the system that is saving it, so a plan opened against another system
  points to that system after its next save (request OQ10).
- A failed write leaves every file as it was (`SafeFileWriter`), and the unsaved work stays.
