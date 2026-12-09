# Flow: report a project that can't be loaded (3, 3.1)

```mermaid
flowchart LR
  subgraph App["CLI or desktop app"]
    ask["code generate / Generate"]
    answer["answer: build units, each with codeProblem if any"]
  end
  subgraph Core["VizArchitect.Core"]
    run["GenerationRun.Read"]
    next["read the other build units asked for"]
  end
  subgraph Adapter["VizArchitect.CodePort.Net"]
    read["CSharpCodeAdapter.Read"]
    load["ProjectLoader.Load [CHANGED]"]
  end
  subgraph Roslyn["Roslyn / MSBuild"]
    open["MSBuildWorkspace.OpenProjectAsync"]
  end

  ask --> run --> read --> load --> open
  open -- "throws: no dotnet (3.1), no build host, or anything else" --> load
  load -- "not cancellation → LoadedProject.WithProblem(message)" --> read
  read -- "CannotLoadFormat: … Check that the .NET SDK is installed and the project has been restored." --> run
  run -- "ReadOutcome.Failed → codeProblem" --> next --> answer
```

A cancellation still propagates as before. Nothing above the adapter changes: Core already turns a
read problem into the build unit's `codeProblem`, and both apps already show it.
