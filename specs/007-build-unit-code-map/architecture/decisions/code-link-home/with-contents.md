# Option: With the generated contents

## Changes

| Layer | Files | What changes |
|---|---|---|
| Systems | `BuildUnitCode` [NEW] | `Nodes`, `Links` (the `Integration`s that start in this build unit), `LastGeneratedAt`, `CodeProblem`. |
| Systems | `BuildUnit` | `+ Code: BuildUnitCode?`. |
| Systems | `SoftwareSystem.Code.cs` [NEW partial] | `SetBuildUnitCode(...)` checks the code links' own rules (source node is in this build unit, pattern pairs the points, points allowed on Type/Member) and swaps contents. `IsMismatched(link)`. |
| Systems | `SoftwareSystem.Integrations.cs` | Unchanged rules; `AddIntegration` refuses code ends (`FromCodeOnlyReason`). |
| Storage | code file | Links saved with the nodes. |

## API contract change

`BuildUnitDto.Code.Links` carries them; `SystemDto.Integrations` stays hand-made + source reference.

## Trade-offs

- ✅ A refresh is one swap of nodes and links together.
- ✅ No exceptions inside the hand-link rules for self links, missing ends or loop search.
- ✅ Thousands of code links don't slow down `Reaches` for hand-made links.
- ⚠️ Two places hold `Integration` records; readers that want "every link" must join them
  (`SoftwareSystem.AllLinks`).

## Shape

```mermaid
classDiagram
  class SoftwareSystem {
    Integrations: hand-made + source reference
    SetBuildUnitCode(ref, code)
    AllLinks()
  }
  class BuildUnit { Code: BuildUnitCode? }
  class BuildUnitCode {
    Nodes: CodeNode[]
    Links: Integration[]
    LastGeneratedAt
    CodeProblem
  }
  SoftwareSystem --> BuildUnit
  BuildUnit --> BuildUnitCode
  BuildUnitCode --> Integration
```

```mermaid
flowchart LR
  G[GenerateCodeChange.ApplyTo] --> S[SoftwareSystem.SetBuildUnitCode]
  S --> R{code link rules}
  R -->|ok| W[BuildUnit.Code = new contents]
  R -->|broken| E[DomainRuleException]
```
