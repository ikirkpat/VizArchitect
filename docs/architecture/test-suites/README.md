# Test Suites

This directory documents every test suite in this repo. Each suite has its own directory
covering what those tests protect against, how much code each test covers, how to write, name,
and organize them, the framework and infrastructure they use, the code style specific to them,
and how to run them. Read the docs for the suite you're adding a test to before you write it.

Each suite gets one directory here, named after the suite in kebab-case (e.g. `unit-tests/`,
`endpoint-tests/`), and starts from [test-suite.template](test-suite.template/). The
`mich-docs-init-test-suite` skill writes a suite's docs and adds it to the list below.

## Suites

- [Unit Tests](unit-tests/README.md) — one class (a Core domain type, `OpenSystem`, or a desktop view model) with hand-written fakes for its ports, in `tests/Core/VizArchitect.Core.Tests` and `tests/Apps/VizArchitect.App.Desktop.Tests`.
- [Integration Tests](integration-tests/README.md) — one file-backed class in VizArchitect.Core (`JsonSystemFolderStore` or `JsonCodeLocationSettings`) run against real files in its own temporary folder, in `tests/Core/VizArchitect.Core.IntegrationTests`; the C# adapter reading real sample projects, in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`; and the TypeScript adapter reading real sample projects, in `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests`.
- [Performance Tests](performance-tests/README.md) — one of Core's slow map actions, timed against its target on a full copy of `sample_systems/MiRead`, in Release only, in `tests/Core/VizArchitect.Core.PerformanceTests`.
- [Release Tests](release-tests/README.md) — one app built with `builders/assets/build-linux-x64-binaries.sh` exactly as it ships, then run from its publish folder against its own sample C# project, Linux-only and explicit, in `tests/Apps/VizArchitect.App.Cli.ReleaseTests`.
- [Headless UI Tests](headless-ui-tests/README.md) — one user action driven through a real Avalonia window run with no screen (menus, dialogs, title mark, map boxes, save/discard/cancel prompt), with OS dialogs faked, in `tests/Apps/VizArchitect.App.Desktop.UiTests`.
