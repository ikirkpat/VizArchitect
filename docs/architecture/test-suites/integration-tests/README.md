# Integration Tests

The integration tests check the code that reads and writes real files: `VizArchitect.Core`'s JSON
system folder store and machine code-location settings
(`tests/Core/VizArchitect.Core.IntegrationTests`), the C# adapter, which reads real C#
projects (`tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`), the TypeScript adapter,
which reads real TypeScript projects (`tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`), and the desktop app's named
pipe for handing a plan file to a running app (`tests/Apps/VizArchitect.App.Desktop.IntegrationTests`).

Run the Core tests with `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`; nothing else
needs to be running. Run the adapter tests with
`dotnet test tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`, which needs the .NET SDK,
and `dotnet test tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`, which needs
Node.js and npm.
Run the desktop app's tests with `dotnet test tests/Apps/VizArchitect.App.Desktop.IntegrationTests`.
See [Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
