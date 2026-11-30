# Flow: change the system (request 4, 5.3.1)

Covers `system edit`, the `add` / `edit` / `remove` commands, `link add` / `remove`,
`code generate` / `refresh-all` / `grouping`, `code-location set --shared`.
(`code-location set --machine` and `pick` change only this machine's settings and take no lock.)

```mermaid
flowchart LR
  subgraph Caller
    A([e.g. component add billing --name Billing --session t])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    A --> P[ComponentCommands.add]
    P --> K[SessionToken: --session or env]
    K --> R[SystemFolderRunner.Change]
    R --> M[OutputMapper] --> W[AnswerWriter]
  end
  subgraph CoreApi["Core.Api / Core"]
    R --> O[Open folder as editor t, or a one-off command]
    O --> T{EditLock.Take}
    T -- held by another live app --> L[EditLockedException]
    T -- ok --> C[AddComponent: rules checked]
    C --> S[Save]
    S --> G{One-off command?}
    G -- yes --> RL[Let go of the lock]
    G -- "no (session)" --> RF[Refresh session's lastActivity]
  end
  subgraph Store
    O --> SF[(System folder)]
    T --> LF[(.vizarchitect.lock)]
    S --> SF
  end
  L --> E1([error kind locked, with holder and since])
  C -->|DomainRuleException: nothing saved| E2([error kind rule])
  W --> Out([stdout JSON, exit 0])
```
