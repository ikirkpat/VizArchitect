# Headless UI Tests

Headless UI tests are xUnit v3 tests that open the real Avalonia windows of
`VizArchitect.App.Desktop` with no screen, using `Avalonia.Headless.XUnit`, and check that the
windows are wired to their view models correctly. Their code lives in
`tests/Apps/VizArchitect.App.Desktop.UiTests`.

Run the whole suite with `dotnet test tests/Apps/VizArchitect.App.Desktop.UiTests`; nothing else
needs to be running, not even a display. See [Usage](usage.md) for more.

## Contents

- [Description](description.md) — what these tests exist to prove, what they're not for, how
  much of the system one test covers, and when to add new ones.
- [Architecture](architecture.md) — how a test is structured, the framework, how setup,
  execution, and assertions are written, how tests are named and organized, and the shared test
  infrastructure.
- [Code Style](code-style.md) — code conventions specific to these tests, on top of the general
  code style docs.
- [Usage](usage.md) — how to run the tests, and what must be running alongside them.
