# Architecture doc changes

## New test suite

`VizArchitect.App.Cli.ReleaseTests` is a new kind of test (it builds the app the way it ships, then
runs the published app), so it gets its own suite docs:

```text
/mich-docs-init-test-suite "Release tests: build an app with build.sh exactly as it ships, then run the published app against its own restored sample project and check it answers; one explicit test per app, Linux-only, in tests/Apps/VizArchitect.App.Cli.ReleaseTests"
```

## `docs/architecture/services.md`

**Deployed Services**, Deployment column:

- `VizArchitect.App.Cli`: "Run on the user's own machine, from source with `dotnet run` or as a
  release: `build.sh` publishes it self-contained as a single file, with Roslyn's `BuildHost-*`
  folders kept as real files beside it by `src/Apps/Directory.Build.targets`, and
  `builders/linux-x64.sh` packages it as a `.deb`; no CI yet; `docs/cli/` is copied to `docs/`
  beside the executable on build"
- `VizArchitect.App.Desktop`: "Desktop app each user runs on their own machine, from source with
  `dotnet run` or as a release: `build.sh` publishes it self-contained as a single file, with
  Roslyn's `BuildHost-*` folders kept as real files beside it by `src/Apps/Directory.Build.targets`,
  and `builders/linux-x64.sh` packages it as a `.deb`; no CI yet"

**Dev/CI-Only Tooling**, new row:

| Project | Purpose | Source |
|---|---|---|
| VizArchitect.App.Cli.ReleaseTests | Release test of the command-line app: runs `./build.sh cli` and checks the published CLI reads a sample C# project; one explicit test, Linux-only, run on demand (`-- xUnit.Explicit=only`); no CI pipeline yet | `tests/Apps/VizArchitect.App.Cli.ReleaseTests` |

## `docs/architecture/modules/VizArchitect.CodePort.Net.md`

**Unreadable code becomes a problem text, never an exception**: the sentence
"`ProjectLoader.Load` catches only the I/O and invalid-operation errors a load can raise." becomes:

> `ProjectLoader.Load` turns every failure from loading, except cancellation, into the load's
> problem: loading calls into Roslyn and MSBuild, whose failure types aren't documented. Among them
> are a missing build host (a plain `Exception`) and no `dotnet` to start it (a `Win32Exception`).
> The exception's message goes into the problem text.

**Testing**: after the `CSharpFlowTests` sentence, add:

> `NoDotnetTests` reads a sample with `PATH` pointing at an empty folder, so the build host's
> `dotnet` can't be found, and checks the read gives the "couldn't be loaded" problem. Because it
> changes the process environment, it's in `ProcessEnvironmentCollection`, which runs on its own
> after the parallel tests.

## `docs/architecture/test-suites/integration-tests/architecture.md`

After the paragraph that ends "…it writes them itself with `File` and `Directory` calls.", add:

> The one exception is a test that has to change the test process's environment (such as `PATH`):
> the environment is shared by every test in the process, so such a test goes in
> `ProcessEnvironmentCollection` (`DisableParallelization = true`), sets the value in a `try`, and
> puts it back in the `finally`. It still takes no shared files.

## No change

- `service-level-diagram.md` and `external-dependencies.md`: no service, data store or external
  system is added or removed. The .NET SDK on the user's machine was already a dependency of the
  adapter.
- The two app components' docs: their internals don't change; the publish target is a build file
  outside both projects, recorded in `services.md`.
