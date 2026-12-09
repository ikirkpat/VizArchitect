# Flow: Read a thread (command line)

Request action **Read a thread** (16).

```mermaid
flowchart LR
  A["comment show <thread>"] --> B["SystemFolderRunner.Read: open system + plan"]
  B --> C["IOpenSystem.Thread(id)"]
  C -->|DomainRuleException| E["rule"]
  C --> D["OutputMapper.ThreadOf → SingleThreadOutput"] --> F[AnswerWriter]
  E --> F
```
