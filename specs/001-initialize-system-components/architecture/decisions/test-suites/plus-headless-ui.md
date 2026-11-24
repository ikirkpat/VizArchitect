# Option: xUnit, plus headless UI tests

## Changes

| Layer | Files | Change |
|---|---|---|
| Tests | the three projects in the recommended option | [NEW] |
| Tests | `tests/Apps/VizArchitect.App.Desktop.UiTests/` | [NEW] drives real windows with `Avalonia.Headless.XUnit`: menus, dialogs, title mark |
| Docs | `docs/architecture/test-suites/unit-tests/`, `integration-tests/`, `ui-tests/` | [NEW] via `/mich-docs-init-test-suite` |

## API contract change

None.

## Trade-offs

- ✅ Catches broken bindings and menu wiring.
- ⚠️ A fourth test project and third suite to keep up.
- ⚠️ Slower, and more brittle when layouts change.

## Shape

```text
tests/
  Core/
    VizArchitect.Core.Tests/
    VizArchitect.Core.IntegrationTests/
  Apps/
    VizArchitect.App.Desktop.Tests/
    VizArchitect.App.Desktop.UiTests/     (headless UI)
```
