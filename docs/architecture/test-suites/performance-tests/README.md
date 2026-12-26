# Performance Tests

The performance tests (`tests/Core/VizArchitect.Core.PerformanceTests`) time `VizArchitect.Core`'s
slowest map actions, a level with regions among them, on a copy of the `sample_systems/MiRead` system, and fail when one runs over
its target.

Run the whole suite with
`dotnet test tests/Core/VizArchitect.Core.PerformanceTests -c Release -- xUnit.Explicit=only`;
nothing else needs to be running. A plain `dotnet test` skips them. See [Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
