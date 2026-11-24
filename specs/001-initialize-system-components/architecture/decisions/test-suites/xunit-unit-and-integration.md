# Option: xUnit, unit and integration

## Changes

| Layer | Files | Change |
|---|---|---|
| Tests | `tests/Core/VizArchitect.Core.Tests/` | [NEW] unit: `SoftwareSystem` rules, `OpenSystem` (with fake store and settings) |
| Tests | `tests/Core/VizArchitect.Core.IntegrationTests/` | [NEW] integration: `JsonSystemFolderStore` and `JsonCodeLocationSettings` against a temp folder |
| Tests | `tests/Apps/VizArchitect.App.Desktop.Tests/` | [NEW] unit: view models with a fake `IDialogService` |
| Docs | `docs/architecture/test-suites/unit-tests/`, `integration-tests/` | [NEW] via `/mich-docs-init-test-suite` |

## API contract change

None.

## Trade-offs

- ✅ Fast tests; no windows needed.
- ✅ The real file format is tested end to end.
- ⚠️ The wiring between windows and view models (bindings) isn't tested automatically.

## Shape

```text
tests/
  Core/
    VizArchitect.Core.Tests/              (unit)
    VizArchitect.Core.IntegrationTests/   (integration)
  Apps/
    VizArchitect.App.Desktop.Tests/       (unit)
```
