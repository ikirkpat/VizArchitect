# Option: Ask once when linking starts

## Changes

| Layer | Files | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | [CHANGED] `LinkTargetsFor(componentId, buildUnitId, sourcePointId) → LinkTargetsDto` |
| Core.Api | `LinkTargetsDto.cs`, `LinkPairDto.cs`, `LinkTargetDto.cs` | [NEW] |
| Core | `OpenSystemApi`, `SystemMapper` | [CHANGED] calls `SoftwareSystem.LinkTargetsFor` and maps it |
| Domain | `SoftwareSystem.LinkTargetsFor` | [NEW] one verdict per build unit in the source's component, using the same checks as `AddIntegration` |
| App | `LinkingViewModel` | [NEW] holds the `LinkTargetsDto`; `VerdictFor(box)` is a dictionary lookup |

## API contract change

```text
IOpenSystem
  LinkTargetsFor(componentId: ItemId, buildUnitId: ItemId, sourcePointId: ItemId) -> LinkTargetsDto
                                                                     throws DomainRuleException (no such build unit or point)
LinkTargetsDto(Pairs: IReadOnlyList<LinkPairDto>, Targets: IReadOnlyDictionary<ItemId, LinkTargetDto>)
LinkPairDto(PatternId: ItemId, PatternName: string, TargetPointId: ItemId, TargetPointName: string, TargetPointIcon: IntegrationIcon)
LinkTargetDto(Pair: LinkPairDto?, RefusedReason: string?)            // exactly one is set
```

## Trade-offs

- ✅ One call per linking; pointer moves never reach Core.
- ✅ The empty-space path takes its pair from `Pairs`.
- ✅ Verdicts and `AddIntegration` share one set of checks in `SoftwareSystem`.
- ⚠️ Checks every build unit on the level up front (a loop walk each; small for one component).
- ⚠️ A read that's only right while nothing changes. Linking blocks edits, so that holds.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    LinkTargetsFor(componentId, buildUnitId, sourcePointId) LinkTargetsDto [NEW]
  }
  class LinkTargetsDto {
    [NEW]
    Pairs
    Targets: build unit ID → LinkTargetDto
  }
  class LinkTargetDto {
    [NEW]
    Pair?
    RefusedReason?
  }
  class LinkingViewModel {
    [NEW]
    Targets: LinkTargetsDto
    VerdictFor(box)
  }
  LinkingViewModel --> IOpenSystem
  IOpenSystem ..> LinkTargetsDto
  LinkTargetsDto --> LinkTargetDto
```

## Flow: find a target

```mermaid
flowchart LR
  subgraph View
    C[MapCanvas: pointer over box]
  end
  subgraph VM
    S[Start: LinkTargetsFor once]
    V[VerdictFor box: lookup]
  end
  subgraph Core
    L[SoftwareSystem.LinkTargetsFor]
  end
  S --> L --> S
  C --> V --> C
```
