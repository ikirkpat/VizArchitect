# Architecture

How a test in the integration tests is structured and written, how the tests
are named and organized, and the infrastructure they share.

No tests exist yet. The conventions below come from the suite's description and the planned tests
in `specs/001-initialize-system-components/tasks.md`. Code snippets are illustrative, not copied
from real tests.

## Test structure

Each test makes its own temporary folder, runs the file-backed class against it, and checks the
result and the files on disk (see Setup, Execution, and Assertion below). The body is split into
Given / When / Then, each marked with a `// Given`, `// When`, `// Then` comment, the same as
[Unit Tests](../unit-tests/architecture.md).

## Framework

xUnit v3 (package `xunit.v3` 3.2.2), run through `xunit.runner.visualstudio` 3.1.5 and
`Microsoft.NET.Test.Sdk` 18.12.0. Assertions use xUnit's own `Assert` class; there is no mocking
or assertion library. The project references the packages in
`tests/Core/VizArchitect.Core.IntegrationTests/VizArchitect.Core.IntegrationTests.csproj`, and the
versions are set centrally in `Directory.Packages.props`. The project adds `Xunit` as a global
`using`, so test files don't need it.

## Setup

Each test makes its own empty folder with `TempFolder`, inside a `using` so the folder is deleted
when the test ends, even if it fails. Then it builds the class under test pointed at that folder:

```csharp
using TempFolder folder = new TempFolder();
JsonSystemFolderStore store = new JsonSystemFolderStore();
```

`JsonCodeLocationSettings` takes the path of its settings file in its constructor, so a test
gives it a file inside its temporary folder, never the real app-data file:

```csharp
using TempFolder folder = new TempFolder();
JsonCodeLocationSettings settings =
  new JsonCodeLocationSettings(Path.Combine(folder.Path, "code-locations.json"));
```

Adapter tests read sample projects kept under `TestProjects/<case>/` in the test project, copied
to the output folder and restored once per test run by a fixture (`SampleProjectsFixture`) that
runs `dotnet restore` (for C#) or `npm ci` in each sample with a `package-lock.json` (for
TypeScript; a sample without one is never installed, on purpose). The adapter only reads them, so sharing them is safe.

Apart from those sample projects, setup is never shared between tests: no shared folder and no class or collection fixture holding
files. Each test starts from an empty folder of its own, so tests can't see each other's files and
can run in parallel. When a test needs files to already be there (for example, a folder that
isn't empty), it writes them itself with `File` and `Directory` calls.

The one exception is a test that has to change the test process's environment (such as `PATH`):
the environment is shared by every test in the process, so such a test goes in
`ProcessEnvironmentCollection` (`DisableParallelization = true`), sets the value in a `try`, and
puts it back in the `finally`. It still takes no shared files.

## Execution

Call the public methods of the class under test directly, with a path inside the temporary folder
— for example `store.Save(...)`, then `store.Load(folder.Path)` for a round trip, or
`settings.SetPath(...)` then `settings.Get(...)`. Don't go through `OpenSystem` or a view model;
those are tested in the unit suite with fakes.

## Assertion

A test asserts against two things:

- **What comes back.** For a round trip, the loaded system (or settings entry) has the same values
  that were saved.
- **The files on disk.** For layout, read the folder directly with `File` and `Directory` and check
  that `<system-id>.vas` is at the root and each component is at `components/<component-id>.json`,
  with the expected content. For a save that deletes files or must leave no temporary files
  behind, list the folder and check exactly what's there.

```csharp
Assert.True(File.Exists(Path.Combine(folder.Path, "orders-api.vas")));
Assert.True(File.Exists(Path.Combine(folder.Path, "components", "orders-api.json")));
```

Failures are checked with `Assert.Throws<...>` (for example, loading a folder with no
`.vas` file, or with two).

## Naming and organization

- Test files mirror the folder of the code under test in `src/Core/VizArchitect.Core`:
  `Storage/` tests go in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/`, and
  `Settings/` tests in `tests/Core/VizArchitect.Core.IntegrationTests/Settings/`.
- One test class per class under test, named `<Class>Tests` (planned:
  `Storage/JsonSystemFolderStoreTests.cs`, `Settings/JsonCodeLocationSettingsTests.cs`).
- Adapter tests are in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`: one test class
  per adapter (`CSharpCodeAdapterTests`), and one sample project per case (`NestedTypes`,
  `PartialTypes`, `CallsThroughPrivate`, `Inheritance`, `ProjectReferences`, `PackageReferences`,
  `NotCSharp`).
- TypeScript adapter tests are in `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`,
  split by what they check (`TypeScriptCodeAdapterTests`, `TypeScriptLevelsTests`,
  `TypeScriptLinksTests`, `TypeScriptFlowTests`, `TypeScriptPlanningHelpTests`), with one sample
  project per case, each with its own `package.json` (such as `Basic`, `SolutionStyle`,
  `FileKinds`, `PackagesNotInstalled`, `Packages`, `Workspace`, `Flows`).
- The desktop app's tests are in `tests/Apps/VizArchitect.App.Desktop.IntegrationTests`, mirroring
  `src/Apps/VizArchitect.App.Desktop`: `Launching/PipeRunningAppTests.cs`, named after
  `PipeRunningApp`. Each test talks over a real named pipe with its own unique name, so tests
  don't meet each other or a running app.
- Test methods are named `<Method>_<Scenario or expected result>`, with more underscores only to
  split a long scenario (planned: `CheckFolder_AnEmptyOrMissingFolderIsUsable`,
  `Load_AfterSave_RoundTripsTheSystemItsComponentsSharedCodeLocationAndLastRefreshed`,
  `SetPath_ThenGet_ReturnsThePathForThatFolder`).

## Test infrastructure

- **`TempFolder`** (`tests/Core/VizArchitect.Core.IntegrationTests/TempFolder.cs`, planned in
  task T013) — a disposable that makes a unique folder under the OS temp folder and deletes it on
  dispose. Every test uses one.

- **`SampleProjectsFixture`**
  (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/SampleProjectsFixture.cs`) — restores
  the sample C# projects once per run and gives each one's full path. The TypeScript adapter's
  tests have their own (`tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/SampleProjectsFixture.cs`),
  which installs each sample's packages with `npm ci`.

There are no fakes or base classes, and no fixtures other than the sample projects one:
these tests exist to run against real files. If a test seems to need new shared infrastructure,
confirm with the user first.
