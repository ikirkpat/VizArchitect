# Option A: On `ICodeAdapter`

`ICodeAdapter` gains a read-only `PlanningHelp` (`CodePlanningInfo`) and `KeyFor(CodeKey? parent,
CodeNodeKind kind, string name)`. `CSharpCodeAdapter` fills them from `CSharpKindLabels` and
`CodeKeys`.

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `ICodeAdapter.cs` | `PlanningHelp`, `KeyFor` |
| CodePort | `CodePlanningInfo.cs`, `CodeKindHelp.cs`, `CodeDetailField.cs` [NEW] | per kind: labels and detail fields |
| CodePort.Net | `CSharpCodeAdapter.cs` | C# help: type labels (class, abstract class, struct, interface, record, enum, delegate), member labels (method, property, field, constructor, event, indexer, operator, enum value), details (parameters, return type, type, base types) |
| CodePort.Net | `CodeKeys.cs` | `For(parent, kind, name)` |
| Core / Planning | `Planning/PlanningHelpFinder.cs` [NEW] | picks the build unit's adapter; plain help without one |
| Api | `IOpenSystem.PlanningHelpFor(BuildUnitRef)`, `PlanningHelpDto` [NEW] | for the palette and details panel |
| Tests | `FakeCodeAdapter` | the two new members |

## Trade-offs

- ✅ Matches the product's "the adapter reads and helps plan".
- ✅ The adapter that reads the code makes the planned keys, so they match after a build.
- ✅ No new lookup: Core already picks a build unit's adapter by ID.
- ⚠️ Every adapter must now provide help; an outside author can't ship read-only.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter {
    <<interface>>
    Id
    Read(path)
    PlanningHelp
    KeyFor(parent, kind, name)
  }
  class CodePlanningInfo {
    Kinds
  }
  class CodeKindHelp {
    Kind
    Labels
    Details
  }
  class CSharpCodeAdapter
  ICodeAdapter <|.. CSharpCodeAdapter
  ICodeAdapter --> CodePlanningInfo
  CodePlanningInfo o-- CodeKindHelp
```

## Flow: palette asks what it can offer

```mermaid
flowchart LR
  subgraph Desktop
    A[PaletteViewModel]
  end
  subgraph Api
    B[IOpenSystem.PlanningHelpFor build unit]
  end
  subgraph Core
    C[PlanningHelpFinder]
  end
  subgraph Adapter
    D[ICodeAdapter.PlanningHelp]
  end
  A --> B --> C --> D
  C -- no adapter --> E[plain help]
```
