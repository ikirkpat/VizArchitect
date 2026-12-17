# VizArchitect.App.Cli: class diagram

```mermaid
classDiagram
  class CodeCommands["CodeCommands [CHANGED]"] {
    -BuildGenerate()
    -BuildRefreshAll()
    -ParallelOption() [NEW]
  }
  class OptionNames["OptionNames [CHANGED]"] {
    +Parallel [NEW]
  }
  class ProgressLog["ProgressLog [CHANGED]"] {
    +Report(GenerationProgressDto)
  }
  class CliText["CliText [CHANGED]"]
  class IOpenSystem["«Core.Api» IOpenSystem"]
  CodeCommands ..> IOpenSystem : GenerateCode / RefreshAllCode(progress, n)
  CodeCommands --> ProgressLog
  CodeCommands ..> OptionNames
  ProgressLog ..> CliText
```

- `--parallel <n>` is an `Option<int?>` on `code generate` and `code refresh-all`, with a validator
  that refuses anything under 1 as a usage failure, before the system is opened.
- `ProgressLog` writes `[done/total]` from `BuildUnitsDone` and writes no line for a `Finished`
  report. Line formats are otherwise unchanged.
- If D1 picks option A, `Program.cs` and `Startup.cs` also change. That's in D1's write-up.
