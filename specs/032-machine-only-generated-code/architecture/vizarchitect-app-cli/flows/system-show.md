# Flow: `system show` reports the choice and folder (breakdown 1.5)

```mermaid
flowchart LR
  Agent([Agent]) --> Cmd["system show"]
  subgraph Cli
    SC[SystemCommands] --> R["SystemFolderRunner.Read"] --> OM["OutputMapper.SystemOf CHANGED"]
  end
  subgraph Api[Core.Api]
    O["ISystemSessions.Open"]
    C["IOpenSystem.Current: CodeArtifacts, CodeArtifactsFolder NEW"]
  end
  Cmd --> SC
  R --> O --> C --> OM --> Out["{ ..., codeArtifacts, codeArtifactsFolder }"]
```
