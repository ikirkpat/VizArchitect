# Flow: Reply (Core)

Request action **Reply** (11, 12).

```mermaid
flowchart TB
  A["IOpenSystem.Reply(threadId, text)"] --> B["OpenSystemApi: no plan open → DomainRuleException"]
  B --> C["PlanNotes.Reply: author, IClock.Now"]
  C --> D["IPlanNoteStore.Update(file, t => t.Reply(threadId, note)) or held threads"]
  D --> E["PlanThreads.Reply: blank or no such thread → DomainRuleException; appended last; new n- id"]
  D --> F["PlanFileRetry.Update"] --> G[(plan .vap threads)]
  C -. NotesChanged .-> H([caller re-reads])
```
