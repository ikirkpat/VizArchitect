# Flow: reach the product and learn its commands (request 1)

```mermaid
flowchart LR
  subgraph Caller
    A([Agent runs: vizarchitect describe])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    P[Program] --> T[CommandTree.Root]
    T --> D[DescribeCommand walks the tree]
    D --> W[AnswerWriter: JSON]
    P -->|parse error| U[AnswerWriter.Fail usage, exit 2]
  end
  W --> R([stdout, exit 0])
  U --> R
```
