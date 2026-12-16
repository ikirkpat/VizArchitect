# Usage

How to run the integration tests, and what must be running alongside them.

## Running the tests

Run the whole suite with `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`, or every
suite in the repo with `dotnet test VizArchitect.sln`. Run one test with:

```sh
dotnet test tests/Core/VizArchitect.Core.IntegrationTests --filter "FullyQualifiedName~JsonSystemFolderStoreTests.CheckFolder_AnEmptyOrMissingFolderIsUsable"
```

or one test class with `--filter "FullyQualifiedName~JsonSystemFolderStoreTests"`.

Run the C# adapter's tests with `dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`.
They need the .NET SDK, since the adapter loads projects through MSBuild, and a network connection
or a local package cache for the first restore of the sample projects.

Run the TypeScript adapter's tests with
`dotnet test tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`. They need Node.js
and npm (`node` on the `PATH` runs the reader), and a network connection or an npm cache the
first time the samples' packages are installed.

Run the desktop app's tests with `dotnet test tests/Apps/VizArchitect.App.Desktop.IntegrationTests`.
They open real named pipes, each with its own name, so a running VizArchitect app doesn't get in
the way.

Nothing else needs to be running or installed beyond the .NET 10 SDK. The tests only need write
access to the OS temp folder, where each test makes and deletes its own folder.


## CI

### Where

These tests don't run in CI yet — the repo has no CI configuration.

### Wiring

None yet.
