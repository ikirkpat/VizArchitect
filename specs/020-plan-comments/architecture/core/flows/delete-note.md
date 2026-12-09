# Flow: Delete a note (Core)

Request action **Delete a note** (14).

```mermaid
flowchart TB
  A["IOpenSystem.RemoveNote(threadId, noteId)"] --> B["OpenSystemApi: no plan open → DomainRuleException"]
  B --> C["PlanNotes.Remove: author"]
  C --> D["IPlanNoteStore.Update(file, t => t.Remove(...)) or held threads"]
  D --> E{"PlanThreads.Remove"}
  E -->|no such note, not yours| X[DomainRuleException]
  E -->|a reply| F[reply removed, order kept]
  E -->|the comment| G[whole thread removed]
  D --> H["PlanFileRetry.Update"] --> I[(plan .vap threads)]
  C -. NotesChanged .-> J([caller re-reads])
```
