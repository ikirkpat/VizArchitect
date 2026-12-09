# D3: How do we prove a released build can read code before it ships?

## Decision (2026-12-09)

New release test project ([release-test-project.md](release-test-project.md)). Choosing it is the user's permission to add the project, as `docs/conventions/service-architecture.md` requires.

## What this decision is solving

Bug 003 shipped because nothing ever ran a published build: every test, and day-to-day use, runs
from source, where the build host is always on disk. D1's fix changes what a publish puts on disk,
and only running the published app proves it worked.

| Where | What it does today |
|---|---|
| `builders/linux-x64.sh` (`build_binaries`) | Runs `./build.sh clean`, `desktop`, `cli`, then packages whatever was published, unchecked |
| `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests` | Reads sample projects through the adapter in the test process, never through a published app |
| `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/TestProjects/Calls/` | A small sample project the adapter tests already read |

## Fixed no matter which option

- The adapter's integration tests stay as they are; they test reading, not publishing.
- The check uses the command-line app; the desktop app gets D1's fix from the same publish
  settings, but has no command line to drive.

## The question

> "Should the package builder read a sample project with the published CLI and stop if it can't,
> should there be a new test project that publishes and runs the app, or is a written manual check
> enough?"

## Why it matters

`docs/conventions/code-style.md` asks for tests for new functionality. The test suites in
`docs/architecture/test-suites/` all run code from source, so none of them can catch a publish
problem. `docs/conventions/service-architecture.md` says no new project without asking, which
affects the new-test-project option.

## Options

| Option | File | Summary |
|---|---|---|
| Builder reads a sample | [builder-smoke-read.md](builder-smoke-read.md) | `builders/linux-x64.sh` reads `TestProjects/Calls` with the published CLI before packaging, and stops on any problem |
| New release test project | [release-test-project.md](release-test-project.md) | An xUnit project that publishes the CLI and runs it against a sample |
| Manual check | [manual-check.md](manual-check.md) | Written steps in the builder's header to run by hand before a release |

## Recommendation

**Builder reads a sample.** It runs every time a package is built, which is exactly when a broken
publish would ship, and needs no new project. It adds a few seconds to a build that already takes
minutes. Pick **new release test project** if you want the check in `dotnet test` and future CI too,
and are happy to add a project for it.
