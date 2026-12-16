# Option: Inside the C# adapter project

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter | `src/Adapters/VizArchitect.CodePort.Net/TypeScript/` | [NEW] folder: `TypeScriptCodeAdapter`, `TypeScriptPlanningHelp`, the reader |
| Adapter | `ServiceCollectionExtensions.cs` | [CHANGED] `AddCSharpCodeAdapter` also registers TypeScript, or a second method is added |
| Tests | `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/` | [CHANGED] TypeScript samples and tests added beside the C# ones |

## Trade-offs

- ✅ No new projects.
- ⚠️ `CodePort.Net` stops being "the C# adapter"; its name and module doc no longer fit.
- ⚠️ The C# test fixture restores .NET samples; TypeScript samples need `npm install`, so one test
  project needs two kinds of setup.
- ⚠️ A change to one language rebuilds and retests the other.

## Shape

```text
src/Adapters/VizArchitect.CodePort.Net/
  (C# files, unchanged)
  TypeScript/   [NEW]
```
