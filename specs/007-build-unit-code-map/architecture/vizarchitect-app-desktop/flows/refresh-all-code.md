# Flow: Refresh all code (request 1.1.2)

```mermaid
flowchart TB
  U((Architect)) -->|Edit → Refresh All Code, Ctrl+R,<br/>or the button above the map| C

  subgraph VM["App view models"]
    C[MainWindowViewModel.RefreshAllCodeCommand<br/>→ SystemMapViewModel.RefreshAllCode]
    B[IsGenerating = true, busy overlay]
    D[re-read Current; problems of every<br/>build unit in the run → ShowError]
  end

  subgraph Api["Core.Api"]
    RA[IOpenSystem.RefreshAllCode]
  end

  subgraph Core
    SEL[requested = every build unit with<br/>a language adapter and a code path]
    RUN[CodeGeneration.Run requested, isRefreshAll<br/>same steps as generate-code.md]
    CH[GenerateCodeChange + LastRefreshedAt = now]
    P[(pending: code, package, build unit files + system.json)]
  end

  C --> B --> RA --> SEL --> RUN --> CH --> P
  CH -->|Changed| D
```

The status bar's "last refreshed" time is the system's `LastRefreshedAt`, now set by Refresh All.
