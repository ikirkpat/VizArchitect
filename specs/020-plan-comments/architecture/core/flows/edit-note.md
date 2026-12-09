# Flow: Edit a note (Core)

Request action **Edit a note** (13).

```mermaid
flowchart TB
  A["IOpenSystem.EditNote(threadId, noteId, text)"] --> B["OpenSystemApi: no plan open → DomainRuleException"]
  B --> C["PlanNotes.Edit: author, IClock.Now"]
  C --> D["IPlanNoteStore.Update(file, t => t.Edit(...)) or held threads"]
  D --> E{"PlanThreads.Edit"}
  E -->|blank, no such note| X[DomainRuleException]
  E -->|author name or agent flag differ| Y["DomainRuleException NotYourNoteReason"]
  E -->|ok| F["text replaced, EditedAt = now"]
  D --> G["PlanFileRetry.Update"] --> H[(plan .vap threads)]
  C -. NotesChanged .-> I([caller re-reads])
```
