# CLI class diagram

```mermaid
classDiagram
  class CodeCommands {
    [CHANGED]
    BuildGrouping() [REMOVED]
  }
  class MapCommands { [CHANGED] map show --grouping }
  class FlowCommands { [CHANGED] flow show --grouping }
  class FindCommand { [CHANGED] find --grouping }
  class CommentCommands { [CHANGED] comment list / show --grouping }
  class CliOptions {
    [CHANGED]
    GroupingOption [NEW] : namespace | folder
    GroupingOf(parseResult, system) [NEW]
  }
  class SystemOutput { CodeGrouping [REMOVED] }
  class CodeGroupingOutput { [REMOVED] }
  class ResultFields { CodeGrouping [REMOVED]; system codeGrouping [REMOVED] }
  class IOpenSystem { <<interface>> Core.Api }

  MapCommands --> CliOptions
  FlowCommands --> CliOptions
  FindCommand --> CliOptions
  CommentCommands --> CliOptions
  CliOptions --> IOpenSystem : Current.StartingGrouping
  MapCommands --> IOpenSystem
  FlowCommands --> IOpenSystem
  FindCommand --> IOpenSystem
  CommentCommands --> IOpenSystem
```

`CliOptions` is where the CLI's shared options already live. The `docs/cli/` references
(command reference, answers reference, man page) change in the same commit.
