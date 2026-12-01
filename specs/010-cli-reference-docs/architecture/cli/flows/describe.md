# Flow: look up a command with describe (request 3, 1.2)

```mermaid
flowchart LR
  subgraph Caller
    A([vizarchitect describe])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    D[DescribeCommand]
    T[Walk the tree: every CliCommand]
    C[CliCommand: Result, ResultFields, Failures]
    X[CliText / ResultFields / CommandFailures]
    R[SystemFolderRunner.Run]
    W[AnswerWriter.Ok]
  end
  A --> D --> R --> T --> C
  C -.declared from.-> X
  T --> O[DescribeOutput: commands + docs]
  O --> W --> Out(["{ ok, result: { commands: [...resultFields, failures], docs } }"])
```
