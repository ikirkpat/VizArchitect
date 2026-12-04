# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  direction LR
  class CommandTree { +adds flow group CHANGED }
  class FlowCommands { +Show +Add +Edit +Move +Remove +Revert NEW; asks with OpensUsedMembers true CHANGED }
  class CommandNames { +Flow, flow verbs CHANGED }
  class OptionNames { +Kind +Uses +Text +Parent +Branch +After CHANGED }
  class ResultFields { +flow result fields CHANGED }
  class SystemFolderRunner
  class FlowOutput { +Root +ClassBoxes NEW }
  class FlowNodeOutput { +Path +CopyKey +Kind +Name +Text +Uses +ClassBox +Branches +LoopsBackTo +File +Line +PlanStatus NEW }
  class OutputMapper { +FlowOf(dto) CHANGED }
  class CodeBoxes { +parses member box text }
  class IOpenSystem
  CommandTree --> FlowCommands
  FlowCommands --> SystemFolderRunner
  FlowCommands --> CodeBoxes
  SystemFolderRunner --> IOpenSystem
  FlowCommands --> OutputMapper
  OutputMapper --> FlowOutput
  FlowOutput --> FlowNodeOutput
```
