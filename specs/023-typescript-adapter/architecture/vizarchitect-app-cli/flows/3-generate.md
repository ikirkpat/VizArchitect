# Flow: 3. Generate a TypeScript build unit from the CLI

Same path as the desktop app's [read flow](../../vizarchitect-app-desktop/flows/3-read-code.md),
started from `code generate` or `code refresh-all`, with progress written to standard error.

```mermaid
flowchart LR
  subgraph Cli
    C[code generate / refresh-all] --> PL[progress log on stderr]
    C --> ANS[one JSON answer on stdout]
  end
  subgraph Api[Core.Api]
    C --> G[IOpenSystem.GenerateCode / RefreshAllCode + IProgress]
  end
  subgraph Core
    G --> R[GenerationRun]
  end
  subgraph Adapter
    R --> T[TypeScriptCodeAdapter.Read] --> N[[node reader]]
  end
  R -. progress .-> PL
```
