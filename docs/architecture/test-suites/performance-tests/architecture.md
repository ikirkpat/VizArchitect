# Architecture

How a test in the performance tests is structured and written, how the tests
are named and organized, and the infrastructure they share.

## Test structure

Every test is split into Given / When / Then, each marked with a `// Given` style comment, as in
the other suites. Given opens the MiRead copy (and makes the warm-up call), When is the timed
part, between `Stopwatch.StartNew()` and `stopwatch.Stop()`, and Then checks the result and the
time.

## Framework

xUnit v3 3.2.2, run through `xunit.runner.visualstudio` 3.1.5 and `Microsoft.NET.Test.Sdk`
18.12.0, with `Microsoft.Extensions.DependencyInjection` 10.0.10 to build Core the way the app
does. Timing uses `System.Diagnostics.Stopwatch`. The project is
`tests/Core/VizArchitect.Core.PerformanceTests/VizArchitect.Core.PerformanceTests.csproj`; versions
are set centrally in `Directory.Packages.props`.

Every test is `[Fact(Explicit = true)]`, and the class is `[Trait("Category", "Performance")]`.
Explicit tests are skipped by a normal `dotnet test` run (including `dotnet test VizArchitect.sln`),
so the full suite stays fast and a Debug run never fails on Release targets.

## Setup

Open a fresh copy of MiRead at the start of each test, in an `await using`:

```csharp
await using MiReadCopy miRead = await MiReadCopy.Open();
```

`MiReadCopy.Open()` copies `sample_systems/MiRead` to a new temporary folder, builds Core with
`AddCSharpCodeAdapter` and `AddVizArchitectCore`, opens `miread.vas`, and starts and opens an empty
plan. Then call the action once, untimed, so the timed call doesn't include the first-call cost:

```csharp
miRead.System.LinkTargetsFor(source, MiReadCopy.ReferencePointId);
```

## Execution

Time only the action, through `IOpenSystem` (`miRead.System`):

```csharp
Stopwatch stopwatch = Stopwatch.StartNew();
CodeMapDto map = miRead.System.CodeMapFor(request);
stopwatch.Stop();
```

For an action made of a change and a read (`PlanChange_ThenTheShownComponentsCodeMap_TakesASecondAtMost`),
both calls go inside the stopwatch.

Reading and writing the system folder (`FolderTimingTests`) is timed on `JsonSystemFolderStore`
itself, on `miRead.FolderPath`, after one untimed run so the disk cache is warm.

The suite runs one test at a time (`TestParallelization.cs` turns off xUnit's parallel test
classes), since a test running beside another shares the CPU and disk and reads as slower.

## Assertion

Check two things: the result isn't empty (so a fast but broken read doesn't pass), and the time
is within the target, with a message giving both numbers:

```csharp
Assert.NotEmpty(map.Boxes);
Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
```

Targets are `TimeSpan` fields on the test class (`CallTargetsTarget`, `MapActionTarget`), named
after the targets in the bug's request.

## Naming and organization

- One project, `tests/Core/VizArchitect.Core.PerformanceTests`, flat, with no subfolders.
- Test classes are named after what they time: `MapActionTimingTests.cs`, `FolderTimingTests.cs`.
- Test methods are named `<Action>_<Scope>_<TargetPhrase>`, e.g.
  `CallTargets_FromAMethodUnderAPlan_TakeHalfASecondAtMost`.

## Test infrastructure

- **`MiReadCopy.cs`** — opens a temporary copy of `sample_systems/MiRead` with an empty plan open,
  and deletes it on `DisposeAsync`. It also holds the MiRead IDs the tests use:
  `CoreComponentId`, `SisAdaptersBuildUnitId`, `ReferencePointId`, `SisServiceConstructor`
  (a member a call can start from), `SisService` (the type the code move tests move) and
  `CoreApiBuildUnitId` (the build unit they move it into), and gives the copy's `FolderPath`. It finds the repo root by
  walking up to `VizArchitect.sln`.

Add new MiRead IDs to `MiReadCopy` rather than to a test. There is no other shared
infrastructure.
