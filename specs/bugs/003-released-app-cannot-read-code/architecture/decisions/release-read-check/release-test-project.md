# Option: new release test project

## Changes

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Apps/VizArchitect.App.Cli.ReleaseTests/` [NEW project] | One explicit xUnit test (`[Fact(Explicit = true)]`, as the performance tests): runs `./build.sh cli` from the repo root, then runs the published `bld/linux-x64/cli/vizarchitect` in a temporary system folder against its own `TestProjects/Hello` sample (restored by the test), and asserts exit code 0 and no `codeProblem`. Linux-only, since `build.sh` publishes for `linux-x64` |
| Docs | `docs/architecture/test-suites/` | A new suite, via `/mich-docs-init-test-suite "Release tests: publish an app as build.sh does and run it"` |
| Docs | `docs/architecture/services.md` | A row in Dev/CI-Only Tooling |

No API contract change.

## Trade-offs

- ✅ Lives with the other tests and can run in CI once there is one.
- ✅ Independent of the `.deb` builder; checks any publish.
- ⚠️ A new project, which needs your permission (`service-architecture.md`).
- ⚠️ Slow (a full publish, about a minute), so it has to be explicit, and explicit tests are easy
  to forget to run.
- ✅ Runs `build.sh` itself, so it checks the same publish settings and output folder the `.deb` builder packages.
- ⚠️ Linux-only, like `build.sh`.

## Shape

```text
tests/Apps/VizArchitect.App.Cli.ReleaseTests/   [NEW]
  PublishedCliTests.cs                          one explicit test
  TestProjects/Hello/                           its own sample, kept apart from the repo's build settings
```
