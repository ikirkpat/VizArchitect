# Flow: read a build unit's C# code with the released desktop app (2)

```mermaid
flowchart LR
  subgraph User
    dev["developer: Generate Code / Refresh Code on a build unit"]
  end
  subgraph Desktop["Released desktop app (single file)"]
    vm["ComponentLevelViewModel → IOpenSystem"]
  end
  subgraph Core["VizArchitect.Core (bundled)"]
    gen["CodeGeneration → GenerationRun.Read"]
  end
  subgraph Adapter["VizArchitect.CodePort.Net (bundled)"]
    read["CSharpCodeAdapter.Read"]
    load["ProjectLoader.Load"]
  end
  subgraph Disk["Release folder"]
    host["BuildHost-netcore/…BuildHost.dll [CHANGED: on disk]"]
  end
  subgraph Machine["User's machine"]
    sdk["dotnet + .NET SDK"]
  end

  dev --> vm --> gen --> read --> load
  load -- "MSBuildWorkspace starts build host" --> host -- "runs on" --> sdk
  host -- "project info" --> load
  load --> read -- "CodeReadResult" --> gen -- "build unit read, or its codeProblem" --> vm --> dev
```

Same path as the CLI below the app; the desktop app gets the build host from the same
`src/Apps/Directory.Build.targets` (D1).
