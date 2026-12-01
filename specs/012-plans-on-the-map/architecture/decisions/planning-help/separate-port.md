# Option B: Separate `ICodePlanningHelp` port

A second port, `ICodePlanningHelp` (`AdapterId`, `Help`, `KeyFor`), in `VizArchitect.CodePort`.
The C# adapter registers one next to its `ICodeAdapter` in `AddCSharpCodeAdapter`. Core matches it
to a build unit by adapter ID; a build unit whose adapter has none gets plain help and a key Core
makes itself.

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `ICodePlanningHelp.cs` [NEW] | `AdapterId`, `Help`, `KeyFor` |
| CodePort | `CodePlanningInfo.cs`, `CodeKindHelp.cs`, `CodeDetailField.cs` [NEW] | per kind: labels and detail fields |
| CodePort.Net | `CSharpPlanningHelp.cs` [NEW], `ServiceCollectionExtensions.cs` | the C# help, registered |
| Core / Planning | `Planning/PlanningHelpFinder.cs` [NEW] | finds the help by adapter ID; plain help and a Core-made key without one |
| Api | `IOpenSystem.PlanningHelpFor(BuildUnitRef)`, `PlanningHelpDto` [NEW] | for the palette and details panel |
| Tests | `FakeCodePlanningHelp` [NEW] | |

## Trade-offs

- ✅ Small interfaces; an adapter can ship without planning help.
- ⚠️ Two registrations per language that must agree on the adapter ID.
- ⚠️ Without help, Core makes keys that won't match the real ones once the code is built.
- ⚠️ A second lookup path in Core next to the adapter lookup.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Id
    Read(path)
  }
  class ICodePlanningHelp {
    <<interface>>
    AdapterId
    Help
    KeyFor(parent, kind, name)
  }
  class CSharpCodeAdapter
  class CSharpPlanningHelp
  ICodeAdapter <|.. CSharpCodeAdapter
  ICodePlanningHelp <|.. CSharpPlanningHelp
```

## Flow: palette asks what it can offer

```mermaid
flowchart LR
  A[PaletteViewModel] --> B[IOpenSystem.PlanningHelpFor] --> C[PlanningHelpFinder]
  C -- help for adapter ID --> D[ICodePlanningHelp.Help]
  C -- none --> E[plain help + Core-made keys]
```
