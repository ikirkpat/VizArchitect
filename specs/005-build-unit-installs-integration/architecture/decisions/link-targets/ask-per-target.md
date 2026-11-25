# Option: Ask per build unit

## Changes

| Layer | Files | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | [CHANGED] `CheckLink(componentId, sourceId, sourcePointId, targetId) → LinkCheckDto`; `PairsFor(sourcePointId) → IReadOnlyList<LinkPairDto>` |
| Core.Api | `LinkCheckDto.cs`, `LinkPairDto.cs` | [NEW] |
| Core | `OpenSystemApi`, `SystemMapper` | [CHANGED] |
| Domain | `SoftwareSystem.CheckLink` | [NEW] the same checks as `AddIntegration`, for one target |
| App | `LinkingViewModel` | [NEW] caches the last verdict per box; calls `CheckLink` on a new box |

## API contract change

```text
IOpenSystem
  CheckLink(componentId: ItemId, sourceId: ItemId, sourcePointId: ItemId, targetId: ItemId) -> LinkCheckDto
  PairsFor(sourcePointId: ItemId) -> IReadOnlyList<LinkPairDto>
LinkCheckDto(Pair: LinkPairDto?, RefusedReason: string?)
LinkPairDto(PatternId, PatternName, TargetPointId, TargetPointName, TargetPointIcon)
```

## Trade-offs

- ✅ Checks only the build units the pointer actually reaches.
- ✅ Each answer is always current.
- ⚠️ Two new reads instead of one.
- ⚠️ Core is called from pointer moves, so the view model needs its own cache to keep moves cheap.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    CheckLink(...) LinkCheckDto [NEW]
    PairsFor(sourcePointId) [NEW]
  }
  class LinkingViewModel {
    [NEW]
    VerdictFor(box) calls CheckLink on a new box
  }
  LinkingViewModel --> IOpenSystem
```

## Flow: find a target

```mermaid
flowchart LR
  C[MapCanvas: pointer over new box] --> V[LinkingViewModel.VerdictFor] --> K[IOpenSystem.CheckLink] --> S[SoftwareSystem.CheckLink] --> V --> C
```
