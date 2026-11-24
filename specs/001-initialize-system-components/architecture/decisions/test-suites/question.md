# D6: Which test framework and test suites does the project start with?

## Decision (2026-11-24)

**xUnit, plus headless UI tests.** Three suites: unit, integration, and headless UI.

## What this decision is solving

The code style asks for tests on new functionality, with integration tests for full features. No
test suite exists or is documented yet, so this request has to start them.

| Current state | Where |
|---|---|
| Full features need integration tests; smaller changes need unit tests | `docs/conventions/code-style.md:23` |
| No test suites documented | `docs/architecture/test-suites/README.md` |
| Tests mirror `src/`; their naming is still open | `docs/product/design-notes.md:25-29` |
| No code exists yet | — |

## What's fixed

- Tests live under `tests/`, one test project per source project, mirroring `src/`.
- Each new suite is documented with `/mich-docs-init-test-suite`.
- Integration tests save and load real system folders in a temporary directory, not mocks.

## The question

> "Which test framework do we use, and which suites do we start with?"

## Why it matters

Every later request adds tests in these suites, so switching frameworks later means rewriting them.
The save/discard/cancel guard and the File menu's states are the riskiest behavior here; how they're
tested depends on this choice.

## Options

| Option | File | Summary |
|---|---|---|
| xUnit: unit and integration | [xunit-unit-and-integration.md](xunit-unit-and-integration.md) | Unit tests for Core and view models; integration tests for saving and loading real folders. |
| xUnit, plus headless UI tests | [plus-headless-ui.md](plus-headless-ui.md) | As above, plus a third suite driving real windows with Avalonia's headless test runner. |
| NUnit: unit and integration | [nunit-unit-and-integration.md](nunit-unit-and-integration.md) | Same suites as the first option, with NUnit. |

## Recommendation

**xUnit: unit and integration.** With MVVM (D5), the menu states and the save guard are tested in
view-model unit tests, and the integration suite covers the full save-and-open round trip. xUnit is
the most common .NET choice. Add headless UI tests if bugs start showing up in the wiring between
windows and view models.
