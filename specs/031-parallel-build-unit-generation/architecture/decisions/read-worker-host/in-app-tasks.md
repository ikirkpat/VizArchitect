# Option C: In the same app, on tasks

No child program. `TaskCodeReads` (Core's production `ICodeReads`) runs each read with
`Task.Run(() => adapter.Read(fullPath, progress))` on the .NET thread pool. `ReadPool` still allows
at most N at once, so that's at most N reads on N threads, all in the app's own process. An
exception a read throws is caught and becomes that read's problem.

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Generating/ICodeReads.cs` | `[NEW]` the port (kept, so tests can finish reads in any order) |
| Core | `Generating/TaskCodeReads.cs` | `[NEW]` runs the adapter on `Task.Run`; catches an exception into `CodeReadResult.WithProblem` |
| Core | `ApiAdapters/ServiceCollectionExtensions.cs` | `[CHANGED]` registers `ICodeReads` → `TaskCodeReads` |
| Apps | none | `Main` and start-up unchanged |
| Adapters | none for this decision | they must be safe to run several reads at once (each C# read already makes its own `MSBuildWorkspace`; the TypeScript adapter starts its own `node` per read) |
| Build | none | |

## Trade-offs

- ✅ The simplest option: no worker mode, no message format between programs, no results
  converted to JSON and back, no start-up cost per build unit.
- ✅ Progress and projects-found reports are plain method calls.
- ⚠️ A hard crash (out of memory, stack overflow) in one read ends the app. BC6 is narrowed to
  errors a read throws.
- ⚠️ All N reads share the app's memory (5 C# compilations at once).
- ⚠️ The adapters have never run several reads at once. Integration tests must prove they're
  thread safe.
- ⚠️ A read can't be killed. Stopping reads already going is D4.

## Class diagram

```mermaid
classDiagram
  class ReadPool["ReadPool [NEW]"]
  class ICodeReads["«port» ICodeReads [NEW]"] {
    +Read(adapterId, fullPath, progress) Task~CodeReadResult~
  }
  class TaskCodeReads["TaskCodeReads [NEW]"]
  class ICodeAdapter["«CodePort» ICodeAdapter"]
  ReadPool --> ICodeReads
  TaskCodeReads ..|> ICodeReads
  TaskCodeReads --> ICodeAdapter : Task.Run(Read)
```

## Flow: reading one build unit (breakdown 3, 8.2)

```mermaid
flowchart LR
  subgraph Core["Core (app process)"]
    Pool["ReadPool: slot taken"] --> TCR["TaskCodeReads: Task.Run"]
    Catch{"threw?"}
    Prob["CodeReadResult.WithProblem"]
    Free["slot freed"]
  end
  subgraph Adapter["Adapter (same process, pool thread)"]
    Read["ICodeAdapter.Read"]
  end
  Code[("The user's code")]
  TCR --> Read --> Code
  Read -. "result / exception" .-> Catch
  Catch -- yes --> Prob --> Free
  Catch -- no --> Free
```
