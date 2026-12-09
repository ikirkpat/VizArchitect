# Flow: Delete a note (command line)

Request action **Delete a note** (14).

```mermaid
flowchart LR
  A["comment remove <thread> <note>"] --> B["SystemFolderRunner.ChangeNotes: no lock"]
  B --> C["IOpenSystem.RemoveNote(threadId, noteId)"]
  C --> D["{} → AnswerWriter"]
  C -->|"DomainRuleException (not your note, …) / IOException"| E["rule / disk"]
```
