# Flow: an agent's edit session (request 5.2, 5.2.1)

```mermaid
flowchart LR
  subgraph Caller
    A([lock]) 
    U([unlock --session t])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    A --> LC[LockCommands.lock]
    U --> UC[LockCommands.unlock]
    LC --> W[AnswerWriter]
    UC --> W
  end
  subgraph CoreApi["Core.Api / Core"]
    LC --> SS[ISystemSessions.StartEditSession]
    SS --> TK{EditLock.Take as cli-session}
    TK -- held by another live app --> X[EditLockedException]
    TK -- "free, or stale (past its limit)" --> NEW[Write record: holder, token, since, lastActivity]
    UC --> ES[ISystemSessions.EndEditSession]
    ES --> REL{Record's id = t?}
    REL -- yes --> DEL[Delete lock file]
    REL -- no --> X2[EditLockedException]
  end
  subgraph Store
    NEW --> LF[(.vizarchitect.lock)]
    DEL --> LF
  end
  W --> O([stdout: session token / ok])
  X --> E([error kind locked])
  X2 --> E
```

A session with no command for 10 minutes is stale: the next app to take the lock replaces it.
