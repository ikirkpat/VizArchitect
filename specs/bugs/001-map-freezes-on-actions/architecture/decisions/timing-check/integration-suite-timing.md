# Option B: Add timing tests to the integration suite

## Changes

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Core/VizArchitect.Core.IntegrationTests/Timing/MapActionTimingTests.cs` [NEW] | The same timings as option A. |
| Docs | `docs/architecture/test-suites/integration-tests/description.md` | **When to use** adds timing Core's reads on a real sample system. |

## Trade-offs

- ✅ No new project or suite docs.
- ✅ Runs every time, so a slowdown shows up straight away.
- ⚠️ Every test run takes several seconds more (opening MiRead takes 5 s in Debug).
- ⚠️ A busy or slow machine can fail the run for reasons that have nothing to do with the code.

## Shape

```text
tests/Core/VizArchitect.Core.IntegrationTests/
  Timing/MapActionTimingTests.cs
```
