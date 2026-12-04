# Flow: `flow show` (request 8.1)

```mermaid
flowchart LR
  subgraph Commands
    Cmd[FlowCommands.Show: read args] --> Box[CodeBoxes.Parse member]
  end
  subgraph Running
    Run[SystemFolderRunner: open system and plan, read, close]
  end
  subgraph Api[Core.Api]
    Read[IOpenSystem.MethodFlowFor: nothing collapsed, OpensUsedMembers true CHANGED]
  end
  subgraph Output
    Map[OutputMapper.FlowOf] --> Print[JSON or --text tree]
  end
  Box --> Run --> Read --> Map
```
