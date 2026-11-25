# Flow: Startup wiring (Refactor goal)

```mermaid
flowchart TB
  subgraph Startup["App (App.axaml.cs)"]
    S[CreateMainWindow:<br/>new ServiceCollection]
    A[services.AddVizArchitectCore options =><br/>CodeLocationSettingsFilePath = app-data path]
    P[BuildServiceProvider]
    G[GetRequiredService ISystemSessions]
    H[new AvaloniaDialogService,<br/>new MainWindowViewModel sessions, dialogs,<br/>new MainWindow]
  end

  subgraph Core["Core (Api/)"]
    R[AddVizArchitectCore registers singletons:<br/>ISystemFolderStore → JsonSystemFolderStore<br/>ICodeLocationSettings → JsonCodeLocationSettings path<br/>SystemSessions<br/>ISystemSessions → SystemSessionsApi]
  end

  S --> A --> R --> P --> G --> H
```

Only Core is in the container; everything the app owns is still built with `new`.
