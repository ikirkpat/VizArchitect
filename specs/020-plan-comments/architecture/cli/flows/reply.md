# Flow: Reply (command line)

Request action **Reply** (12).

```mermaid
flowchart LR
  A["comment reply <thread> --message"] --> B["SystemFolderRunner.ChangeNotes: no lock"]
  B --> C["IOpenSystem.Reply(threadId, text)"]
  C --> D["{} → AnswerWriter; close (no Save)"]
  C -->|DomainRuleException / IOException| E["rule / disk"]
```
