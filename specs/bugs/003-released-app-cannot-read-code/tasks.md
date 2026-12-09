# Tasks: bug 003, released apps read a build unit's code

**Design:** [request.md](request.md), [root-cause.md](root-cause.md), [architecture/system-architecture.md](architecture/system-architecture.md)

**Test commands**

- Focused (adapter): `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests --filter "FullyQualifiedName~NoDotnetTests"`
- Focused (release, explicit, Linux): `dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests -- xUnit.Explicit=only`
- Full suite: `dotnet test VizArchitect.sln`

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Phase 1: Setup

The release test project (D3; the user's choice is the permission `service-architecture.md` asks for).

- [x] T001 Create `tests/Apps/VizArchitect.App.Cli.ReleaseTests/VizArchitect.App.Cli.ReleaseTests.csproj`, modeled on `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/VizArchitect.CodePort.Net.IntegrationTests.csproj`: `OutputType` `Exe`, `IsPackable` false, package references `Microsoft.NET.Test.Sdk`, `xunit.v3`, `xunit.runner.visualstudio` (versions come from `Directory.Packages.props`), `<Using Include="Xunit" />`, no project references (it runs `build.sh`), and the same `TestProjects/**` item group (removed from `Compile` and `None`, copied to the output folder without `bin/` and `obj/`). Add it to `VizArchitect.sln` with `dotnet sln VizArchitect.sln add tests/Apps/VizArchitect.App.Cli.ReleaseTests/VizArchitect.App.Cli.ReleaseTests.csproj`
- [x] T002 [P] Add the sample `tests/Apps/VizArchitect.App.Cli.ReleaseTests/TestProjects/Hello/Hello.csproj` (`Microsoft.NET.Sdk`, `TargetFramework` `net10.0`) and `TestProjects/Hello/Greeter.cs` (`namespace Hello; public class Greeter { public string Greet(string name) => "Hi " + name; }`), plus `TestProjects/Directory.Build.props`, `Directory.Build.targets` and `Directory.Packages.props` copied from `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/`, so the repo's build settings don't reach the sample
  - *Changed:* targets `net10.0`, like the adapter's samples, instead of `net8.0`, so the test needs no extra targeting pack.
- [x] T003 Run `dotnet build VizArchitect.sln` and confirm the new project builds and the sample isn't compiled into it

## Phase 2: Foundational

None. Each action below can be built and tested on its own.

## Phase 3: A1, read a build unit's code with the released CLI (request 1, 1.1)

**Goal:** a CLI published by `build.sh` reads a C# project, with the build host on disk beside it (D1).
**Test on its own:** the explicit release test (T004) passes; it runs `./build.sh cli` and reads `TestProjects/Hello` with the published CLI.

- [x] T004 [A1] RED: release tests suite. Write `PublishedCli_ReadsASampleProject` in `tests/Apps/VizArchitect.App.Cli.ReleaseTests/PublishedCliTests.cs` as `[Fact(Explicit = true)]` (as `tests/Core/VizArchitect.Core.PerformanceTests/MapActionTimingTests.cs` does), with a class doc comment on how to run it (`-- xUnit.Explicit=only`, Linux only). Given: the repo root (the folder above the test's output that holds `VizArchitect.sln`); run `./build.sh cli` there and `dotnet restore` on the copied `TestProjects/Hello/Hello.csproj`; a new temporary system folder. When: with `bld/linux-x64/cli/vizarchitect`, run `system create <folder> --id demo --name Demo`, then in that folder `code-location set <TestProjects folder> --shared`, `component add app --name App`, `build-unit add app hello --name Hello --code-path Hello/Hello.csproj --adapter csharp`, and `code generate build-unit:app/hello`. Then: the last command exits with 0 and its JSON answer's build unit has a `lastGeneratedAt` and no `codeProblem`. Keep the CLI path, IDs and arguments in named constants. Delete the temporary folder in a `finally`. **Why it fails today:** the single-file publish packs the build host's DLLs into the executable, so `code generate` stops with "The build host could not be found at …/BuildHost-netcore/Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll" and exit code 1
- [x] T005 [A1] GREEN: add `src/Apps/Directory.Build.targets` with the `KeepBuildHostOnDisk` target from `architecture/decisions/keep-build-host-on-disk/shared-apps-target.md`: after `ComputeResolvedFilesToPublishList`, every `ResolvedFileToPublish` whose `RelativePath` starts with `BuildHost-` gets `ExcludeFromSingleFile="true"`, with the comment saying why (the build host is started from disk as its own process). Re-run T004
- [x] T006 [A1] REFACTOR: check `src/Apps/Directory.Build.targets` and `PublishedCliTests.cs` against `docs/conventions/code-style.md` and `csharp-code-style.md` (2-space indent, named constants, no magic strings repeated, guard clauses, short methods, `///` on the public test class); confirm `ls bld/linux-x64/cli/BuildHost-netcore` lists `Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll` and the top level is still a single executable plus `BuildHost-*`, `docs/` and the JSON files. Re-run T004

## Phase 4: A2, read a build unit's code with the released desktop app (request 2)

**Goal:** the desktop app published by `build.sh` has the build host on disk too, through the same `src/Apps/Directory.Build.targets`.
**Test on its own:** no suite's When to use calls for a test here: the release test drives the CLI (D3), and the headless UI suite covers menus, dialogs, the title and the map, not publishing. This is a build setting shared with A1, so it ends with a verification task.

- [x] T007 [A2] Run `./build.sh desktop` and confirm `bld/linux-x64/desktop/BuildHost-netcore/` holds `Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll` and its other DLLs. Then start `bld/linux-x64/desktop/VizArchitect.App.Desktop` with a system whose build unit points at `tests/Apps/VizArchitect.App.Cli.ReleaseTests/TestProjects/Hello/Hello.csproj`, run Generate Code on it, and confirm the map shows `Greeter` with no problem on the build unit
  - *Changed:* this machine has no tool to click in a window, so Generate Code wasn't clicked. Done instead: `BuildHost-netcore/` in the desktop publish is byte-for-byte the same as the CLI's (`diff -r`), whose files the release test proves work, and the published desktop app starts under `xvfb-run` and runs 15 s with no error. Clicking Generate Code in the real window is left as a manual check for the user.

## Phase 5: A3, report a project that can't be loaded (request 3, 3.1)

**Goal:** any failure to load a project except cancellation, including no `dotnet` on the machine, becomes the build unit's "couldn't be loaded … check the .NET SDK" problem instead of an unhandled exception (D2).
**Test on its own:** `NoDotnetTests` passes, and the rest of the adapter's integration tests still pass.

- [x] T008 [P] [A3] Add `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/ProcessEnvironmentCollection.cs`: `[CollectionDefinition(Name, DisableParallelization = true)]` with a `public const string Name`, and a `///` comment saying it's for tests that change the test process's environment, which every test shares (D4)
- [x] T009 [A3] RED: integration tests suite. Write `Read_NoDotnetOnPath_ReturnsCannotLoadProblem` in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/NoDotnetTests.cs`, in `[Collection(ProcessEnvironmentCollection.Name)]`. Given: an empty temporary folder, `PATH` saved and set to that folder, and the path of the copied `TestProjects/Calls/Calls.csproj` (from `AppContext.BaseDirectory`; no restore needed, since the load fails first). When: `new CSharpCodeAdapter().Read(path)`, with `PATH` put back and the folder deleted in a `finally`. Then: `result.Problem` starts with `"Calls.csproj couldn't be loaded: "` and ends with `" Check that the .NET SDK is installed and the project has been restored."` (both cut from `CSharpCodeAdapter.CannotLoadFormat`, not retyped), and `result.Nodes` is empty. Follow the Given/When/Then layout of `CSharpCodeAdapterTests.cs`. **Why it fails today:** with no `dotnet` to start, Roslyn throws `System.ComponentModel.Win32Exception`, which `ProjectLoader.Load`'s filter (`src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:49`) doesn't catch, so `Read` throws instead of returning a problem
- [x] T010 [A3] GREEN: in `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:49`, change the filter to `when (exception is not OperationCanceledException)`, and replace the comment above the `catch`, or add one, saying loading calls into Roslyn and MSBuild, whose failure types aren't documented, so every failure but cancellation becomes the load's problem. Re-run T009
- [x] T011 [A3] REFACTOR: check `ProjectLoader.cs`, `NoDotnetTests.cs` and `ProcessEnvironmentCollection.cs` against the code style docs and `docs/architecture/test-suites/integration-tests/` (naming, Given/When/Then, no shared files). Run the whole adapter suite, `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`, so `ErrorWhileLoading` and `WarningsAsErrors` still read as before

## Phase 6: Polish

- [x] T012 [P] Update `docs/architecture/services.md` as `architecture/doc-changes.md` says: the Deployment column for `VizArchitect.App.Cli` and `VizArchitect.App.Desktop`, and the new `VizArchitect.App.Cli.ReleaseTests` row in Dev/CI-Only Tooling
- [x] T013 [P] Update `docs/architecture/modules/VizArchitect.CodePort.Net.md` as `architecture/doc-changes.md` says: the `ProjectLoader.Load` sentence under "Unreadable code becomes a problem text, never an exception", and the `NoDotnetTests` sentence under "Testing"
- [x] T014 [P] Update `docs/architecture/test-suites/integration-tests/architecture.md` with the `ProcessEnvironmentCollection` exception paragraph from `architecture/doc-changes.md`
- [x] T015 Run `/mich-docs-init-test-suite "Release tests: build an app with build.sh exactly as it ships, then run the published app against its own restored sample project and check it answers; one explicit test per app, Linux-only, in tests/Apps/VizArchitect.App.Cli.ReleaseTests"`, so the suite gets its docs (with a When to use) and is listed in `docs/architecture/test-suites/README.md`
- [x] T016 Run the full suite, `dotnet test VizArchitect.sln`, and the explicit release test once more (`dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests -- xUnit.Explicit=only`); all pass
- [x] T017 Rebuild the package with `./builders/linux-x64.sh 1.0.0-alpha1` and repeat the clean `ubuntu:24.04` container check from the investigation: with `dotnet-sdk-10.0` installed, `code generate` reads the sample with no `codeProblem`; with no SDK, the build unit gets the "couldn't be loaded … check the .NET SDK" problem and the command answers with exit code 0

## Dependencies

```mermaid
flowchart LR
  setup["Phase 1: Setup (T001–T003)"] --> A1["A1: released CLI reads code (T004–T006)"]
  A1 --> A2["A2: released desktop app (T007)"]
  A3["A3: unloadable project (T008–T011)"]
  A1 & A2 & A3 --> polish["Polish (T012–T017)"]
```

- A1 needs Setup (the release test project).
- A2 needs A1's `src/Apps/Directory.Build.targets`.
- A3 doesn't depend on anything here, and can run alongside Setup and A1.
- T017's no-SDK check needs A3; its with-SDK check needs A1.

## Parallel examples

- **Setup:** T002 (sample project) alongside T001 (project file), joined by T003.
- **A1:** none inside the phase (RED → GREEN → REFACTOR on the same files); the whole phase can run alongside A3.
- **A2:** a single task.
- **A3:** T008 (collection) alongside T009's drafting; T010 waits for T009 to fail.
- **Polish:** T012, T013 and T014 are separate files.

## Implementation strategy

1. **Smallest useful increment: A3** (T008–T011). One line in `ProjectLoader` plus one test, and both
   apps stop crashing on any load failure, so even a broken release says "check the .NET SDK"
   instead of printing a stack trace.
2. **Then Setup and A1** (T001–T006): the fix that lets released builds read code, proven by the
   release test.
3. **Then A2** (T007): confirm the desktop app gets the same fix.
4. **Then Polish** (T012–T017): docs, the release suite's docs, the full suite and the clean
   container check.

## Summary

| | |
|---|---|
| Total tasks | 17 |
| Setup | 3 |
| A1, released CLI reads code | 3 |
| A2, released desktop app reads code | 1 |
| A3, report a project that can't be loaded | 4 |
| Polish | 6 |
| Parallel opportunities | T002 with T001; A3 alongside Setup and A1; T008 with T009's drafting; T012–T014 |
| Suites with a missing When to use | None today. The release tests suite is new; T015 writes its docs, including its When to use |

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

**Fixed while checking:** C2: the doc changes and the release suite's `/mich-docs-init-test-suite`
call had no tasks; added T012–T015. C4: A2 changes behavior through a build setting, but no suite's
When to use calls for a test of it (the release test drives the CLI per D3, and the headless UI
suite doesn't cover publishing), so it ends with a verification task (T007) instead of a RED task;
the shared setting itself is covered test-first by A1. C3: the release test uses `code-location
set --shared` instead of `--machine`, so it doesn't leave an entry in this machine's settings, which the design didn't call for.

**Checked again after /mich-implement:** all five still pass. T002 (the sample targets `net10.0`)
and T007 (verified without clicking in the window) changed, but neither adds or removes
anything the design calls for. C5 was checked against the release suite's new When to use (a
change to dependencies that `dotnet build` doesn't package normally): A1 is such a change and has
its RED task there (T004); A3 isn't, and is tested in the integration suite (T009).
