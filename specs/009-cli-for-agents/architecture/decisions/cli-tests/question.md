# D6: Where do the command-line app's tests go?

## Decision (2026-11-30)

Decided: CLI tests with shared fakes ([shared-fakes.md](shared-fakes.md)). Two new projects, approved by the user: `tests/Apps/VizArchitect.App.Fakes` and `tests/Apps/VizArchitect.App.Cli.Tests`.

## What this decision is solving

The command-line app needs tests: each command's main path and failures, the JSON shape, and
working on a real folder. The project rules say a new project needs the user's permission
(`docs/conventions/service-architecture.md`).

| Today | Where |
|---|---|
| App tests fake Core.Api; the fakes live in the desktop's test project | `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/` |
| Integration tests cover Core's storage and the language adapters only | `docs/architecture/test-suites/integration-tests/description.md` ("When to use") |
| Unit tests cover Core, Domain.Common and the desktop's view models | `docs/architecture/test-suites/unit-tests/description.md` |

## Fixed whatever is picked

- Core's new pieces (merge, stamp, lock, watcher) are tested in the existing Core unit and
  integration suites; the desktop's merge flow in its unit and headless UI suites.

## The question

> "Which test project holds the command-line app's tests?"

## Why it matters

The test-suite docs say which suite a change belongs in, and none of the existing suites covers a
command-line front end. A new project needs the user's OK.

## Options

| Option | File | Summary |
|---|---|---|
| New CLI test project | [new-cli-test-project.md](new-cli-test-project.md) | `tests/Apps/VizArchitect.App.Cli.Tests`: runs commands in-process against real Core on temporary folders, with a fake language adapter; a new "CLI tests" suite |
| CLI tests with shared fakes | [shared-fakes.md](shared-fakes.md) | Move the Core.Api fakes to a new shared test-helpers project; a new CLI unit test project uses them |
| No new project | [no-new-project.md](no-new-project.md) | Put the CLI's tests in `VizArchitect.Core.IntegrationTests` |

## Recommendation

**New CLI test project.** A command is a thin step from arguments to Core and back, so the useful
test runs it for real against a temporary folder, which also proves the two apps' shared folder
rules. It's one new project. Shared fakes would be better if CLI commands grow real logic of their
own.
