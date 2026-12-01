# Flow: note where code is written (Generate / Refresh)

Breakdown 2.3–2.5. Same trigger as today; only the data carried grows.

```mermaid
flowchart LR
  subgraph App["Desktop / CLI"]
    A[Generate / Refresh Code]
  end
  subgraph Api["Core.Api"]
    B[IOpenSystem.GenerateCode]
  end
  subgraph Core["Core"]
    C[CodeGeneration → GenerationRun]
    D["ReadMapping.NodeOf [CHANGED]\nfull path → CodePath inside code location\n(outside it → no spot)"]
    E[GenerateCodeChange → OpenSystem.Apply]
    F["CodeFiles / CodeNodeFileDocument [CHANGED]\nfile + line"]
  end
  subgraph Adapter["CodePort.Net"]
    G["SymbolReader [CHANGED]\ntype: first file by path order + line\nmember: own file + line"]
  end
  A --> B --> C -->|ICodeAdapter.Read| G
  G -->|CodeNodeInfo.Spot| C --> D --> E -->|Save| F
  F --> H[("code/*.json")]
  G --> I[("The user's code")]
```
