# Flow: write progress as a log (action 4)

```mermaid
flowchart TB
  subgraph Startup
    P["Program: Run(args, Console.Out, Console.Error)"]
  end
  subgraph Commands
    C["code generate / code refresh-all\nCallFrom → CommandCall(Output, Log)"]
    PLn["new ProgressLog(call.Log)"]
  end
  subgraph Running
    R["SystemFolderRunner.Change(call, change, answer)"]
  end
  subgraph Api["Core.Api"]
    G["GenerateCode(units, progressLog)\nRefreshAllCode(progressLog)"]
  end
  Core[["Core run (see core flow)"]]
  subgraph Output
    W["ProgressLog.Report → one line to standard error"]
    A["AnswerWriter → one answer to standard output (unchanged)"]
  end

  P --> C --> PLn --> R --> G --> Core
  Core -. "GenerationProgressDto" .-> W
  R -- "after save" --> A
```
