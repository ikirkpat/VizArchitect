# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  class MapCommands { +BuildShow() CHANGED  --diffs-only }
  class FlowCommands { +BuildShow() CHANGED  --diffs-only }
  class OptionNames { +DiffsOnly NEW }
  class CommandFailures { +ReadRefusable  now also on map show }
  class ResultFields { CHANGED hasLeftOutNeighbors }
  class OutputMapper { +CodeMapOf() CHANGED +FlowOf() CHANGED }
  class BoxOutput { +HasLeftOutNeighbors bool? NEW }
  class FlowNodeOutput { +HasLeftOutNeighbors bool? NEW }
  class CliText { +DiffsOnlyOption NEW +HasLeftOutNeighborsField NEW }
  class SystemFolderRunner { +Read() }
  class IOpenSystem { <<interface>> +CodeMapFor() +MethodFlowFor() }

  MapCommands --> OptionNames
  FlowCommands --> OptionNames
  MapCommands --> SystemFolderRunner
  FlowCommands --> SystemFolderRunner
  SystemFolderRunner --> IOpenSystem
  MapCommands --> OutputMapper
  FlowCommands --> OutputMapper
  OutputMapper ..> BoxOutput
  OutputMapper ..> FlowNodeOutput
  MapCommands --> CommandFailures
  MapCommands --> ResultFields
```

`hasLeftOutNeighbors` is printed only for a diffs-only read (`true` or `false`). Otherwise it's
null, so it's left out of the answer.
