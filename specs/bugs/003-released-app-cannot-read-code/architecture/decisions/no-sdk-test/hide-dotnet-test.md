# Option: hide dotnet in its own collection

## Changes

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/NoDotnetTests.cs` [NEW] | `Read_NoDotnetOnPath_ReturnsCannotLoadProblem`: sets `PATH` to an empty temporary folder, reads `TestProjects/Calls/Calls.csproj` (copied to the output folder; no restore needed, since the load fails first), restores `PATH` in a `finally`, and asserts the problem starts with `string.Format(CSharpCodeAdapter.CannotLoadFormat, "Calls.csproj", …)`'s fixed parts and there are no nodes |
| Tests | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/ProcessEnvironmentCollection.cs` [NEW] | `[CollectionDefinition(Name, DisableParallelization = true)]`, so tests that change the process's environment run alone, after the parallel ones |
| Docs | `docs/architecture/test-suites/integration-tests/architecture.md` | Records the exception: a test that changes the process environment goes in `ProcessEnvironmentCollection` |

No API contract change.

## Trade-offs

- ✅ An automated test of the real no-.NET failure, through real Roslyn.
- ✅ Fails today (the crash escapes), so it's a proper red-green test for D2.
- ⚠️ An exception to the suite's parallel rule, recorded in its doc.
- ⚠️ Relies on Roslyn finding `dotnet` through `PATH`; if that changes, the test may stop hiding it
  (it would then fail, not pass silently, since the read would succeed).

## Class diagram

```mermaid
classDiagram
  class ProcessEnvironmentCollection {
    [NEW] Name
    DisableParallelization = true
  }
  class NoDotnetTests {
    [NEW] Read_NoDotnetOnPath_ReturnsCannotLoadProblem()
  }
  NoDotnetTests ..> ProcessEnvironmentCollection : Collection
  NoDotnetTests ..> CSharpCodeAdapter : reads
```

## Flow

```mermaid
flowchart LR
  test["NoDotnetTests"] -- "PATH = empty folder" --> read["CSharpCodeAdapter.Read(Calls.csproj)"]
  read --> load["ProjectLoader.Load"] --> open["MSBuildWorkspace: start 'dotnet' fails"]
  open -- Win32Exception --> load -- WithProblem --> read -- "CannotLoadFormat problem" --> test
```
