# Flow: a run that fails partway (action 5)

```mermaid
flowchart TB
  subgraph Core["Core: Generating/"]
    Q{"next build unit"} --> PB{"problem before reading?\n(no adapter, code path, code location)"}
    PB -- yes --> F1["ReadOutcome.Failed\n(no progress reported)"] --> Q
    PB -- no --> RD["adapter.Read(path, progress)"]
    RD --> PR{"result.Problem?"}
    PR -- yes --> F2["ReadOutcome.Failed\n(progress already showed LoadingProject)"] --> Q
    PR -- no --> OK["mapped"] --> Q
    Q -- "queue empty" --> AP{"Apply breaks a rule?"}
  end
  subgraph App["App"]
    E["Desktop: error dialog, overlay gone\nCLI: failure answer on stdout"]
    D["Desktop: overlay gone, code problems shown\nCLI: answer on stdout"]
  end
  AP -- "DomainRuleException" --> E
  AP -- no --> D
```

The run already carries on past a build unit it can't read; the next build unit's reports simply
follow. Nothing new is needed for a refused run: the call throws as today, and each app ends its
progress display when the call ends.
