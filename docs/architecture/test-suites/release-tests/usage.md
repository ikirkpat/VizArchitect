# Usage

How to run the release tests, and what must be running alongside them.

## Running the tests

Run the whole suite on Linux:

```sh
dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests -- xUnit.Explicit=only
```

The tests are explicit, so without `-- xUnit.Explicit=only` they are skipped. On any OS but Linux
they skip themselves, since `builders/assets/build-linux-x64-binaries.sh` publishes for `linux-x64`
only.

Run one test with:

```sh
dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests --filter "FullyQualifiedName~PublishedCli_ReadsASampleProject" -- xUnit.Explicit=only
```

Nothing else needs to be running beyond the .NET 10 SDK, which both publishes the app and runs
Roslyn's build host when the published app reads the sample. Run them from a full checkout: the test
finds the repo root by the `VizArchitect.sln` above its output folder and runs
`builders/assets/build-linux-x64-binaries.sh` there, which overwrites `bld/linux-x64/cli/`.
Restoring the sample needs a network or package cache the first time.


## CI

### Where

These tests don't run in CI yet — the repo has no CI configuration.

### Wiring

None yet.
