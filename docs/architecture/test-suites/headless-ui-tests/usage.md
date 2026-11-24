# Usage

How to run the headless UI tests, and what must be running alongside them.

## Running the tests

Run the whole suite with `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`, or every
suite at once with `dotnet test VizArchitect.sln`. Run one test class or one test with a filter:

```bash
dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~SaveTests"
dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests --filter "FullyQualifiedName~SaveTests.FileSave_AfterNewSystem_WritesTheFolderClearsTheStarAndGreysOutSave"
```

Nothing needs to be running alongside them. The tests start the app themselves, in Avalonia's
headless mode, so no display or desktop session is needed. Saving and opening use temporary
folders that the tests create and delete.

While the project holds no tests, the run builds and then prints "No test is available in
...VizArchitect.App.Desktop.UiTests.dll". That is expected, not a broken setup.

## CI

### Where

These tests don't run in CI yet. The repo has no CI pipeline.

### Wiring

None yet.
