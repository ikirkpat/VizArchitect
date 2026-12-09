# Flow: read a build unit's C# code with the released command-line app (1, 1.1)

```mermaid
flowchart LR
  subgraph User
    dev["developer: vizarchitect code generate build-unit:app/hello"]
  end
  subgraph CLI["Released CLI (single file)"]
    runner["SystemFolderRunner.Answer"]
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
    proj["Hello.csproj (restored)"]
  end

  dev --> runner --> gen --> read --> load
  load -- "MSBuildWorkspace starts build host" --> host
  host -- "dotnet runs it; MSBuild from the SDK" --> sdk
  host -- "evaluates" --> proj
  host -- "project info" --> load
  load -- "LoadedProject" --> read -- "CodeReadResult (nodes)" --> gen
  gen -- "build unit, lastGeneratedAt" --> runner --> dev
```

Before the fix, `host` wasn't on disk: `MSBuildWorkspace` threw, and the exception escaped
`ProjectLoader`. Now `KeepBuildHostOnDisk` (D1) leaves it as files beside the executable.
