# Flow: Move a code item from the command line (request 2, 3, 5)

```mermaid
flowchart LR
  Agent([Agent]) -->|code move node --parent ref --remove-unused-links| Cmd
  subgraph Commands[Commands/CodeCommands]
    Cmd[BuildMove action] --> Parse[NodeOf node; ParentOf ref via ScopeText.ParseBox]
  end
  subgraph Running[Running/SystemFolderRunner.Change]
    Parse --> Open[open system and plan]
    Open --> Check[IOpenSystem.CodeMoveCheckFor]
    Check --> Move[IOpenSystem.MoveCodeNode node, parent, removesUnusedLinks]
    Move --> Save[save]
    Save --> Answer[read the moved box]
  end
  subgraph Output
    Answer --> Map[OutputMapper.Moved → MovedOutput]
  end
  Move -- DomainRuleException --> Fail[rule failure with Core's reason]
  Map --> Print[JSON or text answer]
```
