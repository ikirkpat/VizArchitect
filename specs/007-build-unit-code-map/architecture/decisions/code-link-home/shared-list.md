# Option: In the shared list

## Changes

| Layer | Files | What changes |
|---|---|---|
| Systems | `Integration` | `+ IsFromCode: bool`. |
| Systems | `SoftwareSystem.Integrations.cs` | `RequireLinkIsAllowed` branches on `IsFromCode`: allows self links for "calls", allows a missing far end, skips the loop search; `ReplaceCodeLinksFrom(buildUnit, links)`. |
| Systems | `BuildUnitCode` [NEW] | `Nodes`, `LastGeneratedAt`, `CodeProblem` only. |
| Storage | build unit file | Code links saved in `integrations` with `fromCode: true`, or in the code file (still read into the shared list). |

## API contract change

`SystemDto.Integrations` carries every link; `IntegrationDto` gains `IsFromCode`.

## Trade-offs

- ✅ One list of every link; nothing to join.
- ✅ Ready if code links later become hand-editable.
- ⚠️ The link rules grow branches for code links (self, missing ends, loops).
- ⚠️ Thousands of extra links in the list the hand-link loop search walks, slowing hand linking.
- ⚠️ A refresh must find and remove exactly the right subset before re-adding.

## Shape

```mermaid
classDiagram
  class SoftwareSystem {
    Integrations: every link
    ReplaceCodeLinksFrom(ref, links)
  }
  class Integration { IsFromCode }
  class BuildUnitCode { Nodes; LastGeneratedAt; CodeProblem }
  SoftwareSystem --> Integration
```

```mermaid
flowchart LR
  G[GenerateCodeChange.ApplyTo] --> X[ReplaceCodeLinksFrom: remove IsFromCode links of the unit]
  X --> A[add each new link: rules branch on IsFromCode]
  A --> N[BuildUnit.Code = nodes]
```
