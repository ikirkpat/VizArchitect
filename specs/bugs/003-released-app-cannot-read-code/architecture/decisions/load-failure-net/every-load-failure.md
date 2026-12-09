# Option: every load failure

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter | `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs` | The `catch` filter becomes `when (exception is not OperationCanceledException)`; the comment says why: loading calls into Roslyn and MSBuild, whose failure types aren't documented |
| Adapter | `CSharpCodeAdapter.cs` | No change; `CannotLoadFormat` wraps the message as today |
| Docs | `docs/architecture/modules/VizArchitect.CodePort.Net.md` | The sentence on what `ProjectLoader.Load` catches changes (see doc changes) |

No API contract change.

## Trade-offs

- ✅ Matches the module's rule and request answer 3 exactly: no load failure crashes a command.
- ✅ Covers failures nobody has seen yet, in both apps, since both read through Core and the adapter.
- ✅ The exception's message stays in the problem text, so a real bug is still visible.
- ⚠️ A bug inside the load step (say a null reference in Roslyn) shows as "couldn't be loaded …
  check the SDK" instead of a crash with a stack trace, which is harder to debug.

## Class diagram

```mermaid
classDiagram
  class CSharpCodeAdapter {
    +Read(projectFilePath) CodeReadResult
    CannotLoadFormat
  }
  class ProjectLoader {
    +Load(projectFilePath) LoadedProject
    [CHANGED] any failure but cancellation → WithProblem
  }
  class LoadedProject {
    +Problem
    +WithProblem(problem)$
  }
  CSharpCodeAdapter --> ProjectLoader
  ProjectLoader --> LoadedProject
```

## Flow: report a project that can't be loaded (3, 3.1)

```mermaid
flowchart LR
  subgraph App["CLI or desktop app"]
    ask["code generate / Generate"]
  end
  subgraph Core["VizArchitect.Core"]
    run["GenerationRun.Read"]
  end
  subgraph Adapter["VizArchitect.CodePort.Net"]
    read["CSharpCodeAdapter.Read"]
    load["ProjectLoader.Load [CHANGED]"]
  end
  subgraph Roslyn["Roslyn / MSBuild"]
    open["MSBuildWorkspace.OpenProjectAsync"]
  end
  ask --> run --> read --> load --> open
  open -- "throws (no build host, no dotnet, …)" --> load
  load -- "LoadedProject.WithProblem(message)" --> read
  read -- "CannotLoadFormat" --> run
  run -- "build unit with codeProblem" --> ask
```
