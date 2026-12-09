# Flow: Edit a note (command line)

Request action **Edit a note** (13).

```mermaid
flowchart LR
  A["comment edit <thread> <note> --message"] --> B["SystemFolderRunner.ChangeNotes: no lock"]
  B --> C["IOpenSystem.EditNote(threadId, noteId, text)"]
  C --> D["{} → AnswerWriter"]
  C -->|"DomainRuleException (not your note, …) / IOException"| E["rule / disk"]
```
