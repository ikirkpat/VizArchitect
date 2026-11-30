# Flow: the desktop goes read-only, and takes over a session (request 5.1, 5.3.2, 5.3.3)

```mermaid
flowchart TB
  subgraph Store
    LF[(.vizarchitect.lock)]
  end
  subgraph Core
    W[IFolderWatcher.Touched] --> RD[Re-read lock record]
    RD --> CH[raise Changed]
    TO[TakeOverEditLock] --> BR{Holder is a session?}
    BR -- yes --> DEL[Break: delete record] --> CH
    BR -- no --> RE[DomainRuleException]
    AP[Apply first change] --> TK{EditLock.Take}
    TK -- free --> HB[Write record as desktop; heartbeat every 30 s]
    TK -- held --> EX[EditLockedException]
  end
  subgraph Desktop
    CH --> RO{CanEdit?}
    RO -- no --> BAN[Banner: holder + since; editing disabled]
    RO -- yes --> ED[Banner hidden; editing enabled]
    BAN --> TB([Take Over]) --> CF[Confirm] --> TO
    U([First edit]) --> AP
  end
  LF --> W
  DEL --> LF
  HB --> LF
```

The desktop's first edit can still race a session that starts in the same instant: then
`EditLockedException` comes back, and the desktop shows its message the way it shows any broken
rule, and goes read-only.
