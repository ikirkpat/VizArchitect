# Option: NUnit, unit and integration

## Changes

Same projects and suites as the recommended option, using NUnit instead of xUnit.

## API contract change

None.

## Trade-offs

- ✅ Built-in set-up and tear-down attributes some find clearer.
- ✅ Avalonia's headless runner also supports NUnit, if UI tests come later.
- ⚠️ Less common in new .NET projects than xUnit.

## Shape

```text
tests/
  Core/
    VizArchitect.Core.Tests/              (unit, NUnit)
    VizArchitect.Core.IntegrationTests/   (integration, NUnit)
  Apps/
    VizArchitect.App.Desktop.Tests/       (unit, NUnit)
```
