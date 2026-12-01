# Core flow: start, edit and delete a plan (request 1, 8)

```mermaid
flowchart LR
  subgraph Api
    A1[IOpenSystem.StartPlan]
    A2[IOpenSystem.EditPlan]
    A3[IOpenSystem.DeletePlan]
  end
  subgraph ApiAdapters
    B[OpenSystemApi]
  end
  subgraph Editing
    C[OpenSystem.Apply: takes edit lock]
    C1[StartPlanChange]
    C2[EditPlanChange]
    C3[DeletePlanChange]
    O[OpenSystem.OpenPlan / ClosePlan]
  end
  subgraph Systems
    D1[SoftwareSystem.AddPlan: ID rules, unique ID, title not blank]
    D2[SoftwareSystem.EditPlan: same rules, dates kept, UpdatedAt = now]
    D3[SoftwareSystem.RemovePlan]
  end
  subgraph Storage
    E[(plans/&lt;id&gt;.json: write on save, delete on DeletePlan or ID change)]
  end
  A1 --> B --> C --> C1 --> D1
  A2 --> B
  A3 --> B
  C --> C2 --> D2
  C --> C3 --> D3
  C1 -- after apply --> O
  C3 -- was open --> O
  D1 -- DomainRuleException --> X[refused, nothing changes]
  D1 & D2 & D3 --> P[pending change] --> S[Save] --> E
```

- `IClock` gives `CreatedAt` and `UpdatedAt`; every change to a plan's entries also sets
  `UpdatedAt`.
- An ID change writes the new file and deletes the old one, like a component's ID change.
- Core keeps delete as an ordinary pending change. The desktop saves right after it, so the delete
  reaches the folder straight away (request 8); the command-line app saves every change straight
  away anyway. `OpenSystem.Save` drops the plan's own pending entry writes, since the plan no longer
  exists, and turns them into the file's delete.
