# Flow: 2.2 Pick the TypeScript adapter in the CLI

`AdapterOf` already accepts any ID; Core refuses an ID no adapter has when it reads. The only
code change is registration.

```mermaid
flowchart LR
  subgraph Cli
    C[build-unit add / edit --adapter typescript --code-path ...] --> BC[BuildUnitCommands.AdapterOf]
    L[build-unit list] --> OM[OutputMapper: languageAdapter = typescript]
  end
  subgraph Api[Core.Api]
    BC --> A[IOpenSystem.AddBuildUnit / EditBuildUnit]
    OM --> S[IOpenSystem.System]
  end
  subgraph Core
    A --> ST[(system folder: build unit JSON)]
    S --> ST
  end
```
