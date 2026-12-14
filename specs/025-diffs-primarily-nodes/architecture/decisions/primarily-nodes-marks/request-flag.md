# D1 option B: Request flag

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Planning/DiffFocus.cs` | `ForCodeMap`, `ForFlow`, `ForWorld` take `isPrimarilyNodes`. |
| Core | `ApiAdapters/OpenSystemApi.cs` | Passes the request's flag to `DiffFocus`. |
| Core | `ApiAdapters/SystemMapper.cs` | Works out both world answers, since `Current` has no request. |
| Core.Api | `CodeMapRequest`, `MethodFlowRequest` | + `PrimarilyNodes bool = false`. `IsOutsideDiffs` follows it. |
| Core.Api | `SystemDto`, `ExternalSystemDto` | + `IsOutsidePrimaryDiffs bool = false` (world only). |
| Desktop | Code, component, system and flow levels | Send `PrimarilyNodes` on each read. |
| Desktop | `WorldLevelViewModel` | Picks between the two world marks. |
| Desktop | Menu, `SystemMapViewModel`, `MapViewState` | As in option A. |

## API contract change

```text
CodeMapRequest / MethodFlowRequest + PrimarilyNodes bool = false
CodeBoxDto.IsOutsideDiffs / FlowNodeDto.IsOutsideDiffs   now follow PrimarilyNodes
SystemDto / ExternalSystemDto + IsOutsidePrimaryDiffs bool = false
```

## Trade-offs

- ✅ Code boxes keep one mark, and Core works out only the answer asked for on code levels.
- ⚠️ Two ways to get the same thing: a request flag on code levels, a second mark on the world.
- ⚠️ `IsOutsideDiffs` means different things depending on the request.
- ⚠️ Every level's read must pass the flag; a missed one silently shows the wrong boxes.

## Class diagram

```mermaid
classDiagram
  class CodeMapRequest { +DiffsOnly +PrimarilyNodes NEW }
  class MethodFlowRequest { +DiffsOnly +PrimarilyNodes NEW }
  class DiffFocus { +ForCodeMap(isPrimarilyNodes) CHANGED +ForWorld() CHANGED }
  class SystemDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class MapLevelViewModel { +IsPrimarilyNodes NEW }
  MapLevelViewModel ..> CodeMapRequest : sends flag
  MapLevelViewModel ..> SystemDto : world picks mark
  CodeMapRequest ..> DiffFocus
```

## Flow: turn Primarily Nodes on or off

```mermaid
flowchart TB
  U([Architect]) --> M[View → Diffs → Primarily Nodes]
  M --> S[SystemMapViewModel.IsPrimarilyNodes, set on every level]
  S --> R[shown level reloads]
  R --> Q{world level?}
  Q -- no --> C[CodeMapFor / MethodFlowFor + PrimarilyNodes]
  Q -- yes --> W[Current: pick IsOutsidePrimaryDiffs]
  C --> H[hide IsOutsideDiffs boxes]
  W --> H
```
