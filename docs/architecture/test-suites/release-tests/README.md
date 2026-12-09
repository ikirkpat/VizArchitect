# Release Tests

The release tests (`tests/Apps/VizArchitect.App.Cli.ReleaseTests`) build an app with
`builders/assets/build-linux-x64-binaries.sh` exactly as it ships, then run the published app from
its publish folder against a sample C# project, and fail when it can't read it.

Run the whole suite on Linux with
`dotnet test tests/Apps/VizArchitect.App.Cli.ReleaseTests -- xUnit.Explicit=only`; nothing else
needs to be running beyond the .NET 10 SDK. A plain `dotnet test` skips them. See
[Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
