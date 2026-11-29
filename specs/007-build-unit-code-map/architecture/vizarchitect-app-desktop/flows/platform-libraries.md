# Flow: Show or hide platform libraries (request 6.7)

```mermaid
flowchart TB
  U((Architect)) -->|View → Show Platform Libraries toggle| C

  subgraph VM["App view models"]
    C[MainWindowViewModel.ShowPlatformLibrariesCommand<br/>→ SystemMapViewModel.ShowsPlatformLibraries]
    R[component and code levels reload]
  end

  subgraph Api["Core.Api"]
    CM[IOpenSystem.CodeMapFor ShowsPlatformLibraries]
  end

  subgraph Core
    MB[CodeMapBuilder: packages with IsPlatform<br/>and links into them left out when false]
  end

  C --> R --> CM --> MB
```

Off by default; screen state only, reset when another system opens. Other external packages always
show (OQ21).
