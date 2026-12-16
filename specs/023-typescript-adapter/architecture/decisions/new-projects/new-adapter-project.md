# Option: New adapter and test projects

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter | `src/Adapters/VizArchitect.CodePort.TypeScript/` | [NEW] project: `TypeScriptCodeAdapter`, `TypeScriptPlanningHelp`, `ServiceCollectionExtensions.AddTypeScriptCodeAdapter`, and the reader it runs |
| Tests | `tests/Adapters/VizArchitect.CodePort.TypeScript.IntegrationTests/` | [NEW] project: reads sample TypeScript projects in `TestProjects/<case>/` |
| Apps | `App.axaml.cs`, `Startup.cs` | [CHANGED] call `AddTypeScriptCodeAdapter()` |
| Solution | `VizArchitect.sln` | [CHANGED] adds both projects |

## Trade-offs

- ✅ Same shape as the C# adapter, so the existing module and test docs apply as they are.
- ✅ The apps depend on it only for its registration call, like the C# one.
- ⚠️ Two more projects in the solution.

## Shape

```text
src/Adapters/
  VizArchitect.CodePort.Net/          (unchanged)
  VizArchitect.CodePort.TypeScript/   [NEW]
tests/Adapters/
  VizArchitect.CodePort.Net.IntegrationTests/
  VizArchitect.CodePort.TypeScript.IntegrationTests/   [NEW]
```

```mermaid
flowchart LR
  Desktop & Cli --> Core
  Desktop & Cli -.register.-> Net[CodePort.Net] & TS[CodePort.TypeScript NEW]
  Core --> Port[CodePort]
  Net --> Port
  TS --> Port
```
