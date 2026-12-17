# Flow: reading one build unit (breakdown 3, 8.2)

```mermaid
flowchart TB
  subgraph Core["Core: Generating (app process)"]
    Pool["ReadPool.ReadOf: wait for 1 of N slots"]
    TCR["TaskCodeReads.Read: Task.Run"]
    Catch{"outcome"}
    Prob["CodeReadResult.WithProblem\n('Reading this build unit's code failed: …')"]
    Cxl["OperationCanceledException → run is failing (D4)"]
    Free["slot freed; BuildUnitProgress.Finished"]
  end
  subgraph Adapter["Adapter (same process, pool thread)"]
    Read["ICodeAdapter.Read(path, progress, cancel)"]
    Rep["reports: stages, members, ProjectsFound"]
  end
  Code[("The user's code")]

  Pool --> TCR --> Read --> Code
  Read --> Rep -. "BuildUnitProgress" .-> Pool
  Read -. "result / exception" .-> Catch
  Catch -- "result" --> Free
  Catch -- "other exception" --> Prob --> Free
  Catch -- "cancelled" --> Cxl --> Free
```

A hard crash (out of memory, stack overflow) ends the app, as today (BC6, narrowed).
