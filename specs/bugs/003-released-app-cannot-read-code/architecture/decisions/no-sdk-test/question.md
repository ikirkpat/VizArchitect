# D4: How do we test that a machine with no .NET gets a build unit problem, not a crash?

## Decision (2026-12-09)

Hide dotnet in its own collection ([hide-dotnet-test.md](hide-dotnet-test.md)), as a recorded exception to the integration suite's parallel rule.

## What this decision is solving

Request answer 3.1: with no .NET SDK installed, reading a build unit gives it the "check the .NET
SDK" problem. D2 changes `ProjectLoader` to make that happen, and it needs a test. Every machine
that runs the tests has .NET, so the test has to make it look missing.

| Where | What it does today |
|---|---|
| `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:31` | Creates the `MSBuildWorkspace` itself; there's no seam to swap it |
| `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/CSharpCodeAdapterTests.cs` | Reads real sample projects through `CSharpCodeAdapter`, in `SampleProjectsCollection` |
| Found while designing | Running the read with `PATH` set to a folder without `dotnet` gives exactly bug 003's no-SDK failure (`An error occurred trying to start process 'dotnet'`); `DOTNET_HOST_PATH` doesn't affect it |

## Fixed no matter which option

- The behavior under test is `CSharpCodeAdapter.Read` returning `CannotLoadFormat`'s problem with
  no nodes.
- No new test project.

## The question

> "Should an integration test hide `dotnet` by emptying `PATH` while it reads, running on its own
> so it can't affect other tests, or should the no-.NET case only be checked by hand?"

## Why it matters

This is a decision with no option that follows every convention:

- `docs/architecture/test-suites/integration-tests/architecture.md` says tests share no setup "so
  tests can't see each other's files and can run in parallel". `PATH` belongs to the whole test
  process, so a test that changes it must not run alongside others.
- `docs/conventions/code-style.md` asks for tests for new functionality, which a manual check
  doesn't meet.
- A seam in `ProjectLoader` would need a unit test project for the adapter, which doesn't exist,
  and `service-architecture.md` says no new project without asking.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| Hide dotnet in its own collection | [hide-dotnet-test.md](hide-dotnet-test.md) | One integration test empties `PATH` while it reads, in a collection that runs alone | Integration tests "can run in parallel" (this one runs alone) |
| Check by hand | [manual-no-sdk-check.md](manual-no-sdk-check.md) | Verify in a clean container while implementing; no automated test | "Write tests for new functionality" |

## Recommendation

**Hide dotnet in its own collection.** It breaks the least: one test class runs on its own after
the others (xUnit's `DisableParallelization`), and it still tests the real adapter against real
Roslyn, the way the suite's other tests do. Pick **check by hand** if you'd rather keep every
integration test parallel and accept that a later change could bring the crash back unnoticed.
