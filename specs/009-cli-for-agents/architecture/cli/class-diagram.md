# Class diagram: VizArchitect.App.Cli [NEW]

```mermaid
classDiagram
  direction LR
  class Program { +Main(args) }
  class Startup { +Services() : AddVizArchitectCore, AddCSharpCodeAdapter }
  class CommandTree { +Root() Command }
  class DescribeCommand { +Build() }
  class SystemCommands { show, create, edit }
  class ComponentCommands { list, add, edit, remove }
  class BuildUnitCommands { list, add, edit, remove }
  class ExternalSystemCommands { list, add, edit, remove }
  class LinkCommands { list, targets, add, remove }
  class CodeCommands { generate, refresh-all, grouping }
  class CodeLocationCommands { show, set, pick }
  class MapCommands { show }
  class FindCommand
  class PatternCommands { list }
  class LockCommands { lock, unlock }
  class SessionToken { +From(--session or VIZARCHITECT_SESSION) }
  class SystemFolderRunner { +Read(folder, query) : re-reads if the stamp moved +Change(folder, session, change) : saves; EditLockedException becomes "locked" }
  class ScopeText { +Parse(text) CodeScopeRef / CodeBoxRef }
  class OutputMapper { +Map(dto) output record }
  class AnswerWriter { +Ok(result) +Fail(error) : JSON or --text }
  class ISystemSessions { <<interface>> }
  class IOpenSystem { <<interface>> }

  Program --> Startup
  Program --> CommandTree
  CommandTree --> DescribeCommand
  CommandTree --> SystemCommands
  CommandTree --> ComponentCommands
  CommandTree --> BuildUnitCommands
  CommandTree --> ExternalSystemCommands
  CommandTree --> LinkCommands
  CommandTree --> CodeCommands
  CommandTree --> CodeLocationCommands
  CommandTree --> MapCommands
  CommandTree --> FindCommand
  CommandTree --> PatternCommands
  CommandTree --> LockCommands
  LockCommands --> ISystemSessions
  SystemFolderRunner --> SessionToken
  ComponentCommands --> SystemFolderRunner
  MapCommands --> ScopeText
  SystemFolderRunner --> ISystemSessions
  SystemFolderRunner --> IOpenSystem
  ComponentCommands --> OutputMapper
  ComponentCommands --> AnswerWriter
```

Layout (folders by technical kind, like the desktop): `Commands/` (one class per item group, plus
`CommandTree`, `DescribeCommand`), `Running/` (`SystemFolderRunner`, `ScopeText`, `SessionToken`), `Output/` (the
output records, `OutputMapper`, `AnswerWriter`), `Text/` (`CliText`: every message the app itself
prints), `Program.cs`, `Startup.cs`. The app references Core.Api and Domain.Common, and Core and
CodePort.Net only for `AddVizArchitectCore` and `AddCSharpCodeAdapter` in `Startup`, as the desktop
does.

Every item group's commands go through `SystemFolderRunner`; the item groups not drawn with arrows
depend on it, `OutputMapper` and `AnswerWriter` the same way `ComponentCommands` does.
