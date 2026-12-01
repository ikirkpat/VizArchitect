# Flow: print or install the man page (request 2)

```mermaid
flowchart LR
  subgraph Caller
    A1([vizarchitect man])
    A2([vizarchitect man --json])
    A3([vizarchitect man --install])
    A4([man vizarchitect])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    M[ManCommand]
    RP[SystemFolderRunner.RunPage]
    R[SystemFolderRunner.Run]
    MP[ManPage]
    W[AnswerWriter]
  end
  subgraph Files
    P[(docs/vizarchitect.1 beside the app)]
    U[(XDG_DATA_HOME or ~/.local/share /man/man1/vizarchitect.1)]
  end
  A1 --> M -->|no --json| RP --> MP
  A2 --> M -->|--json| R
  A3 --> M -->|--install| R
  R --> MP
  MP -->|Read| P
  MP -->|Install: copy| U
  RP -->|ok| W -->|Page| O1([roff text, exit 0])
  R -->|ok| W -->|Ok| O2(["{ ok, result: { page } } or { installedTo, manPath }"])
  MP -->|IOException| E([error kind disk, JSON, exit 1])
  A4 --> U
```
