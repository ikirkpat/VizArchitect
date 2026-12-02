# Option A: A new performance test suite

## Changes

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Core/VizArchitect.Core.PerformanceTests/` [NEW] | xUnit v3 project. It copies `sample_systems/MiRead` to a temporary folder, opens it through `AddVizArchitectCore`, and opens an empty plan. |
| Tests | `MapActionTimingTests.cs` [NEW] | Run with `-c Release`, since the targets are for release builds. Times call targets from a method under a plan (at most 0.5 s), the Core component's code map (at most 1 s), and a plan change followed by the shown level's code map (at most 1 s). |
| Solution | `VizArchitect.sln` | Adds the project. |
| Docs | `docs/architecture/test-suites/performance-tests/` [NEW] | `/mich-docs-init-test-suite "Performance tests: time Core's map reads and plan changes against a copy of sample_systems/MiRead, fail over the request's targets, run only with -c Release --filter Category=Performance, in tests/Core/VizArchitect.Core.PerformanceTests"` |

## Trade-offs

- ✅ A slowdown is caught by a test that names the target it missed.
- ✅ Everyday runs aren't slowed down or made flaky.
- ⚠️ It only helps if someone runs it, for example before a release.
- ⚠️ It times Core, not the desktop. The desktop's share was measured as small, and the headless UI
  test covers the bar.

## Shape

```text
tests/Core/VizArchitect.Core.PerformanceTests/
  VizArchitect.Core.PerformanceTests.csproj
  MiReadCopy.cs                 (copies the sample to a temp folder, deletes it after)
  MapActionTimingTests.cs       ([Trait("Category", "Performance")])
```
