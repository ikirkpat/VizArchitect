# Flow: Start a thread (command line)

Request action **Start a thread** (17).

```mermaid
flowchart LR
  subgraph Commands
    A["comment add <target>... --message [--inside]"] --> B[CommentCommands.BuildAdd]
  end
  subgraph Running
    C["SystemFolderRunner.ChangeNotes: open system + plan, no lock"] --> D["ScopeText: targets → ThreadPlaceDto (OnItems / InsideOf / InsideWorld)"]
  end
  subgraph Api["Core.Api"]
    E["IOpenSystem.StartThread(place, text)"]
  end
  B --> C --> D --> E
  E --> F["EmptyOutput {} → AnswerWriter; close (no Save)"]
  E -->|DomainRuleException / IOException| G["rule / disk"]
```
