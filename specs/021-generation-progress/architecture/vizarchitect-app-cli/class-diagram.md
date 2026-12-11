# VizArchitect.App.Cli: class diagram

```mermaid
classDiagram
  direction LR
  class Program {
    tree.Run(args, Console.Out, Console.Error) [CHANGED]
  }
  class CommandTree {
    Run(args, output, log) [CHANGED]
  }
  class CliOptions {
    CallFrom(parseResult) [CHANGED: sets Log]
  }
  class CommandCall {
    <<record>>
    Output
    Log : TextWriter [NEW]
  }
  class CodeCommands {
    BuildGenerate() [CHANGED]
    BuildRefreshAll() [CHANGED]
  }
  class ProgressLog {
    <<Output>> [NEW]
    Report(dto)
  }
  class CliText {
    progress line formats [NEW]
    stage names [NEW]
  }
  class IOpenSystem {
    <<interface, Core.Api>>
    GenerateCode(units, progress) [CHANGED]
    RefreshAllCode(progress) [CHANGED]
  }
  Program --> CommandTree
  CommandTree --> CliOptions
  CliOptions --> CommandCall
  CodeCommands --> ProgressLog : new ProgressLog(call.Log)
  CodeCommands --> IOpenSystem
  ProgressLog ..|> IProgress~GenerationProgressDto~
  ProgressLog --> CliText
```

- `ProgressLog` writes each report straight away on the calling thread, under a lock, so lines
  are in order (unlike .NET's `Progress<T>`, which would post to the thread pool).
- `CommandTree.Run` keeps `InvocationConfiguration.Error` as it is; the log has its own writer.
- Line formats (in `CliText`):
  - stage start: `[3/13] MiRead.Core · Reading method flows (996)`; with no members:
    `[3/13] MiRead.Core · Loading project…`
  - member: `[3/13] MiRead.Core · Reading method flows · 120/996 Service.Place`
- The log is the same with `--text`; only standard output changes with `--text`.
