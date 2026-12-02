# Usage

How to run the performance tests, and what must be running alongside them.

## Running the tests

Run the whole suite in Release:

```sh
dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only
```

The tests are explicit, so without `-- xUnit.Explicit=only` they are all skipped. Always use
`-c Release`: the targets are for release builds, and a Debug build runs several times slower.

Run one test with:

```sh
dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release --filter "FullyQualifiedName~CallTargets_FromAMethodUnderAPlan" -- xUnit.Explicit=only
```

Nothing else needs to be running beyond the .NET 10 SDK. The tests need write access to the OS
temp folder, where each test copies MiRead (`vizarchitect-performance-<guid>`) and deletes it.
They read `sample_systems/MiRead` from the repo, so run them from a full checkout.

Timings depend on the machine. A test that fails only on a busy or slow machine is worth running
again before treating it as a slowdown.


## CI

### Where

These tests don't run in CI yet — the repo has no CI configuration.

### Wiring

None yet.
