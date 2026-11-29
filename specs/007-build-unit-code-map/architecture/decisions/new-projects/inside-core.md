# Option: Reader inside Core

## Changes

| Layer / project | Files | What changes |
|---|---|---|
| `VizArchitect.Core` | `Generating/ICodeAdapter`, `Generating/CodeGeneration`, `Generating/CSharp/CSharpCodeAdapter`, `ProjectLoader`, `SymbolReader`, `CallFinder` | Core references Roslyn and MSBuild packages and registers the C# adapter in `AddVizArchitectCore`. |
| `tests/Core/VizArchitect.Core.IntegrationTests` | `Generating/CSharp/CSharpCodeAdapterTests` + sample projects | Real C# read tests join the existing integration suite. |
| `VizArchitect.App.Desktop` | none | No new reference. |

## API contract change

None beyond the main design.

## Trade-offs

- ✅ No new project, so no permission needed and no new docs to start.
- ⚠️ Breaks design note D4: Core would depend on one specific adapter.
- ⚠️ Core, the product logic shared by every front end, carries Roslyn and MSBuild (tens of MB of
  packages) even for a front end that never reads C#.
- ⚠️ Each later language adds another heavy dependency to Core, against the "fits other languages
  later" requirement.

## Shape

```text
src/Core/VizArchitect.Core/
  Generating/
    ICodeAdapter.cs
    CodeGeneration.cs
    CSharp/
      CSharpCodeAdapter.cs
      ProjectLoader.cs
      SymbolReader.cs
      CallFinder.cs
```
