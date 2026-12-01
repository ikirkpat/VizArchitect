# Flow: tell an agent where code is (`map show`)

Breakdown 6, 6.1.

```mermaid
flowchart LR
  subgraph Agent
    A["map show --scope build-unit:c/b --open …"]
    H["{ ok, result: { codeMap: { boxes: [ { …, code: { file, path, line | problem } } ] } } }"]
  end
  subgraph Commands
    B[MapCommands.BuildShow]
  end
  subgraph Running
    C[SystemFolderRunner: open, read, close]
  end
  subgraph Output
    D["OutputMapper.BoxOf\nSpot → CodeOutput"]
    E[AnswerWriter]
  end
  subgraph CoreApi["Core.Api"]
    F["IOpenSystem.CodeMapFor\n(each box carries Spot)"]
  end
  subgraph Core
    G[CodeSpotFinder + IDiskProbe]
  end
  A --> B --> C --> F --> G
  F --> D --> E --> H
```

A read; it takes no edit lock and works while another app holds it.
