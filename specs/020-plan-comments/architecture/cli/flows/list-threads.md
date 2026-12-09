# Flow: List threads (command line)

Request action **List threads** (15).

```mermaid
flowchart LR
  subgraph Commands
    A["comment list [--on] [--waiting]"] --> B[CommentCommands.BuildList]
  end
  subgraph Running
    C["SystemFolderRunner.Read: open system + plan"] --> D["ScopeText reads --on into NoteTargetRef"]
  end
  subgraph Api["Core.Api"]
    E["IOpenSystem.Threads(filter)"]
  end
  subgraph Output
    F["OutputMapper.ThreadListOf → ThreadListOutput"] --> G[AnswerWriter]
  end
  B --> C --> D --> E --> F
```
