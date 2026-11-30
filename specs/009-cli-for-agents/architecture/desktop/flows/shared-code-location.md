# Flow: both apps use one machine code location (request 5.6)

```mermaid
flowchart LR
  subgraph Cli
    C([code-location set p --machine]) --> CS[SetMachineCodeLocation]
  end
  subgraph Desktop
    D[Status bar, code levels re-read on Changed]
  end
  subgraph Core["Core (each app's own copy)"]
    CS --> WS[JsonCodeLocationSettings: write]
    W2[IFolderWatcher on the settings folder] --> RR[Re-read machine code location]
    RR --> CH[raise Changed]
  end
  subgraph Store
    WS --> ST[(code-locations.json at DefaultCodeLocationSettingsFilePath)]
    ST --> W2
  end
  CH --> D
```

Both apps build Core with `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`, so they
read and write the same settings file.
