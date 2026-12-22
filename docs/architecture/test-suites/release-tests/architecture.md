# Architecture

How a test in the release tests is structured and written, how the tests
are named and organized, and the infrastructure they share.

## Test structure

The test is split into Given / When / Then, each marked with a `// Given` style comment, as in
the other suites (`PublishedCliTests.cs`). Given is covered by Setup below, When by Execution, and
Then by Assertion. Steps that must succeed before the one under test go through `RunOrFail`, so a
failed setup step names the command and its output instead of failing later.

## Framework

xUnit v3 (`xunit.v3` 3.2.2), run with `xunit.runner.visualstudio` 3.1.5 and `Microsoft.NET.Test.Sdk`
18.12.0. No mocking or assertion libraries; `System.Text.Json` reads the app's JSON answers.
Versions are set centrally in `Directory.Packages.props`; the project file is
`tests/Apps/VizArchitect.App.Cli.ReleaseTests/VizArchitect.App.Cli.ReleaseTests.csproj`. It has no
project references: the tests reach the app only through
`builders/assets/build-binaries.sh` and its publish folder.

## Setup

Each test publishes the app, restores its sample, and makes a system in its own temporary
folder:

```csharp
Assert.SkipUnless(OperatingSystem.IsLinux(), LinuxOnlyReason);
string repoRoot = RepoRoot();
string cli = Path.Combine(repoRoot, PublishedCliPath);
string sampleFolder = Path.Combine(AppContext.BaseDirectory, SampleFolderName);
await RunOrFail("bash", repoRoot, BuildScript, LinuxRuntime, CliBuildTarget);
await RunOrFail("dotnet", sampleFolder, "restore", SampleProjectPath);
DirectoryInfo testFolder = Directory.CreateTempSubdirectory();
DirectoryInfo systemFolder = testFolder.CreateSubdirectory(SystemFolderName);
```

The system is then built with the published app's own commands (`system create`,
`code-location set … --shared`, `component add`, `build-unit add`), so nothing is written
outside the temporary folder; `--shared` keeps the code location in the system rather than this
machine's settings, and `RunCli` points the app's per-user folders (`XDG_DATA_HOME`,
`XDG_CONFIG_HOME`) inside the temporary folder too. The temporary folder is deleted in a `finally`. Nothing is shared between
tests.

## Execution

The test runs the published executable as a separate process with `ProcessRunner.Run`, from the
system folder, and keeps its exit code and output:

```csharp
ProcessResult generate = await ProcessRunner.Run(cli, systemFolder.FullName, "code", "generate", buildUnitRef);
```

## Assertion

Assert on what the app answered: its exit code, then the fields of its JSON answer
(`result.buildUnits[0]`), never on files the app wrote. Pass the app's output as the failure
message, so a failure shows what the app printed:

```csharp
Assert.True(generate.ExitCode == 0, generate.Output);
JsonElement buildUnit = FirstBuildUnit(generate.Output);
Assert.False(buildUnit.TryGetProperty("codeProblem", out JsonElement problem), problem.ToString());
Assert.True(buildUnit.TryGetProperty("lastGeneratedAt", out _), generate.Output);
```

## Naming and organization

- One test project per app, named `VizArchitect.App.<App>.ReleaseTests`, under `tests/Apps/`.
  Today there is only `VizArchitect.App.Cli.ReleaseTests`.
- One test class per published app, named `Published<App>Tests` (`PublishedCliTests.cs`).
- Test methods are named `<Subject>_<ExpectedResult>` (`PublishedCli_ReadsASampleProject`).
- Every test is `[Fact(Explicit = true)]` and the class has `[Trait("Category", "Release")]`,
  because a publish takes about a minute.

## Test infrastructure

- **`ProcessRunner`** (`ProcessRunner.cs`) — runs a program to the end and returns a
  `ProcessResult` with its exit code and everything it printed. Use it for
  `builders/assets/build-binaries.sh`, `dotnet` and the published app.
- **`TestProjects/`** — the sample C# projects the published app reads (`TestProjects/Hello/`, a
  `net10.0` project with one class, `Greeter`), copied to the output folder and kept apart from the
  repo's build settings by their own `Directory.Build.props`, `Directory.Build.targets` and
  `Directory.Packages.props`. A release test project keeps its own samples rather than reading
  another test project's.
- **`builders/assets/build-binaries.sh`** — the only way these tests publish, so they
  check the same settings and output folder (`bld/linux-x64/<app>/`) that
  `builders/build-linux-x64.sh` packages.
