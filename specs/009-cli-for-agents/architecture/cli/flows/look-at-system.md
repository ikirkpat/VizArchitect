# Flow: look at the system (request 3)

Covers `system show`, `component list`, `build-unit list`, `external-system list`, `link list`,
`link targets`, `map show` (lines and breakdowns), `find`, `patterns list`, `code-location show`.

```mermaid
flowchart LR
  subgraph Caller
    A([e.g. map show --scope build-unit:core/api --open node:...])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    A --> P[MapCommands]
    P --> SC[ScopeText.Parse]
    SC --> R[SystemFolderRunner.Read]
    R --> M[OutputMapper]
    M --> W[AnswerWriter]
  end
  subgraph CoreApi["Core.Api / Core"]
    R --> O[Open: stamp, load, stamp again; re-read if it moved]
    O --> Q[CodeMapFor / Find / Current / IntegrationPatterns / LinkTargetsFor / CodeLocations]
  end
  subgraph Store
    O --> SF[(System folder)]
    O --> ST[(Machine settings)]
  end
  Q --> M
  W --> Out([stdout JSON, exit 0])
```
