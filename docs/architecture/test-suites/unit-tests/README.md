# Unit Tests

The unit tests check one class at a time, with hand-written fakes standing in for its ports. They
live in two projects: `tests/Core/VizArchitect.Core.Tests` (Core's domain rules, `OpenSystem`,
the Domain.Common value types, and Core's Api adapters) and
`tests/Apps/VizArchitect.App.Desktop.Tests` (the desktop view models, against fakes of
`VizArchitect.Core.Api`).

Run the whole suite with `dotnet test VizArchitect.sln` (which also runs the other suites) or one
project at a time with `dotnet test tests/Core/VizArchitect.Core.Tests`; nothing needs to be
running alongside them. See [Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
