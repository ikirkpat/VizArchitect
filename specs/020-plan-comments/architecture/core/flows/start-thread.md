# Flow: Start a thread (Core)

Request action **Start a thread** (5–8, 17). No edit lock, no `Apply`, no `Changed` (D1).

```mermaid
flowchart TB
  subgraph Api["Core.Api"]
    A["IOpenSystem.StartThread(place, text)"]
  end
  subgraph ApiAdapters
    B["OpenSystemApi: no plan open → DomainRuleException"] --> C["normalize targets (build unit as box → ForBuildUnit)"]
    C --> D["ThreadResolver on snapshot: every target found? else DomainRuleException naming it"]
  end
  subgraph Editing
    E["PlanNotes.Start"] --> F["author (find-author), IClock.Now"]
    F --> G{plan file saved?}
    G -->|no| H["hold in memory PlanThreads"]
    G -->|yes| I["IPlanNoteStore.Update(file, t => t.Start(place, note))"]
  end
  subgraph Feedback
    J["PlanThreads.Start: blank text → DomainRuleException; new t- id"]
  end
  subgraph Storage
    K["JsonPlanNoteStore → PlanFileRetry.Update"]
  end
  L[(plan .vap threads)]
  A --> B
  D --> E
  H --> J
  I --> K --> J
  K --> L
  E -. "new snapshot threads; NotesChanged" .-> M([caller re-reads])
```
