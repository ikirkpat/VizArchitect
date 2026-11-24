# Usage

How to run the unit tests, and what must be running alongside them.

## Running the tests

| What | Command |
|---|---|
| One project | `dotnet test tests/Core/VizArchitect.Core.Tests` or `dotnet test tests/Apps/VizArchitect.App.Desktop.Tests` |
| One test class | `dotnet test <project> --filter "FullyQualifiedName~OpenSystemTests"` |
| One test | `dotnet test <project> --filter "FullyQualifiedName~OpenSystemTests.Save_WhenTheStoreFails_KeepsPendingAndRethrows"` |
| Everything | `dotnet test VizArchitect.sln` (also runs the integration and headless UI suites) |

Run commands from the repository root. Nothing needs to be running or installed beyond the .NET 10
SDK: the tests touch no disk, database, network, or window. Package sources come from
`nuget.config` at the repository root.

While a project has no tests, `dotnet test` prints "No test is available in ...
Make sure that test discoverer & executors are registered ...". That's expected for an empty
project, not a setup problem; it goes away once the first test is added.


## CI

### Where

These tests don't run in CI yet: the repo has no CI configuration.

### Wiring

None yet. TBD once a CI pipeline is added to the repo.
