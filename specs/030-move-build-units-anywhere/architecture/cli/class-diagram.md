# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  class IOpenSystem { <<interface>> MoveBuildUnits(buildUnits, to) [NEW] }
  class BuildUnitCommands {
    BuildMove() [CHANGED: calls MoveBuildUnits with one BuildUnitRef]
  }
  class CliText {
    BuildUnitMoveCommand [CHANGED: no "Plan only."]
  }
  BuildUnitCommands --> IOpenSystem
  BuildUnitCommands --> CliText
```
