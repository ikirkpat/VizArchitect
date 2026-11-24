# Integration Tests

The integration tests (`tests/Core/VizArchitect.Core.IntegrationTests`) check
`VizArchitect.Core`'s file-reading and file-writing code — the JSON system folder store
(`JsonSystemFolderStore`) and the machine code-location settings (`JsonCodeLocationSettings`) —
against real files in a temporary folder.

Run the whole suite with `dotnet test tests/Core/VizArchitect.Core.IntegrationTests`; nothing else
needs to be running. See [Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
