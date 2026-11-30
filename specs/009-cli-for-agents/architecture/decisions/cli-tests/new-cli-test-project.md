# Option: New CLI test project

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Apps/VizArchitect.App.Cli.Tests/` [NEW] | xUnit; references the CLI app, Core (for `AddVizArchitectCore`) and a fake `ICodeAdapter` |
| Tests | `CliRun.cs` [NEW] | Runs a command line in-process and captures the output and exit code |
| Docs | `docs/architecture/test-suites/cli-tests/` [NEW] | Made by `/mich-docs-init-test-suite` |

Trade-offs:
- ✅ Tests prove real behavior: a command changes a real folder the desktop could open.
- ✅ Doesn't disturb the existing suites.
- ⚠️ One more project, and slower than pure unit tests (temporary folders).

```text
tests/Apps/VizArchitect.App.Cli.Tests/
  CliRun.cs
  Fakes/FakeCodeAdapter.cs
  Commands/ComponentCommandsTests.cs ...
```
