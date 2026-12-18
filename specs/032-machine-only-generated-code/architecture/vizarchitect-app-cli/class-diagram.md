# VizArchitect.App.Cli: class diagram

```mermaid
classDiagram
  direction LR
  class SystemCommands {
    BuildShow() (unchanged)
  }
  class OutputMapper {
    SystemOf(SystemDto) [CHANGED]
  }
  class SystemOutput {
    <<record>>
    [CHANGED]
    CodeArtifacts [NEW]
    CodeArtifactsFolder [NEW]
  }
  class ResultFields {
    System [CHANGED: codeArtifacts, codeArtifactsFolder]
  }
  class CliText {
    [CHANGED: field descriptions]
  }
  class IOpenSystem {
    <<interface>>
  }
  SystemCommands ..> OutputMapper
  OutputMapper ..> SystemOutput
  OutputMapper ..> IOpenSystem
  SystemCommands ..> ResultFields
  ResultFields ..> CliText
```

No new commands or options; `system edit` can't change the choice or the folder.
